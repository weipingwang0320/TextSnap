using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace TextSnap;

internal static class TestCli
{
    public static void Run()
    {
        Console.WriteLine("=== TextSnap OCR Self-Test ===\n");

        // 1. Check OCR engine
        if (!OcrService.IsAvailable)
        {
            Console.WriteLine("X  No OCR language pack found.");
            Console.WriteLine("   Install via Settings -> Language -> Add English (United States)");
            Console.WriteLine("   Then open Optional Features, add 'English OCR'.");
            return;
        }
        Console.WriteLine($"OK  OCR engine available [{OcrService.LanguageTag}]");

        // 2. Generate test bitmap
        using var bitmap = new Bitmap(200, 40);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using var font = new Font("Arial", 16, FontStyle.Regular);
        using var brush = new SolidBrush(Color.Black);
        g.DrawString("Hello World", font, brush, 5, 5);

        // 3. OCR
        Console.Write("OCR on 'Hello World'... ");
        var result = OcrService.RecognizeText(bitmap);
        Console.WriteLine($"-> \"{result}\"");

        // 4. Clipboard
        Console.Write("Testing clipboard... ");
        try
        {
            Clipboard.SetText("TextSnap test OK!");
            Console.WriteLine("OK");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"FAILED: {ex.Message}");
        }

        Console.WriteLine("\n=== Test complete ===");
    }
}
