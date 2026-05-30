using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace TextSnap;

/// <summary>
/// One-shot: generates a simple app icon for TextSnap.
/// Run via: dotnet run --project TextSnap/TextSnap.csproj -- --gen-icon
/// </summary>
internal static class GenerateIcon
{
    public static void Run()
    {
        var sizes = new[] { 16, 32, 48, 256 };
        using var iconStream = new MemoryStream();
        using var writer = new BinaryWriter(iconStream);

        // ICO header
        writer.Write((short)0);   // reserved
        writer.Write((short)1);   // ICO type
        writer.Write((short)sizes.Length); // image count

        // Calculate offset for image data
        int dataOffset = 6 + sizes.Length * 16;
        var imageDatas = new List<byte[]>();

        foreach (int size in sizes)
        {
            using var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Draw a simple "screenshot/OCR" icon
            float s = size / 32f;

            // Camera body (rounded rectangle)
            using var bodyBrush = new SolidBrush(Color.FromArgb(230, 81, 0)); // orange
            using var bodyPen = new Pen(Color.FromArgb(200, 60, 0), 2f * s);
            var bodyRect = new RectangleF(3 * s, 6 * s, 26 * s, 20 * s);
            g.FillRectangle(bodyBrush, bodyRect.X, bodyRect.Y, bodyRect.Width, bodyRect.Height);

            // Lens circle (white center)
            using var lensBrush = new SolidBrush(Color.White);
            g.FillEllipse(lensBrush, 10 * s, 10 * s, 12 * s, 12 * s);

            // "T" for text
            using var textFont = new Font("Arial", 9 * s, FontStyle.Bold, GraphicsUnit.Point);
            using var textBrush = new SolidBrush(Color.White);
            g.DrawString("T", textFont, textBrush, 14 * s, 10 * s);

            // Selection corners (marquee)
            using var cornerPen = new Pen(Color.FromArgb(255, 152, 0), 2.5f * s);
            // Top-left
            g.DrawLine(cornerPen, 4 * s, 7 * s, 4 * s, 11 * s);
            g.DrawLine(cornerPen, 4 * s, 7 * s, 8 * s, 7 * s);
            // Bottom-right
            g.DrawLine(cornerPen, 28 * s, 23 * s, 24 * s, 23 * s);
            g.DrawLine(cornerPen, 28 * s, 23 * s, 28 * s, 19 * s);

            // Convert to PNG, then to raw BMP with AND mask
            using var pngMs = new MemoryStream();
            bmp.Save(pngMs, ImageFormat.Png);
            byte[] pngData = pngMs.ToArray();

            // ICO directory entry
            writer.Write((byte)size);   // width
            writer.Write((byte)size);   // height
            writer.Write((byte)0);      // color palette
            writer.Write((byte)0);      // reserved
            writer.Write((short)1);     // color planes
            writer.Write((short)32);    // bits per pixel
            writer.Write((int)pngData.Length); // image size
            writer.Write((int)dataOffset);     // image offset
            dataOffset += pngData.Length;

            imageDatas.Add(pngData);
        }

        // Write image data
        foreach (var data in imageDatas)
            writer.Write(data);

        var icoPath = Path.Combine("TextSnap", "Assets", "app.ico");
        File.WriteAllBytes(icoPath, iconStream.ToArray());
        Console.WriteLine($"OK: {icoPath}  (16/32/48/256px)");
    }
}
