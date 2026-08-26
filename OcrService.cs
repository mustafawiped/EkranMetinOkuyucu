using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace EkranMetinOkuyucu;

internal sealed record OcrLanguageOption(string DisplayName, string LanguageTag)
{
    public override string ToString() => DisplayName;
}

internal sealed record OcrReadResult(
    string Text,
    bool WasResized,
    Size OriginalSize,
    Size ProcessedSize);

internal static class OcrService
{
    internal static int MaximumWorkingDimension =>
        Math.Min(checked((int)OcrEngine.MaxImageDimension), 4096);

    public static IReadOnlyList<OcrLanguageOption> GetAvailableLanguages()
    {
        return OcrEngine.AvailableRecognizerLanguages
            .Select(language => new OcrLanguageOption(
                $"{language.NativeName} ({language.LanguageTag})",
                language.LanguageTag))
            .OrderBy(language => language.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    public static async Task<OcrReadResult> ReadAsync(
        Bitmap image,
        string languageTag,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (string.IsNullOrWhiteSpace(languageTag))
        {
            throw new ArgumentException("Bir OCR dili seçilmelidir.", nameof(languageTag));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var language = new Language(languageTag);
        var engine = OcrEngine.TryCreateFromLanguage(language)
            ?? throw new InvalidOperationException(
                $"'{languageTag}' dili için Windows OCR motoru başlatılamadı.");

        using var resized = ResizeIfNeeded(image, out var wasResized);
        var prepared = resized ?? image;
        using var softwareBitmap = ToSoftwareBitmap(prepared);

        cancellationToken.ThrowIfCancellationRequested();
        var result = await engine.RecognizeAsync(softwareBitmap).AsTask(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        var text = NormalizeLineEndings(result.Text).Trim();
        return new OcrReadResult(text, wasResized, image.Size, prepared.Size);
    }

    private static Bitmap? ResizeIfNeeded(Bitmap source, out bool wasResized)
    {
        var maxDimension = MaximumWorkingDimension;
        var largestDimension = Math.Max(source.Width, source.Height);

        if (largestDimension <= maxDimension)
        {
            wasResized = false;
            return null;
        }

        var scale = (double)maxDimension / largestDimension;
        var width = Math.Max(1, (int)Math.Floor(source.Width * scale));
        var height = Math.Max(1, (int)Math.Floor(source.Height * scale));
        var resized = new Bitmap(width, height, PixelFormat.Format32bppPArgb);

        try
        {
            using var graphics = Graphics.FromImage(resized);
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.DrawImage(source, new Rectangle(0, 0, width, height));

            wasResized = true;
            return resized;
        }
        catch
        {
            resized.Dispose();
            throw;
        }
    }

    private static SoftwareBitmap ToSoftwareBitmap(Bitmap source)
    {
        Bitmap? converted = null;

        try
        {
            var pixelSource = source;
            if (source.PixelFormat != PixelFormat.Format32bppPArgb)
            {
                converted = new Bitmap(
                    source.Width,
                    source.Height,
                    PixelFormat.Format32bppPArgb);

                using var graphics = Graphics.FromImage(converted);
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.DrawImageUnscaled(source, 0, 0);
                pixelSource = converted;
            }

            var area = new Rectangle(0, 0, pixelSource.Width, pixelSource.Height);
            var bitmapData = pixelSource.LockBits(
                area,
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppPArgb);

            try
            {
                var rowLength = checked(pixelSource.Width * 4);
                var pixels = new byte[checked(rowLength * pixelSource.Height)];

                for (var row = 0; row < pixelSource.Height; row++)
                {
                    var sourceRow = bitmapData.Stride >= 0
                        ? IntPtr.Add(bitmapData.Scan0, row * bitmapData.Stride)
                        : IntPtr.Add(bitmapData.Scan0, (pixelSource.Height - 1 - row) * -bitmapData.Stride);

                    Marshal.Copy(sourceRow, pixels, row * rowLength, rowLength);
                }

                using var writer = new DataWriter();
                writer.WriteBytes(pixels);
                var buffer = writer.DetachBuffer();

                var softwareBitmap = new SoftwareBitmap(
                    BitmapPixelFormat.Bgra8,
                    pixelSource.Width,
                    pixelSource.Height,
                    BitmapAlphaMode.Premultiplied);

                try
                {
                    softwareBitmap.CopyFromBuffer(buffer);
                    return softwareBitmap;
                }
                catch
                {
                    softwareBitmap.Dispose();
                    throw;
                }
            }
            finally
            {
                pixelSource.UnlockBits(bitmapData);
            }
        }
        finally
        {
            converted?.Dispose();
        }
    }

    private static string NormalizeLineEndings(string text)
    {
        return text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", Environment.NewLine, StringComparison.Ordinal);
    }
}
