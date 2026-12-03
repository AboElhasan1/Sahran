using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sahran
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
        private const int DesignHeight = 300;

        private readonly PowerButton _power = new PowerButton();
        private readonly CloseButton _close = new CloseButton();
        private readonly LangButton _langButton = new LangButton();
        private readonly Label _title = new Label();
        private readonly Label _status = new Label();
        private readonly LinkLabel _dev = new LinkLabel();
        private readonly ToolTip _tip = new ToolTip();

        private readonly Timer _pulse = new Timer { Interval = 45 };
        private readonly Timer _keepAlive = new Timer { Interval = 30000 };

        private readonly NotifyIcon _tray = new NotifyIcon();
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem _showItem = new ToolStripMenuItem();
        private readonly ToolStripMenuItem _toggleItem = new ToolStripMenuItem();
        private readonly ToolStripMenuItem _exitItem = new ToolStripMenuItem();

        private AppLang _lang = AppLang.En;
        private Font _titleFont;
        private Font _statusFont;
        private Font _devFont;

        private bool _active;
        private float _phase;
        private bool _exitRequested;
        private bool _balloonShown;
        private ClosePrompt _prompt;

        public MainForm()
        {
            Text = "Sahran";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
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

            _title.BackColor = Theme.Bg;
            _title.ForeColor = Theme.Text;
            _title.TextAlign = ContentAlignment.MiddleCenter;
            _title.UseMnemonic = false;

            _status.BackColor = Theme.Bg;
            _status.TextAlign = ContentAlignment.MiddleCenter;
            _status.UseMnemonic = false;

            _dev.BackColor = Theme.Bg;
            _dev.ForeColor = Theme.Muted;
            _dev.LinkColor = Theme.Muted;
            _dev.VisitedLinkColor = Theme.Muted;
            _dev.ActiveLinkColor = Theme.Accent;
            _dev.LinkBehavior = LinkBehavior.HoverUnderline;
            _dev.TextAlign = ContentAlignment.MiddleCenter;
            _dev.UseMnemonic = false;
            _dev.LinkClicked += (s, e) => OpenGitHub();

            Controls.Add(_title);
            Controls.Add(_power);
            Controls.Add(_status);
            Controls.Add(_dev);
            Controls.Add(_close);
            Controls.Add(_langButton);

            _power.Click += (s, e) => SetActive(!_active);
            _close.Click += (s, e) => AskClose();
            _langButton.Click += (s, e) => SetLanguage(_lang == AppLang.Ar ? AppLang.En : AppLang.Ar, true);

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

            _lang = AppSettings.LoadLanguage();
            ApplyScale();
            ApplyLanguage();

            // Start awake: opening the app is all the user should have to do.
            SetActive(true);
        }

        // ---------------- state ----------------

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
            }
            else
            {
                SetThreadExecutionState(ES_CONTINUOUS);
                _pulse.Stop();
                _keepAlive.Stop();
                _power.Glow = 1f;
            }

            UpdateStatus();
            UpdateTray();
        }

        internal void SetLanguage(AppLang language, bool save)
        {
            _lang = language;
            ApplyLanguage();

            if (save)
            {
                AppSettings.SaveLanguage(language);
            }
        }

        private bool Arabic => _lang == AppLang.Ar;

        private string L(string english, string arabic)
        {
            return Arabic ? arabic : english;
        }

        private void ApplyLanguage()
        {
            DisposeFonts();

            _titleFont = Arabic ? AppFonts.Arabic(14f, FontStyle.Bold) : AppFonts.Latin(12.5f, FontStyle.Bold);
            _statusFont = Arabic ? AppFonts.Arabic(10.5f) : AppFonts.Latin(9.5f);
            _devFont = Arabic ? AppFonts.Arabic(9f) : AppFonts.Latin(8f);

            _title.Font = _titleFont;
            _status.Font = _statusFont;
            _dev.Font = _devFont;

            _title.Text = L("Sahran", "سهران");
            _dev.Text = L("Developed by AboElhasan1 — GitHub", "تطوير  AboElhasan1 — GitHub");
            _langButton.Text = Arabic ? "EN" : "AR";

            _tip.SetToolTip(_langButton, L("Switch to Arabic", "التبديل إلى الإنجليزية"));

            _showItem.Text = L("Show Window", "إظهار النافذة");
            _toggleItem.Text = L("Turn Off", "إيقاف");
            _exitItem.Text = L("Exit", "خروج");

            _menu.Font = Arabic ? AppFonts.Arabic(9.5f) : AppFonts.Latin(9f);
            _menu.RightToLeft = Arabic ? RightToLeft.Yes : RightToLeft.No;

            UpdateStatus();
            UpdateTray();
            LayoutUi();
            Invalidate();
        }

        private void UpdateStatus()
        {
            if (_status == null)
            {
                return;
            }

            if (_active)
            {
                _status.Text = L("On — Your laptop won't sleep", "مفعّل — اللابتوب مش هينام");
                _status.ForeColor = Theme.Accent;
            }
            else
            {
                _status.Text = L("Off — Your laptop may sleep", "متوقف — اللابتوب ممكن ينام");
                _status.ForeColor = Theme.Muted;
            }
        }

        private void DisposeFonts()
        {
            _titleFont?.Dispose();
            _statusFont?.Dispose();
            _devFont?.Dispose();
            _titleFont = null;
            _statusFont = null;
            _devFont = null;
        }

        // ---------------- tray ----------------

        private void InitTray()
        {
            _showItem.Click += (s, e) => RestoreWindow();
            _toggleItem.Click += (s, e) => SetActive(!_active);
            _exitItem.Click += (s, e) => ExitApp();

            _menu.Items.Add(_showItem);
            _menu.Items.Add(_toggleItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_exitItem);

            _tray.ContextMenuStrip = _menu;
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
        }

        private void UpdateTray()
        {
            if (_tray == null)
            {
                return;
            }

            _tray.Text = _active
                ? L("Sahran - ON", "Sahran — مفعّل")
                : L("Sahran - OFF", "Sahran — متوقف");

            _toggleItem.Text = _active
                ? L("Turn Off", "إيقاف")
                : L("Turn On", "تفعيل");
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
                _tray.BalloonTipTitle = "Sahran";
                _tray.BalloonTipText = L(
                    "Still running in the background. Click the tray icon to bring the window back.",
                    "البرنامج شغال في الخلفية. دوس على أيقونة التراي لفتح النافذة.");
                _tray.ShowBalloonTip(2500);
            }
        }

        private void ExitApp()
        {
            _exitRequested = true;
            Close();
        }

        /// <summary>Used by the hidden --snapshot mode to skip the close prompt.</summary>
        internal void ForceCloseForTest()
        {
            _exitRequested = true;
            Close();
        }

        // ---------------- close prompt ----------------

        private void AskClose()
        {
            if (_prompt != null)
            {
                _prompt.Activate();
                return;
            }

            var prompt = new ClosePrompt(Arabic, UiScale);
            _prompt = prompt;

            prompt.Chosen += choice =>
            {
                prompt.Close();

                if (choice == ClosePrompt.CloseChoice.Quit)
                {
                    ExitApp();
                }
                else if (choice == ClosePrompt.CloseChoice.Tray)
                {
                    HideToTray();
                }
            };

            prompt.FormClosed += (s, e) =>
            {
                if (ReferenceEquals(_prompt, prompt))
                {
                    _prompt = null;
                }
            };

            prompt.StartPosition = FormStartPosition.Manual;
            prompt.Location = new Point(
                Left + (Width - prompt.Width) / 2,
                Top + (Height - prompt.Height) / 2);

            prompt.Show(this);
            prompt.Activate();
        }

        private static void OpenGitHub()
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
                // Ignore: no browser available.
            }
        }

        // ---------------- window plumbing ----------------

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
            int h = ClientSize.Height;

            int closeSize = (int)Math.Round(30 * s);
            _close.Size = new Size(closeSize, closeSize);
            _close.Location = new Point(
                w - closeSize - (int)Math.Round(14 * s),
                (int)Math.Round(18 * s));

            _langButton.Size = new Size((int)Math.Round(44 * s), (int)Math.Round(26 * s));
            _langButton.Location = new Point((int)Math.Round(14 * s), (int)Math.Round(20 * s));

            _title.Bounds = new Rectangle(
                (int)Math.Round(64 * s),
                (int)Math.Round(18 * s),
                w - (int)Math.Round(128 * s),
                (int)Math.Round(32 * s));

            int button = (int)Math.Round(138 * s);
            _power.Size = new Size(button, button);
            _power.Location = new Point((w - button) / 2, (int)Math.Round(78 * s));

            _status.Bounds = new Rectangle(0, _power.Bottom + (int)Math.Round(10 * s), w, (int)Math.Round(26 * s));
            _dev.Bounds = new Rectangle(0, h - (int)Math.Round(30 * s), w, (int)Math.Round(20 * s));

            // Header pills must sit above the (wide) title label, or they never get clicks.
            _close.BringToFront();
            _langButton.BringToFront();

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
            using (var pen = new Pen(Theme.Border))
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
                AskClose();
                return;
            }

            SetThreadExecutionState(ES_CONTINUOUS);
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
            DisposeFonts();
            base.OnFormClosing(e);
        }
    }
}
