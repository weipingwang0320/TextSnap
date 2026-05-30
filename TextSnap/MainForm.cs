using System.ComponentModel;
using System.Runtime.InteropServices;

namespace TextSnap;

public partial class MainForm : Form
{
    private readonly NotifyIcon _trayIcon;
    private readonly Container _components = new();

    private readonly Panel _titleBar;
    private readonly Button _pinButton;
    private readonly Button _closeButton;
    private bool _isPinned;

    private const int HOTKEY_ID = 1;
    private const uint MOD_CTRL_SHIFT = 0x0006;
    private const uint VK_X = 0x58;
    private const int WM_HOTKEY = 0x0312;

    // For dragging the form by the custom title bar
    private const int WM_NCLBUTTONDOWN = 0x00A1;
    private const int HT_CAPTION = 0x0002;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern int SendMessage(IntPtr hWnd, int msg, int wparam, int lparam);

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    public MainForm()
    {
        Text = "TextSnap";
        Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)!;
        Size = new Size(340, 200);
        FormBorderStyle = FormBorderStyle.None; // custom title bar
        StartPosition = FormStartPosition.CenterScreen;
        Padding = new Padding(1);

        // --- Custom title bar ---
        _titleBar = new Panel
        {
            Height = 32,
            Dock = DockStyle.Top,
            BackColor = Color.FromArgb(240, 240, 240)
        };
        _titleBar.Paint += PaintTitleBar;
        // Enable dragging the form
        _titleBar.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }
        };

        // Close button (rightmost)
        _closeButton = new Button
        {
            Text = "✕",
            Size = new Size(28, 26),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            TabStop = false,
            ForeColor = Color.FromArgb(60, 60, 60),
            Location = new Point(0, 3)
        };
        _closeButton.FlatAppearance.BorderSize = 0;
        _closeButton.Click += (_, _) => ExitApp();
        _closeButton.MouseEnter += (_, _) => _closeButton.BackColor = Color.FromArgb(232, 17, 35);
        _closeButton.MouseLeave += (_, _) => _closeButton.BackColor = Color.Transparent;
        _closeButton.BackColor = Color.Transparent;

        // Pin button (left of close)
        _pinButton = new Button
        {
            Text = "📌",
            Size = new Size(28, 26),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand,
            TabStop = false,
            Location = new Point(0, 3)
        };
        _pinButton.FlatAppearance.BorderSize = 0;
        _pinButton.BackColor = Color.Transparent;
        _pinButton.Click += (_, _) => TogglePin();
        _pinButton.MouseEnter += (_, _) =>
        {
            if (!_isPinned) _pinButton.BackColor = Color.FromArgb(229, 229, 229);
        };
        _pinButton.MouseLeave += (_, _) =>
        {
            if (!_isPinned) _pinButton.BackColor = Color.Transparent;
        };

        _titleBar.Controls.Add(_closeButton);
        _titleBar.Controls.Add(_pinButton);

        // --- Content ---
        var label = new Label
        {
            Text = "按下 Ctrl+Shift+X\r\n框选区域 → 松手自动复制到剪贴板",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Microsoft YaHei UI", 10f)
        };

        var exitButton = new Button
        {
            Text = "退 出",
            Dock = DockStyle.Bottom,
            Height = 36
        };
        exitButton.Click += (_, _) => ExitApp();

        Controls.Add(label);
        Controls.Add(exitButton);
        Controls.Add(_titleBar);

        // --- Tray icon ---
        _trayIcon = new NotifyIcon(_components)
        {
            Text = "TextSnap — Ctrl+Shift+X 截图取词",
            Icon = icon,
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip()
        };
        _trayIcon.ContextMenuStrip.Items.Add("显示窗口", null, (_, _) =>
        {
            Show();
            WindowState = FormWindowState.Normal;
        });
        _trayIcon.ContextMenuStrip.Items.Add("退出", null, (_, _) => ExitApp());
        _trayIcon.DoubleClick += (_, _) =>
        {
            Show();
            WindowState = FormWindowState.Normal;
        };
    }

    private void PaintTitleBar(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var bar = _titleBar;

        // Icon
        var ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        if (ico != null)
        {
            g.DrawIcon(ico, new Rectangle(8, 6, 18, 18));
        }

        // Title text
        using var font = new Font("Microsoft YaHei UI", 9f);
        using var brush = new SolidBrush(Color.FromArgb(60, 60, 60));
        g.DrawString("TextSnap", font, brush, 30, 7);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_pinButton == null || _closeButton == null)
            return;
        _closeButton.Location = new Point(_titleBar.Width - _closeButton.Width - 4, 3);
        _pinButton.Location = new Point(_closeButton.Left - _pinButton.Width - 2, 3);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!RegisterHotKey(Handle, HOTKEY_ID, MOD_CTRL_SHIFT, VK_X))
        {
            MessageBox.Show("Ctrl+Shift+X 已被其他程序占用。", "TextSnap",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
        {
            CaptureOverlay.ShowOverlay();
        }
        base.WndProc(ref m);
    }

    private void TogglePin()
    {
        _isPinned = !_isPinned;
        TopMost = _isPinned;
        _pinButton.Text = _isPinned ? "📍" : "📌";
        _pinButton.ForeColor = _isPinned ? Color.FromArgb(230, 140, 0) : Color.FromArgb(60, 60, 60);
    }

    private void ExitApp()
    {
        UnregisterHotKey(Handle, HOTKEY_ID);
        _trayIcon.Visible = false;
        Application.ExitThread();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        UnregisterHotKey(Handle, HOTKEY_ID);
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _components.Dispose();
        base.OnFormClosing(e);
    }
}
