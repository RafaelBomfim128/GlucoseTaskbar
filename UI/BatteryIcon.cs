// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Drawing.Drawing2D;

namespace GlucoseTaskbar.UI
{
    // Battery drawn in code so it stays sharp at any widget size; stale data is shown in grey
    internal sealed class BatteryIcon : Control
    {
        private const int SegmentCount = 5;

        private static readonly Color[] LevelColors =
        [
            Color.FromArgb(232, 58, 58),
            Color.FromArgb(255, 160, 0),
            Color.FromArgb(214, 222, 30),
            Color.FromArgb(110, 204, 0),
            Color.FromArgb(84, 152, 0),
        ];

        private static readonly Color Body = Color.FromArgb(236, 236, 236);
        private static readonly Color StaleBody = Color.FromArgb(128, 128, 128);
        private static readonly Color StaleSegment = Color.FromArgb(80, 80, 80);
        private static readonly Color ClockFace = Color.FromArgb(250, 204, 21);
        private static readonly Color ClockHands = Color.FromArgb(40, 40, 40);

        private int percent = -1;
        private bool stale;

        public BatteryIcon()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetValue(int percent, bool stale)
        {
            if (this.percent == percent && this.stale == stale)
                return;
            this.percent = percent;
            this.stale = stale;
            Invalidate();
        }

        // -1 when there is no valid value
        internal static int Segments(int percent) => percent switch
        {
            0 or 1 => 0,
            >= 2 and < 20 => 1,
            >= 20 and < 40 => 2,
            >= 40 and < 60 => 3,
            >= 60 and < 80 => 4,
            >= 80 and <= 100 => 5,
            _ => -1,
        };

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            int height = ClientSize.Height;
            int bodyWidth = Math.Min(ClientSize.Width, (int)Math.Round(height * 0.44));
            int capHeight = Math.Max(2, (int)Math.Round(height * 0.07));
            int capWidth = Math.Max(2, (int)Math.Round(bodyWidth * 0.4));
            int padding = Math.Max(2, (int)Math.Round(height / 18.0));
            int gap = Math.Max(1, (int)Math.Round(height / 36.0));
            int left = (ClientSize.Width - bodyWidth) / 2;

            int segments = Segments(percent);
            Color bodyColor = stale && segments >= 0 ? StaleBody : Body;
            var bodyRect = new Rectangle(left, capHeight, bodyWidth, height - capHeight);

            using (var brush = new SolidBrush(bodyColor))
            {
                g.FillRectangle(brush, left + (bodyWidth - capWidth) / 2, 0, capWidth, capHeight);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using GraphicsPath path = RoundedRectangle(bodyRect, Math.Max(1.5f, height / 16f));
                g.FillPath(brush, path);
                g.SmoothingMode = SmoothingMode.None;
            }

            Rectangle inner = Rectangle.Inflate(bodyRect, -padding, -padding);
            if (segments < 0)
            {
                DrawClock(g, inner);
                return;
            }

            using var segmentBrush = new SolidBrush(stale ? StaleSegment : segments > 0 ? LevelColors[segments - 1] : Body);
            float unit = (inner.Height + gap) / (float)SegmentCount;
            for (int i = 0; i < segments; i++)
            {
                int bottom = inner.Bottom - (int)Math.Round(i * unit);
                int top = inner.Bottom - (int)Math.Round((i + 1) * unit) + gap;
                g.FillRectangle(segmentBrush, inner.Left, top, inner.Width, bottom - top);
            }
        }

        private static void DrawClock(Graphics g, Rectangle area)
        {
            int size = area.Width;
            var face = new RectangleF(area.Left, area.Top + (area.Height - size) / 2f, size, size);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Default;
            using (var brush = new SolidBrush(ClockFace))
                g.FillEllipse(brush, face);
            var center = new PointF(face.X + size / 2f, face.Y + size / 2f);
            using var pen = new Pen(ClockHands, Math.Max(1.2f, size / 9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, center, new PointF(center.X, face.Y + size * 0.2f));
            g.DrawLine(pen, center, new PointF(face.X + size * 0.75f, center.Y + size * 0.15f));
        }

        private static GraphicsPath RoundedRectangle(Rectangle r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
