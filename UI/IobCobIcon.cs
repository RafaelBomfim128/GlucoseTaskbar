// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Drawing.Drawing2D;

namespace GlucoseTaskbar.UI
{
    internal enum IobCobKind
    {
        Insulin,
        Carbs,
    }

    // Syringe (IOB) and wheat (COB) drawn in code, sharp at any size. Coordinates use a 24 x 24 grid.
    internal sealed class IobCobIcon : Control
    {
        private static readonly Color SyringeBody = Color.FromArgb(96, 214, 228);
        private static readonly Color SyringeDetail = Color.FromArgb(28, 92, 104);
        private static readonly Color SyringeMetal = Color.FromArgb(200, 210, 214);
        private static readonly Color Grain = Color.FromArgb(246, 168, 38);
        private static readonly Color GrainShade = Color.FromArgb(188, 112, 14);

        private IobCobKind kind;

        public IobCobIcon()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        [System.ComponentModel.DefaultValue(IobCobKind.Insulin)]
        public IobCobKind Kind
        {
            get => kind;
            set
            {
                kind = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float size = Math.Min(ClientSize.Width, ClientSize.Height);
            g.TranslateTransform((ClientSize.Width - size) / 2f, (ClientSize.Height - size) / 2f);
            g.ScaleTransform(size / 24f, size / 24f);

            if (kind == IobCobKind.Insulin)
                DrawSyringe(g);
            else
                DrawWheat(g);
        }

        // Drawn horizontally (needle on the left) and turned 45 degrees, like the previous image
        private static void DrawSyringe(Graphics g)
        {
            g.TranslateTransform(12, 12);
            g.RotateTransform(45);
            g.ScaleTransform(1.15f, 1.15f);
            g.TranslateTransform(-12, -12);

            using (var needle = new Pen(SyringeMetal, 1.3f) { StartCap = LineCap.Round })
                g.DrawLine(needle, 0.8f, 12, 6, 12);

            using (var body = new SolidBrush(SyringeBody))
            {
                using (GraphicsPath barrel = Rounded(new RectangleF(5.5f, 8.8f, 11.5f, 6.4f), 1.2f))
                    g.FillPath(body, barrel);
                g.FillRectangle(body, 17, 11.2f, 3.6f, 1.6f);
                using (GraphicsPath thumb = Rounded(new RectangleF(20.4f, 8.4f, 2.4f, 7.2f), 0.8f))
                    g.FillPath(body, thumb);
                using (GraphicsPath grip = Rounded(new RectangleF(16.2f, 7.2f, 1.8f, 9.6f), 0.7f))
                    g.FillPath(body, grip);
            }

            using var ticks = new Pen(SyringeDetail, 0.9f);
            for (float x = 8f; x <= 14.5f; x += 2.2f)
                g.DrawLine(ticks, x, 8.8f, x, 11.4f);
        }

        // An ear of wheat: a stem with pairs of grains, leaning right
        private static void DrawWheat(Graphics g)
        {
            g.TranslateTransform(12, 12);
            g.RotateTransform(35);
            g.TranslateTransform(-12, -12);

            using (var stem = new Pen(GrainShade, 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(stem, 12, 5, 12, 23);

            using var fill = new SolidBrush(Grain);
            using var outline = new Pen(GrainShade, 0.7f);
            for (int i = 0; i < 4; i++)
            {
                float y = 7.2f + i * 3.6f;
                DrawGrain(g, fill, outline, 12 - 2.4f, y, -28);
                DrawGrain(g, fill, outline, 12 + 2.4f, y, 28);
            }
            DrawGrain(g, fill, outline, 12, 3.6f, 0);
        }

        private static void DrawGrain(Graphics g, Brush fill, Pen outline, float cx, float cy, float angle)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(angle);
            var grain = new RectangleF(-1.9f, -2.9f, 3.8f, 5.8f);
            g.FillEllipse(fill, grain);
            g.DrawEllipse(outline, grain);
            g.Restore(state);
        }

        private static GraphicsPath Rounded(RectangleF r, float radius)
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
