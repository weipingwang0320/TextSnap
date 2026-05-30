using Windows.Globalization;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using System.Runtime.InteropServices.WindowsRuntime;

namespace TextSnap;

public static class OcrService
{
    private static readonly OcrEngine? _engine;
    private static readonly string? _languageTag;

    static OcrService()
    {
        // Priority: try available OCR languages, prefer English
        var allLanguages = OcrEngine.AvailableRecognizerLanguages;
        if (allLanguages.Count == 0)
        {
            _engine = null;
            return;
        }

        // Prefer en-US over any English variant
        OcrEngine? best = null;
        foreach (var lang in allLanguages)
        {
            // Try to find any English variant
            if (lang.LanguageTag.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            {
                best = OcrEngine.TryCreateFromLanguage(lang);
                _languageTag = lang.LanguageTag;
                break;
            }
        }

        // Fallback: first available language
        if (best == null)
        {
            best = OcrEngine.TryCreateFromLanguage(allLanguages[0]);
            _languageTag = allLanguages[0].LanguageTag;
        }

        _engine = best;
    }

    public static bool IsAvailable => _engine != null;
    public static string? LanguageTag => _languageTag;

    /// <summary>
    /// Synchronously recognizes text from the given bitmap.
    /// Must be called from an STA thread (WinForms UI thread).
    /// </summary>
    public static string RecognizeText(Bitmap bitmap)
    {
        if (_engine == null)
            return string.Empty;

        try
        {
            using var ms = new MemoryStream();
            bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Bmp);
            ms.Position = 0;

            var decoderTask = BitmapDecoder.CreateAsync(ms.AsRandomAccessStream());
            var decoder = decoderTask.GetAwaiter().GetResult();

            var bitmapTask = decoder.GetSoftwareBitmapAsync();
            var softwareBitmap = bitmapTask.GetAwaiter().GetResult();

            var resultTask = _engine.RecognizeAsync(softwareBitmap);
            var result = resultTask.GetAwaiter().GetResult();

            return result?.Text ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }
}
