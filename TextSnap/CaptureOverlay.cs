using System.Drawing.Imaging;
using System.Media;

namespace TextSnap;

public partial class CaptureOverlay : Form
{
    private static CaptureOverlay? _instance;
    private static readonly object _lock = new();

    private Bitmap? _fullScreenShot;
    private Point _startPoint;
    private Point _endPoint;
    private bool _isDragging;

    private Bitmap? _croppedResult;
    private bool _hasSelection;

    private CaptureOverlay()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.Cross;

        CaptureScreen();

        MouseDown += OnMouseDown;
        MouseMove += OnMouseMove;
        MouseUp += OnMouseUp;
        Paint += OnPaint;
        KeyDown += OnKeyDown;
    }

    public static void ShowOverlay()
    {
        if (_instance != null)
            return;

        lock (_lock)
        {
            if (_instance != null)
                return;

            _instance = new CaptureOverlay();
            _instance.ShowDialog();

            var result = _instance._croppedResult;
            var hasSelection = _instance._hasSelection;
            _instance._croppedResult = null; // prevent Dispose from killing it
            _instance.Dispose();
            _instance = null;

            if (hasSelection && result != null)
            {
                RecognizeAndCopy(result);
            }
        }
    }

    private static void RecognizeAndCopy(Bitmap cropped)
    {
        using var scaled = ScaleUpForOcr(cropped);
        var text = OcrService.RecognizeText(scaled);

        try
        {
            Clipboard.SetText(text);
        }
        catch { }

        PlayShutterSound();
    }

    /// <summary>
    /// Preprocess for OCR: scale up + threshold to black & white.
    /// Eliminates anti-aliasing so the Chinese OCR engine can read English text.
    /// </summary>
    private static Bitmap ScaleUpForOcr(Bitmap src)
    {
        // Determine scale: aim for at least 300px on the larger axis
        int scale = 1;
        int maxDim = Math.Max(src.Width, src.Height);
        while (maxDim * scale < 300 && scale < 8)
            scale++;

        int w = src.Width * scale;
        int h = src.Height * scale;

        // Step 1: scale up with NearestNeighbor (preserves sharp edges)
        using var scaled = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(scaled))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.DrawImage(src, 0, 0, w, h);
        }

        // Step 2: threshold to black & white (remove anti-aliasing, ClearType artifacts)
        var result = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var pixel = scaled.GetPixel(x, y);
                // Simple brightness threshold: > 128 → white, <= 128 → black
                int brightness = (pixel.R + pixel.G + pixel.B) / 3;
                byte v = brightness > 128 ? (byte)255 : (byte)0;
                result.SetPixel(x, y, Color.FromArgb(v, v, v));
            }
        }

        return result;
    }

    private void CaptureScreen()
    {
        var bounds = SystemInformation.VirtualScreen;
        _fullScreenShot = new Bitmap(bounds.Width, bounds.Height);
        using var g = Graphics.FromImage(_fullScreenShot);
        g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size);
    }

    private Rectangle SelectionRect
    {
        get
        {
            int x = Math.Min(_startPoint.X, _endPoint.X);
            int y = Math.Min(_startPoint.Y, _endPoint.Y);
            int w = Math.Abs(_endPoint.X - _startPoint.X);
            int h = Math.Abs(_endPoint.Y - _startPoint.Y);
            return new Rectangle(x, y, w, h);
        }
    }

    private void OnMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _startPoint = e.Location;
            _endPoint = e.Location;
            _isDragging = true;
        }
    }

    private void OnMouseMove(object? sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            _endPoint = e.Location;
            Invalidate();
        }
    }

    private void OnMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !_isDragging)
            return;

        _isDragging = false;

        var rect = SelectionRect;
        if (rect.Width < 5 || rect.Height < 5)
        {
            Close();
            return;
        }

        _croppedResult = _fullScreenShot!.Clone(rect, _fullScreenShot.PixelFormat);
        _hasSelection = true;

        Close();
    }

    private void OnPaint(object? sender, PaintEventArgs e)
    {
        if (_fullScreenShot == null)
            return;

        var g = e.Graphics;
        g.DrawImage(_fullScreenShot, 0, 0);

        if (!_isDragging && _startPoint == Point.Empty)
        {
            using var dimBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0));
            g.FillRectangle(dimBrush, 0, 0, Width, Height);
            return;
        }

        var rect = SelectionRect;

        using (var dimBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
        {
            g.FillRectangle(dimBrush, 0, 0, Width, rect.Top);
            g.FillRectangle(dimBrush, 0, rect.Bottom, Width, Height - rect.Bottom);
            g.FillRectangle(dimBrush, 0, rect.Top, rect.Left, rect.Height);
            g.FillRectangle(dimBrush, rect.Right, rect.Top, Width - rect.Right, rect.Height);
        }

        using var borderPen = new Pen(Color.DodgerBlue, 2f);
        g.DrawRectangle(borderPen, rect);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            Close();
        }
    }

    private static void PlayShutterSound()
    {
        try
        {
            using var stream = typeof(CaptureOverlay).Assembly
                .GetManifestResourceStream("TextSnap.Assets.shutter.wav");
            if (stream != null)
            {
                using var player = new SoundPlayer(stream);
                player.Play();
            }
        }
        catch { }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _fullScreenShot?.Dispose();
            _croppedResult?.Dispose();
        }
        base.Dispose(disposing);
    }
}
