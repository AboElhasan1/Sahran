using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NeverSleep
{
    internal sealed class MainForm : Form
    {
        // ---- Win32 ----
        private const uint ES_CONTINUOUS = 0x80000000;
        private const uint ES_SYSTEM_REQUIRED = 0x00000001;
        private const uint ES_DISPLAY_REQUIRED = 0x00000002;
        private const uint ES_AWAKE = ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HTCAPTION = 0x0002;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        // ---- Layout constants (96 DPI units) ----
        private const int DesignWidth = 300;
        private const int DesignHeight = 290;

        private static readonly Color Bg = Color.FromArgb(14, 17, 22);
        private static readonly Color Muted = Color.FromArgb(127, 136, 153);
        private static readonly Color Accent = Color.FromArgb(52, 211, 153);

        private readonly PowerButton _power = new PowerButton();
        private readonly CloseButton _close = new CloseButton();
        private readonly Label _title = new Label();
        private readonly Label _status = new Label();
        private readonly LinkLabel _dev = new LinkLabel();

        private readonly Timer _pulse = new Timer { Interval = 45 };
        private readonly Timer _keepAlive = new Timer { Interval = 30000 };

        private bool _active;
        private float _phase;
        private bool _exitRequested;
        private bool _balloonShown;

        private readonly NotifyIcon _tray = new NotifyIcon();
        private readonly ToolStripMenuItem _trayToggle = new ToolStripMenuItem();

        public MainForm()
        {
            Text = "Never Sleep";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            MaximizeBox = false;
            MinimizeBox = false;
            KeyPreview = true;
            Font = new Font("Segoe UI", 9.5f);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Not critical.
            }

            _title.Text = "Never Sleep";
            _title.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            _title.ForeColor = Color.FromArgb(232, 237, 246);
            _title.BackColor = Bg;
            _title.TextAlign = ContentAlignment.MiddleCenter;
            _title.UseMnemonic = false;

            _status.Font = new Font("Segoe UI", 9.5f);
            _status.BackColor = Bg;
            _status.TextAlign = ContentAlignment.MiddleCenter;
            _status.UseMnemonic = false;

            _dev.Text = "Developed by AboElhasan1 — GitHub";
            _dev.Font = new Font("Segoe UI", 8f);
            _dev.BackColor = Bg;
            _dev.ForeColor = Muted;
            _dev.LinkColor = Muted;
            _dev.VisitedLinkColor = Muted;
            _dev.ActiveLinkColor = Accent;
            _dev.LinkBehavior = LinkBehavior.HoverUnderline;
            _dev.TextAlign = ContentAlignment.MiddleCenter;
            _dev.UseMnemonic = false;
            _dev.LinkClicked += (s, e) =>
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "https://github.com/AboElhasan1",
                        UseShellExecute = true
                    });
                }
                catch
                {
                }
            };

            Controls.Add(_title);
            Controls.Add(_power);
            Controls.Add(_status);
            Controls.Add(_dev);
            Controls.Add(_close);

            _power.Click += (s, e) => SetActive(!_active);
            _close.Click += (s, e) => Close();

            MouseDown += DragWindow;
            _title.MouseDown += DragWindow;
            _status.MouseDown += DragWindow;
            _dev.MouseDown += DragWindow;

            _pulse.Tick += (s, e) =>
            {
                _phase += 0.09f;
                _power.Glow = 0.5f + 0.5f * (float)Math.Sin(_phase);
                _power.Invalidate();
            };

            _keepAlive.Tick += (s, e) =>
            {
                if (_active)
                {
                    SetThreadExecutionState(ES_AWAKE);
                }
            };

            InitTray();
            SetActive(false);
        }

        internal void SetActive(bool on)
        {
            _active = on;
            _power.Active = on;
            _power.Invalidate();

            if (on)
            {
                SetThreadExecutionState(ES_AWAKE);
                _phase = 0f;
                _pulse.Start();
                _keepAlive.Start();
                _status.Text = "On — Your laptop won't sleep";
                _status.ForeColor = Accent;
            }
            else
            {
                SetThreadExecutionState(ES_CONTINUOUS);
                _pulse.Stop();
                _keepAlive.Stop();
                _power.Glow = 1f;
                _status.Text = "Off — Your laptop may sleep";
                _status.ForeColor = Muted;
            }

            UpdateTray();
        }

        private void InitTray()
        {
            var showItem = new ToolStripMenuItem("Show Window");
            showItem.Click += (s, e) => RestoreWindow();

            _trayToggle.Click += (s, e) => SetActive(!_active);

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += (s, e) => ExitApp();

            var menu = new ContextMenuStrip();
            menu.Items.Add(showItem);
            menu.Items.Add(_trayToggle);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _tray.ContextMenuStrip = menu;
            _tray.Icon = Icon ?? SystemIcons.Application;
            _tray.Visible = true;

            _tray.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    RestoreWindow();
                }
            };

            _tray.MouseDoubleClick += (s, e) => RestoreWindow();
            _tray.BalloonTipClicked += (s, e) => RestoreWindow();

            UpdateTray();
        }

        private void UpdateTray()
        {
            if (_tray == null)
            {
                return;
            }

            _tray.Text = _active ? "Never Sleep - ON" : "Never Sleep - OFF";
            _trayToggle.Text = _active ? "Turn Off" : "Turn On";
        }

        private void RestoreWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
            Focus();
        }

        private void HideToTray()
        {
            Hide();

            if (!_balloonShown)
            {
                _balloonShown = true;
                _tray.BalloonTipTitle = "Never Sleep";
                _tray.BalloonTipText = "Running in the background. Double-click the tray icon to bring the window back.";
                _tray.ShowBalloonTip(2500);
            }
        }

        private void ExitApp()
        {
            _exitRequested = true;
            Close();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            if (Environment.OSVersion.Version.Build >= 22000)
            {
                int preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            }

            ApplyScale();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            if (!e.Cancel)
            {
                ApplyScale();
            }
        }

        private float UiScale => DeviceDpi / 96f;

        private void ApplyScale()
        {
            ClientSize = new Size(
                (int)Math.Round(DesignWidth * UiScale),
                (int)Math.Round(DesignHeight * UiScale));
            LayoutUi();
        }

        private void LayoutUi()
        {
            float s = UiScale;
            int w = ClientSize.Width;

            int button = (int)Math.Round(138 * s);
            _power.Size = new Size(button, button);
            _power.Location = new Point((w - button) / 2, (int)Math.Round(70 * s));

            _title.Bounds = new Rectangle(0, (int)Math.Round(26 * s), w, (int)Math.Round(30 * s));
            _status.Bounds = new Rectangle(0, _power.Bottom + (int)Math.Round(9 * s), w, (int)Math.Round(26 * s));
            _dev.Bounds = new Rectangle(0, ClientSize.Height - (int)Math.Round(28 * s), w, (int)Math.Round(20 * s));

            _close.Size = new Size((int)Math.Round(28 * s), (int)Math.Round(28 * s));
            _close.Location = new Point(
                w - _close.Width - (int)Math.Round(10 * s),
                (int)Math.Round(10 * s));

            if (Environment.OSVersion.Version.Build < 22000)
            {
                using (var path = RoundedRect(new Rectangle(0, 0, Width, Height), (int)Math.Round(16 * s)))
                {
                    Region = new Region(path);
                }
            }
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), (int)Math.Round(16 * UiScale)))
            using (var pen = new Pen(Color.FromArgb(34, 40, 52)))
            {
                g.DrawPath(pen, path);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutUi();
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                SetActive(!_active);
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exitRequested)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }

            SetThreadExecutionState(ES_CONTINUOUS);
            _tray.Visible = false;
            _tray.Dispose();
            base.OnFormClosing(e);
        }
    }
}
