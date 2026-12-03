using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sahran
{
    /// <summary>
    /// Small dialog shown when the user clicks the close button: keep running in the
    /// tray ("quick access" area) or quit for real.
    /// </summary>
    internal sealed class ClosePrompt : Form
    {
        public enum CloseChoice
        {
            None = 0,
            Tray = 1,
            Quit = 2
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        private readonly bool _arabic;
        private readonly float _scale;
        private readonly Label _question = new Label();
        private readonly PillButton _tray = new PillButton();
        private readonly PillButton _quit = new PillButton();
        private bool _wasActivated;

        public event Action<CloseChoice> Chosen;

        public ClosePrompt(bool arabic, float scale)
        {
            _arabic = arabic;
            _scale = scale <= 0 ? 1f : scale;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Theme.Bg;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            Font = arabic ? AppFonts.Arabic(9.5f) : new Font("Segoe UI", 9f);

            ClientSize = new Size(S(268), S(118));

            _question.Text = arabic ? "تقفل سهران؟" : "Close Sahran?";
            _question.Font = arabic ? AppFonts.Arabic(11f, FontStyle.Bold) : new Font("Segoe UI", 10.5f, FontStyle.Bold);
            _question.ForeColor = Theme.Text;
            _question.BackColor = Theme.Bg;
            _question.TextAlign = ContentAlignment.MiddleCenter;
            _question.UseMnemonic = false;

            _tray.Text = arabic ? "سيبه في التراي" : "Keep in tray";
            _tray.Primary = true;
            _tray.Font = arabic ? AppFonts.Arabic(9.5f, FontStyle.Bold) : new Font("Segoe UI", 9f, FontStyle.Bold);
            _tray.Click += (s, e) => Choose(CloseChoice.Tray);

            _quit.Text = arabic ? "خروج" : "Quit";
            _quit.Font = arabic ? AppFonts.Arabic(9.5f) : new Font("Segoe UI", 9f);
            _quit.Click += (s, e) => Choose(CloseChoice.Quit);

            Controls.Add(_question);
            Controls.Add(_tray);
            Controls.Add(_quit);

            Deactivate += (s, e) =>
            {
                // Only dismiss once the dialog really had focus; otherwise it can
                // close itself while it is still waiting to be activated.
                if (_wasActivated)
                {
                    Close();
                }
            };
        }

        protected override void OnActivated(EventArgs e)
        {
            _wasActivated = true;
            base.OnActivated(e);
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

            LayoutUi();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutUi();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var path = Rounded(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), S(14)))
            using (var pen = new Pen(Theme.Border))
            {
                g.DrawPath(pen, path);
            }

            if (Environment.OSVersion.Version.Build < 22000)
            {
                using (var path = Rounded(new RectangleF(0f, 0f, Width, Height), S(14)))
                {
                    Region = new Region(path);
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Choose(CloseChoice.None);
            }

            base.OnKeyDown(e);
        }

        private void Choose(CloseChoice choice)
        {
            var handler = Chosen;
            if (choice != CloseChoice.None && handler != null)
            {
                handler(choice);
            }
            else
            {
                Close();
            }
        }

        private void LayoutUi()
        {
            _question.Bounds = new Rectangle(0, S(16), ClientSize.Width, S(26));

            int buttonWidth = S(112);
            int buttonHeight = S(34);
            int gap = S(10);
            int total = buttonWidth * 2 + gap;
            int x = (ClientSize.Width - total) / 2;
            int y = ClientSize.Height - buttonHeight - S(16);

            // In Arabic the primary action sits on the right.
            if (_arabic)
            {
                _tray.Bounds = new Rectangle(x + buttonWidth + gap, y, buttonWidth, buttonHeight);
                _quit.Bounds = new Rectangle(x, y, buttonWidth, buttonHeight);
            }
            else
            {
                _tray.Bounds = new Rectangle(x, y, buttonWidth, buttonHeight);
                _quit.Bounds = new Rectangle(x + buttonWidth + gap, y, buttonWidth, buttonHeight);
            }
        }

        private int S(float value)
        {
            return (int)Math.Round(value * _scale);
        }

        private static GraphicsPath Rounded(RectangleF rect, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
