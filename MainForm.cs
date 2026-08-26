using System.Globalization;

namespace EkranMetinOkuyucu;

internal sealed class MainForm : Form
{
    private static readonly Color WindowBackground = Color.FromArgb(244, 247, 252);
    private static readonly Color HeaderBackground = Color.FromArgb(24, 32, 52);
    private static readonly Color Accent = Color.FromArgb(56, 112, 255);
    private static readonly Color MutedText = Color.FromArgb(91, 103, 125);

    private readonly ComboBox _languageBox = new();
    private readonly Button _captureButton = new();
    private readonly Button _copyButton = new();
    private readonly Button _clearButton = new();
    private readonly PictureBox _previewBox = new();
    private readonly Label _previewHint = new();
    private readonly RichTextBox _resultBox = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly ToolStripStatusLabel _countLabel = new();
    private Bitmap? _previewImage;
    private bool _isBusy;

    public MainForm()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = WindowBackground;
        ClientSize = new Size(980, 700);
        Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        MinimumSize = new Size(760, 560);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Ekran Metin Okuyucu";

        BuildInterface();
        Load += HandleLoad;
        FormClosed += HandleFormClosed;
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 4,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));

        root.Controls.Add(CreateHeader(), 0, 0);
        root.Controls.Add(CreateToolbar(), 0, 1);
        root.Controls.Add(CreateContent(), 0, 2);
        root.Controls.Add(CreateStatusBar(), 0, 3);
        Controls.Add(root);
    }

    private Control CreateHeader()
    {
        var header = new Panel
        {
            BackColor = HeaderBackground,
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 16, 28, 12)
        };

        var title = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(26, 13),
            Text = "Ekran Metin Okuyucu"
        };

        var subtitle = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(190, 201, 220),
            Location = new Point(29, 52),
            Text = "Ekrandaki herhangi bir alanı seçin; içindeki yazıyı düzenlenebilir metne dönüştürün."
        };

        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        return header;
    }

    private Control CreateToolbar()
    {
        var toolbarHost = new Panel
        {
            BackColor = Color.White,
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 17, 24, 13)
        };

        var toolbar = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            WrapContents = false
        };

        var languageLabel = new Label
        {
            AutoSize = false,
            Height = 36,
            Margin = new Padding(0, 0, 8, 0),
            Text = "OCR dili",
            TextAlign = ContentAlignment.MiddleLeft,
            Width = 64
        };

        _languageBox.AccessibleName = "OCR dili";
        _languageBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _languageBox.Height = 36;
        _languageBox.Margin = new Padding(0, 3, 16, 0);
        _languageBox.Width = 220;

        ConfigureButton(_captureButton, "Ekrandan alan seç", Accent, Color.White, 164);
        _captureButton.AccessibleDescription = "Ekranda metne dönüştürülecek alanı seçer";
        _captureButton.Margin = new Padding(0, 0, 10, 0);
        _captureButton.Click += CaptureButtonClick;

        ConfigureButton(_copyButton, "Metni kopyala", Color.FromArgb(232, 238, 249), HeaderBackground, 124);
        _copyButton.Enabled = false;
        _copyButton.Margin = new Padding(0, 0, 10, 0);
        _copyButton.Click += CopyButtonClick;

        ConfigureButton(_clearButton, "Temizle", Color.FromArgb(244, 246, 250), MutedText, 84);
        _clearButton.Enabled = false;
        _clearButton.Click += ClearButtonClick;

        toolbar.Controls.Add(languageLabel);
        toolbar.Controls.Add(_languageBox);
        toolbar.Controls.Add(_captureButton);
        toolbar.Controls.Add(_copyButton);
        toolbar.Controls.Add(_clearButton);
        toolbarHost.Controls.Add(toolbar);
        return toolbarHost;
    }

    private Control CreateContent()
    {
        var content = new TableLayoutPanel
        {
            BackColor = WindowBackground,
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 18, 24, 18),
            RowCount = 2
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 176F));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        content.Controls.Add(CreatePreviewPanel(), 0, 0);
        content.Controls.Add(CreateResultPanel(), 0, 1);
        return content;
    }

    private Control CreatePreviewPanel()
    {
        var group = new GroupBox
        {
            BackColor = Color.White,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 12),
            Padding = new Padding(10, 8, 10, 10),
            Text = "Seçilen alan"
        };

        _previewBox.BackColor = Color.FromArgb(235, 239, 247);
        _previewBox.Dock = DockStyle.Fill;
        _previewBox.SizeMode = PictureBoxSizeMode.Zoom;
        _previewBox.TabStop = false;

        _previewHint.AutoSize = false;
        _previewHint.BackColor = Color.Transparent;
        _previewHint.Dock = DockStyle.Fill;
        _previewHint.Font = new Font("Segoe UI", 10F);
        _previewHint.ForeColor = MutedText;
        _previewHint.Text = "Henüz bir alan seçilmedi.\r\nYukarıdaki düğmeyle ekran görüntüsü almaya başlayın.";
        _previewHint.TextAlign = ContentAlignment.MiddleCenter;

        group.Controls.Add(_previewHint);
        group.Controls.Add(_previewBox);
        _previewHint.BringToFront();
        return group;
    }

    private Control CreateResultPanel()
    {
        var group = new GroupBox
        {
            BackColor = Color.White,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
            Margin = Padding.Empty,
            Padding = new Padding(10, 8, 10, 10),
            Text = "Okunan metin"
        };

        _resultBox.AcceptsTab = true;
        _resultBox.BackColor = Color.White;
        _resultBox.BorderStyle = BorderStyle.None;
        _resultBox.DetectUrls = true;
        _resultBox.Dock = DockStyle.Fill;
        _resultBox.Font = new Font("Segoe UI", 11F);
        _resultBox.ForeColor = Color.FromArgb(30, 38, 55);
        _resultBox.Margin = new Padding(6);
        _resultBox.ReadOnly = false;
        _resultBox.TextChanged += ResultTextChanged;

        group.Controls.Add(_resultBox);
        return group;
    }

    private Control CreateStatusBar()
    {
        var status = new StatusStrip
        {
            BackColor = Color.White,
            Dock = DockStyle.Fill,
            Padding = new Padding(18, 0, 18, 0),
            SizingGrip = false
        };

        _statusLabel.Spring = true;
        _statusLabel.Text = "Hazır";
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;

        _countLabel.Text = "0 karakter";
        _countLabel.TextAlign = ContentAlignment.MiddleRight;

        status.Items.Add(_statusLabel);
        status.Items.Add(_countLabel);
        return status;
    }

    private static void ConfigureButton(
        Button button,
        string text,
        Color backColor,
        Color foreColor,
        int width)
    {
        button.AutoSize = false;
        button.BackColor = backColor;
        button.Cursor = Cursors.Hand;
        button.FlatAppearance.BorderSize = 0;
        button.FlatStyle = FlatStyle.Flat;
        button.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
        button.ForeColor = foreColor;
        button.Height = 38;
        button.Text = text;
        button.UseVisualStyleBackColor = false;
        button.Width = width;
    }

    private void HandleLoad(object? sender, EventArgs e)
    {
        try
        {
            var languages = OcrService.GetAvailableLanguages();
            _languageBox.Items.AddRange(languages.Cast<object>().ToArray());

            if (languages.Count == 0)
            {
                _captureButton.Enabled = false;
                SetStatus("Windows'ta yüklü bir OCR dili bulunamadı.");
                MessageBox.Show(
                    this,
                    "Windows'ta OCR dil paketi bulunamadı. Ayarlar > Zaman ve dil > Dil ve bölge bölümünden Türkçe veya başka bir dil için 'Temel yazma' özelliğini yükleyin.",
                    "OCR dili gerekli",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            _languageBox.SelectedIndex = FindPreferredLanguageIndex(languages);
            SetStatus($"Hazır • {languages.Count} OCR dili bulundu");
        }
        catch (Exception exception)
        {
            _captureButton.Enabled = false;
            ShowError("OCR dilleri okunamadı", exception);
        }
    }

    private async void CaptureButtonClick(object? sender, EventArgs e)
    {
        if (_isBusy || _languageBox.SelectedItem is not OcrLanguageOption language)
        {
            return;
        }

        SetBusy(true, "Alan seçimi hazırlanıyor…");
        Bitmap? capturedImage = null;
        Rectangle capturedRegion = Rectangle.Empty;
        var errorTitle = "Ekran görüntüsü alınamadı";

        try
        {
            try
            {
                Hide();
                await Task.Delay(220);

                using var selector = new ScreenRegionSelector();
                if (selector.ShowDialog() != DialogResult.OK)
                {
                    SetStatus("Seçim iptal edildi");
                    return;
                }

                capturedImage = selector.TakeSelectedImage();
                if (capturedImage is null)
                {
                    throw new InvalidOperationException("Seçilen ekran görüntüsü alınamadı.");
                }

                capturedRegion = selector.SelectedScreenRegion;
            }
            finally
            {
                Show();
                Activate();
            }

            errorTitle = "Metin okunamadı";
            SetStatus("Önizleme hazırlanıyor…");
            var preview = await Task.Run(() => CreatePreviewImage(capturedImage));

            try
            {
                ReplacePreview(preview);
            }
            catch
            {
                preview.Dispose();
                throw;
            }

            _resultBox.Clear();
            SetStatus("Metin okunuyor…");

            var result = await Task.Run(
                () => OcrService.ReadAsync(capturedImage, language.LanguageTag));
            _resultBox.Text = result.Text;

            if (string.IsNullOrWhiteSpace(result.Text))
            {
                SetStatus("Seçilen alanda okunabilir metin bulunamadı");
            }
            else
            {
                var resizeNote = result.WasResized
                    ? $" • OCR için {result.ProcessedSize.Width}×{result.ProcessedSize.Height} boyutuna ölçeklendi"
                    : string.Empty;
                SetStatus(
                    $"Tamamlandı • Ekran: {capturedRegion.X},{capturedRegion.Y} • Alan: {capturedRegion.Width}×{capturedRegion.Height}{resizeNote}");
                _resultBox.Focus();
                _resultBox.Select(0, 0);
            }
        }
        catch (Exception exception)
        {
            ShowError(errorTitle, exception);
        }
        finally
        {
            capturedImage?.Dispose();
            SetBusy(false);
        }
    }

    private void CopyButtonClick(object? sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(_resultBox.Text))
        {
            return;
        }

        try
        {
            Clipboard.SetText(_resultBox.Text);
            SetStatus("Metin panoya kopyalandı");
        }
        catch (Exception exception)
        {
            ShowError("Metin panoya kopyalanamadı", exception);
        }
    }

    private void ClearButtonClick(object? sender, EventArgs e)
    {
        _resultBox.Clear();
        ReplacePreview(null);
        SetStatus("Temizlendi");
    }

    private void ResultTextChanged(object? sender, EventArgs e)
    {
        var hasText = !string.IsNullOrEmpty(_resultBox.Text);
        _copyButton.Enabled = hasText && !_isBusy;
        _clearButton.Enabled = (hasText || _previewImage is not null) && !_isBusy;
        _countLabel.Text = $"{_resultBox.TextLength:N0} karakter";
    }

    private void ReplacePreview(Bitmap? image)
    {
        var oldImage = _previewImage;
        _previewImage = image;
        _previewBox.Image = _previewImage;
        _previewHint.Visible = image is null;
        oldImage?.Dispose();

        var hasContent = image is not null || _resultBox.TextLength > 0;
        _clearButton.Enabled = hasContent && !_isBusy;
    }

    private static Bitmap CreatePreviewImage(Bitmap source)
    {
        const int maxPreviewWidth = 1600;
        const int maxPreviewHeight = 500;
        var scale = Math.Min(
            1D,
            Math.Min(
                (double)maxPreviewWidth / source.Width,
                (double)maxPreviewHeight / source.Height));
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));
        var preview = new Bitmap(width, height);

        try
        {
            using var graphics = Graphics.FromImage(preview);
            graphics.Clear(Color.White);
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            graphics.DrawImage(source, new Rectangle(0, 0, width, height));
            return preview;
        }
        catch
        {
            preview.Dispose();
            throw;
        }
    }

    private void SetBusy(bool busy, string? status = null)
    {
        _isBusy = busy;
        _captureButton.Enabled = !busy && _languageBox.Items.Count > 0;
        _languageBox.Enabled = !busy;
        _copyButton.Enabled = !busy && _resultBox.TextLength > 0;
        _clearButton.Enabled = !busy && (_resultBox.TextLength > 0 || _previewImage is not null);
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;

        if (status is not null)
        {
            SetStatus(status);
        }
    }

    private void SetStatus(string text)
    {
        _statusLabel.Text = text;
    }

    private void ShowError(string title, Exception exception)
    {
        SetStatus(title);
        MessageBox.Show(
            this,
            $"{title}.\r\n\r\n{exception.Message}",
            title,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    private static int FindPreferredLanguageIndex(IReadOnlyList<OcrLanguageOption> languages)
    {
        var currentTag = CultureInfo.CurrentUICulture.Name;
        var exactIndex = FindLanguageIndex(languages, currentTag);
        if (exactIndex >= 0)
        {
            return exactIndex;
        }

        var currentLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var currentIndex = languages
            .Select((language, index) => (language, index))
            .FirstOrDefault(item => LanguageTagMatches(
                item.language.LanguageTag,
                currentLanguage))
            .index;

        if (currentIndex > 0 || LanguageTagMatches(
                languages[0].LanguageTag,
                currentLanguage))
        {
            return currentIndex;
        }

        var turkishIndex = languages
            .Select((language, index) => (language, index))
            .FirstOrDefault(item => LanguageTagMatches(
                item.language.LanguageTag,
                "tr"))
            .index;

        if (turkishIndex > 0 || LanguageTagMatches(
                languages[0].LanguageTag,
                "tr"))
        {
            return turkishIndex;
        }

        return 0;
    }

    private static int FindLanguageIndex(IReadOnlyList<OcrLanguageOption> languages, string languageTag)
    {
        for (var index = 0; index < languages.Count; index++)
        {
            if (string.Equals(
                    languages[index].LanguageTag,
                    languageTag,
                    StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private static bool LanguageTagMatches(string languageTag, string baseLanguage)
    {
        return string.Equals(languageTag, baseLanguage, StringComparison.OrdinalIgnoreCase)
            || languageTag.StartsWith(baseLanguage + "-", StringComparison.OrdinalIgnoreCase);
    }

    private void HandleFormClosed(object? sender, FormClosedEventArgs e)
    {
        _previewImage?.Dispose();
    }
}
