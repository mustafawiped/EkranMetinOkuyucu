using System.Drawing.Drawing2D;
using System.Drawing.Text;
using EkranMetinOkuyucu;

namespace EkranMetinOkuyucu.SmokeTests;

internal static class Program
{
    [STAThread]
    private static async Task<int> Main()
    {
        try
        {
            var languages = OcrService.GetAvailableLanguages();
            Assert(languages.Count > 0, "En az bir Windows OCR dili bulunmalı.");

            Console.WriteLine(
                "Bulunan OCR dilleri: " +
                string.Join(", ", languages.Select(language => language.LanguageTag)));

            var language = languages.FirstOrDefault(item =>
                    IsLanguage(item.LanguageTag, "tr"))
                ?? languages.FirstOrDefault(item =>
                    IsLanguage(item.LanguageTag, "en"))
                ?? languages[0];
            var sampleText = IsLanguage(language.LanguageTag, "tr")
                ? "Merhaba Dünya 123"
                : "Hello World 123";
            var expectedWord = sampleText.Split(' ')[0];

            using (var image = CreateTextImage(sampleText))
            {
                var result = await OcrService.ReadAsync(image, language.LanguageTag);
                Assert(!result.WasResized, "Normal boyuttaki test görseli ölçeklenmemeli.");
                Assert(
                    result.Text.Contains(expectedWord, StringComparison.OrdinalIgnoreCase),
                    $"OCR sonucu beklenen sözcüğü içermiyor: '{result.Text}'");
                Assert(
                    result.Text.Contains("123", StringComparison.OrdinalIgnoreCase),
                    $"OCR sonucu beklenen sayıyı içermiyor: '{result.Text}'");
                Console.WriteLine($"OCR sonucu: {result.Text}");
            }

            var overLimitWidth = checked(OcrService.MaximumWorkingDimension + 1);
            using (var oversized = new Bitmap(overLimitWidth, 120))
            {
                using var graphics = Graphics.FromImage(oversized);
                graphics.Clear(Color.White);
                var result = await OcrService.ReadAsync(oversized, language.LanguageTag);
                Assert(result.WasResized, "Büyük test görseli OCR sınırına ölçeklenmeli.");
                Assert(
                    Math.Max(result.ProcessedSize.Width, result.ProcessedSize.Height) <=
                    OcrService.MaximumWorkingDimension,
                    "İşlenmiş görsel OCR boyut sınırını aşmamalı.");
            }

            // Form oluşturmak WinForms senkronizasyon bağlamını kurar. Konsol testinde
            // mesaj döngüsü olmadığı için bunu tüm async OCR kontrollerinden sonra yaparız.
            using (var selector = new ScreenRegionSelector())
            {
                Assert(
                    selector.Bounds == SystemInformation.VirtualScreen,
                    "Seçim katmanı sanal masaüstünün tamamını kaplamalı.");
                Console.WriteLine(
                    $"Ekran yakalama hazır: {selector.Bounds.Width}×{selector.Bounds.Height}");
            }

            Console.WriteLine("Tüm duman testleri geçti.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static Bitmap CreateTextImage(string text)
    {
        var image = new Bitmap(900, 180);
        using var graphics = Graphics.FromImage(image);
        graphics.Clear(Color.White);
        graphics.SmoothingMode = SmoothingMode.HighQuality;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var font = new Font("Segoe UI", 46F, FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.Black);
        graphics.DrawString(text, font, brush, new PointF(28, 46));
        return image;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static bool IsLanguage(string languageTag, string baseLanguage)
    {
        return string.Equals(languageTag, baseLanguage, StringComparison.OrdinalIgnoreCase)
            || languageTag.StartsWith(baseLanguage + "-", StringComparison.OrdinalIgnoreCase);
    }
}
