using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sahran
{
    /// <summary>The single big round button that toggles "stay awake".</summary>
    internal sealed class PowerButton : Control
    {
        private bool _hover;
        private bool _pressed;

        public PowerButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        public bool Active { get; set; }

        /// <summary>0..1, used for the subtle "breathing" glow while active.</summary>
        public float Glow { get; set; } = 1f;

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float s = Math.Min(Width, Height);
            if (s <= 4)
            {
                return;
            }

            float margin = s * 0.11f;
            float d = s - margin * 2f;
            float cx = Width / 2f;
            float cy = Height / 2f;
            var circle = new RectangleF(cx - d / 2f, cy - d / 2f, d, d);

            // Soft ring glow when active.
            if (Active)
            {
                for (int i = 5; i >= 1; i--)
                {
                    float t = i / 5f;
                    int alpha = (int)(30 * (1f - t) * (0.35f + 0.65f * Glow));
                    if (alpha <= 0)
                    {
                        continue;
                    }

                    using (var pen = new Pen(Color.FromArgb(alpha, 34, 197, 94), s * 0.022f * i))
                    {
                        var r = circle;
                        float grow = s * 0.011f * i;
                        r.Inflate(grow, grow);
                        g.DrawEllipse(pen, r);
                    }
                }

                using (var pen = new Pen(Color.FromArgb((int)(70 + 50 * Glow), 34, 197, 94), Math.Max(1f, s * 0.012f)))
                {
                    g.DrawEllipse(pen, circle);
                }
            }

            // Button body.
            Color top = Active ? Color.FromArgb(26, 78, 56) : Color.FromArgb(32, 37, 49);
            Color bottom = Active ? Color.FromArgb(13, 48, 35) : Color.FromArgb(19, 23, 31);

            float lift = _pressed ? -0.04f : (_hover ? 0.10f : 0f);
            top = Shift(top, lift);
            bottom = Shift(bottom, lift);

            using (var brush = new LinearGradientBrush(circle, top, bottom, 90f))
            {
                g.FillEllipse(brush, circle);
            }

            using (var pen = new Pen(
                Active ? Color.FromArgb(70, 140, 112) : Color.FromArgb(48, 56, 72),
                Math.Max(1f, s * 0.006f)))
            {
                var edge = circle;
                edge.Inflate(-0.5f, -0.5f);
                g.DrawEllipse(pen, edge);
            }

            // Power glyph.
            float glyph = d * 0.40f;
            float thickness = Math.Max(2f, s * 0.030f);
            Color glyphColor = Active ? Color.FromArgb(236, 253, 245) : Color.FromArgb(150, 160, 178);

            using (var pen = new Pen(glyphColor, thickness))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                var arc = new RectangleF(cx - glyph / 2f, cy - glyph * 0.40f, glyph, glyph);
                g.DrawArc(pen, arc, -52f, 284f);
                g.DrawLine(pen, cx, cy - glyph * 0.66f, cx, cy - glyph * 0.04f);
            }
        }

        private static Color Shift(Color color, float amount)
        {
            if (amount == 0f)
            {
                return color;
            }

            int target = amount > 0f ? 255 : 0;
            float k = Math.Abs(amount);

            return Color.FromArgb(
                (int)(color.R + (target - color.R) * k),
                (int)(color.G + (target - color.G) * k),
                (int)(color.B + (target - color.B) * k));
        }
    }

    /// <summary>Custom close button, drawn as a crisp X with a rounded hit area.</summary>
    internal sealed class CloseButton : Control
    {
        private bool _hover;

        public CloseButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float side = Math.Min(Width, Height);

            if (_hover)
            {
                var box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                using (var path = Rounded(box, side * 0.30f))
                using (var brush = new SolidBrush(Theme.SurfaceHover))
                {
                    g.FillPath(brush, path);
                }
            }

            float pad = side * 0.30f;
            float stroke = Math.Max(1.4f, side * 0.058f);
            var color = _hover ? Theme.Text : Theme.Muted;

            using (var pen = new Pen(color, stroke))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                float left = (Width - side) / 2f + pad;
                float right = left + (side - pad * 2f);
                float top = (Height - side) / 2f + pad;
                float bottom = top + (side - pad * 2f);

                g.DrawLine(pen, left, top, right, bottom);
                g.DrawLine(pen, right, top, left, bottom);
            }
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

    /// <summary>Small pill in the header that switches the UI language (EN / AR).</summary>
    internal sealed class LangButton : Control
    {
        private bool _hover;

        public LangButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (var path = Rounded(box, box.Height / 2f))
            {
                using (var brush = new SolidBrush(_hover ? Theme.SurfaceHover : Theme.Surface))
                {
                    g.FillPath(brush, path);
                }

                using (var pen = new Pen(_hover ? Color.FromArgb(64, 74, 92) : Theme.Border))
                {
                    g.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(0, 0, Width, Height),
                _hover ? Theme.Text : Theme.Muted,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding |
                TextFormatFlags.NoPrefix);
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

    /// <summary>Rounded text button used by the close prompt.</summary>
    internal sealed class PillButton : Control
    {
        private bool _hover;
        private bool _pressed;

        public PillButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = new Font("Segoe UI", 9f);
        }

        public bool Primary { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _pressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = Math.Min(box.Height / 2f, 11f);

            Color fill;
            Color text;
            Color border;

            if (Primary)
            {
                fill = _pressed ? Color.FromArgb(22, 163, 110) : (_hover ? Color.FromArgb(72, 226, 169) : Theme.Accent);
                text = Color.FromArgb(7, 19, 14);
                border = fill;
            }
            else
            {
                fill = _pressed ? Color.FromArgb(16, 20, 27) : (_hover ? Theme.SurfaceHover : Theme.Surface);
                text = _hover ? Theme.Text : Color.FromArgb(201, 210, 224);
                border = _hover ? Color.FromArgb(62, 72, 90) : Theme.Border;
            }

            using (var path = Rounded(box, radius))
            {
                using (var brush = new SolidBrush(fill))
                {
                    g.FillPath(brush, path);
                }

                using (var pen = new Pen(border))
                {
                    g.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(0, 0, Width, Height),
                text,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix);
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
