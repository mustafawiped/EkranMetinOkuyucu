using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace EkranMetinOkuyucu;

internal sealed class ScreenRegionSelector : Form
{
    private readonly Bitmap _desktopImage;
    private readonly Rectangle _virtualScreen;
    private readonly Font _instructionFont = new("Segoe UI", 12F, FontStyle.Regular);
    private readonly Font _sizeFont = new("Segoe UI Semibold", 9F, FontStyle.Bold);
    private Point _dragStart;
    private Rectangle _selection;
    private bool _isDragging;

    public ScreenRegionSelector()
    {
        _virtualScreen = SystemInformation.VirtualScreen;
        _desktopImage = CaptureDesktop(_virtualScreen);

        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.Black;
        Bounds = _virtualScreen;
        Cursor = Cursors.Cross;
        DoubleBuffered = (long)_desktopImage.Width * _desktopImage.Height <= 16_000_000;
        FormBorderStyle = FormBorderStyle.None;
        KeyPreview = true;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "Ekran alanı seçimi";
        TopMost = true;
    }

    public Bitmap? SelectedImage { get; private set; }

    public Rectangle SelectedScreenRegion { get; private set; }

    public Bitmap? TakeSelectedImage()
    {
        var image = SelectedImage;
        SelectedImage = null;
        return image;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Bounds = _virtualScreen;
        Activate();
        Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        e.Graphics.DrawImageUnscaled(_desktopImage, Point.Empty);
        using (var shade = new SolidBrush(Color.FromArgb(125, 8, 12, 22)))
        {
            e.Graphics.FillRectangle(shade, ClientRectangle);
        }

        if (!_selection.IsEmpty)
        {
            var state = e.Graphics.Save();
            e.Graphics.SetClip(_selection);
            e.Graphics.DrawImageUnscaled(_desktopImage, Point.Empty);
            e.Graphics.Restore(state);

            using var border = new Pen(Color.FromArgb(83, 196, 255), 2F);
            border.Alignment = PenAlignment.Inset;
            e.Graphics.DrawRectangle(border, _selection);
            DrawSizeBadge(e.Graphics, _selection);
        }

        DrawInstructions(e.Graphics);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button == MouseButtons.Right)
        {
            CancelSelection();
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _dragStart = ClampToClient(e.Location);
        UpdateSelection(Rectangle.Empty);
        _isDragging = true;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (!_isDragging)
        {
            return;
        }

        var current = ClampToClient(e.Location);
        UpdateSelection(NormalizeRectangle(_dragStart, current));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (!_isDragging || e.Button != MouseButtons.Left)
        {
            return;
        }

        Capture = false;
        _isDragging = false;
        var current = ClampToClient(e.Location);
        UpdateSelection(NormalizeRectangle(_dragStart, current));

        if (_selection.Width < 4 || _selection.Height < 4)
        {
            UpdateSelection(Rectangle.Empty);
            return;
        }

        SelectedImage = Crop(_desktopImage, _selection);
        SelectedScreenRegion = new Rectangle(
            _virtualScreen.Left + _selection.Left,
            _virtualScreen.Top + _selection.Top,
            _selection.Width,
            _selection.Height);

        DialogResult = DialogResult.OK;
        Close();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            CancelSelection();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SelectedImage?.Dispose();
            _desktopImage.Dispose();
            _instructionFont.Dispose();
            _sizeFont.Dispose();
        }

        base.Dispose(disposing);
    }

    private static Bitmap CaptureDesktop(Rectangle bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new InvalidOperationException("Ekran boyutları alınamadı.");
        }

        var screenshot = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb);

        try
        {
            using var graphics = Graphics.FromImage(screenshot);
            graphics.CopyFromScreen(
                bounds.Location,
                Point.Empty,
                bounds.Size,
                CopyPixelOperation.SourceCopy);
            return screenshot;
        }
        catch
        {
            screenshot.Dispose();
            throw;
        }
    }

    private static Bitmap Crop(Bitmap source, Rectangle area)
    {
        var result = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppPArgb);

        try
        {
            using var graphics = Graphics.FromImage(result);
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.DrawImage(
                source,
                new Rectangle(Point.Empty, area.Size),
                area,
                GraphicsUnit.Pixel);
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    private void CancelSelection()
    {
        Capture = false;
        _isDragging = false;
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private Point ClampToClient(Point point)
    {
        return new Point(
            Math.Clamp(point.X, 0, Math.Max(0, ClientSize.Width)),
            Math.Clamp(point.Y, 0, Math.Max(0, ClientSize.Height)));
    }

    private static Rectangle NormalizeRectangle(Point first, Point second)
    {
        var left = Math.Min(first.X, second.X);
        var top = Math.Min(first.Y, second.Y);
        var right = Math.Max(first.X, second.X);
        var bottom = Math.Max(first.Y, second.Y);
        return Rectangle.FromLTRB(left, top, right, bottom);
    }

    private void UpdateSelection(Rectangle nextSelection)
    {
        var previousSelection = _selection;
        _selection = nextSelection;

        Rectangle dirtyArea;
        if (previousSelection.IsEmpty)
        {
            dirtyArea = nextSelection;
        }
        else if (nextSelection.IsEmpty)
        {
            dirtyArea = previousSelection;
        }
        else
        {
            dirtyArea = Rectangle.Union(previousSelection, nextSelection);
        }

        if (dirtyArea.IsEmpty)
        {
            return;
        }

        dirtyArea.Inflate(90, 60);
        dirtyArea.Intersect(ClientRectangle);
        Invalidate(dirtyArea);
    }

    private void DrawInstructions(Graphics graphics)
    {
        const string instruction = "Metne çevrilecek alanı sürükleyerek seçin   •   İptal: Esc veya sağ tık";
        var textSize = graphics.MeasureString(instruction, _instructionFont);
        var boxWidth = (int)Math.Ceiling(textSize.Width) + 36;
        var boxHeight = (int)Math.Ceiling(textSize.Height) + 20;
        var boxX = Math.Max(12, (ClientSize.Width - boxWidth) / 2);
        var box = new Rectangle(boxX, 22, Math.Min(boxWidth, ClientSize.Width - 24), boxHeight);

        using var path = RoundedRectangle(box, 10);
        using var background = new SolidBrush(Color.FromArgb(220, 18, 24, 38));
        using var foreground = new SolidBrush(Color.White);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        graphics.FillPath(background, path);
        graphics.DrawString(
            instruction,
            _instructionFont,
            foreground,
            new RectangleF(box.X + 18, box.Y + 10, box.Width - 36, box.Height - 20),
            format);
    }

    private void DrawSizeBadge(Graphics graphics, Rectangle selection)
    {
        var text = $"{selection.Width} × {selection.Height}";
        var measured = graphics.MeasureString(text, _sizeFont);
        var width = (int)Math.Ceiling(measured.Width) + 16;
        var height = (int)Math.Ceiling(measured.Height) + 8;
        var x = selection.Left;
        var y = selection.Bottom + 6;

        if (y + height > ClientSize.Height)
        {
            y = Math.Max(0, selection.Top - height - 6);
        }

        if (x + width > ClientSize.Width)
        {
            x = Math.Max(0, ClientSize.Width - width);
        }

        var badge = new Rectangle(x, y, width, height);
        using var path = RoundedRectangle(badge, 6);
        using var background = new SolidBrush(Color.FromArgb(235, 16, 22, 34));
        using var foreground = new SolidBrush(Color.White);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        graphics.FillPath(background, path);
        graphics.DrawString(
            text,
            _sizeFont,
            foreground,
            badge,
            format);
    }

    private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
