// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Drawing.Drawing2D;
using System.Globalization;

namespace GlucoseTaskbar.UI
{
    internal class GlucoseChart : Control
    {
        public const int UrgentLow = 55;
        private const long HourMs = 3600 * 1000;

        private List<GlucoseReading> readings = [];
        private int hours = 3;
        private long endMs;
        private decimal minTarget = 70;
        private decimal maxTarget = 180;
        private int hoverIndex = -1;
        private long? highlightedDate;
        private string? message;

        public GlucoseChart()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            Font = Theme.BodySmall;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string? Message
        {
            get => message;
            set { message = value; Invalidate(); }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public long? HighlightedDate
        {
            get => highlightedDate;
            set { highlightedDate = value; Invalidate(); }
        }

        public static Color ColorFor(int sgv, decimal min, decimal max) =>
            sgv < UrgentLow ? Theme.Danger : sgv < min || sgv > max ? Theme.Warning : Theme.Accent;

        // readings must be sorted by date, oldest first
        public void SetData(List<GlucoseReading> readingsAscending, long nowMs, int rangeHours, decimal min, decimal max)
        {
            long start = nowMs - rangeHours * HourMs;
            readings = readingsAscending.Where(r => r.Date >= start && r.Date <= nowMs + 5 * 60 * 1000).ToList();
            endMs = nowMs;
            hours = rangeHours;
            minTarget = min;
            maxTarget = max;
            hoverIndex = -1;
            Invalidate();
        }

        private int S(int value) => Theme.Scale(this, value);

        private Rectangle PlotArea => new(S(44), S(14), Math.Max(1, Width - S(44) - S(16)), Math.Max(1, Height - S(14) - S(30)));

        private long StartMs => endMs - hours * HourMs;

        private (int Min, int Max) YRange()
        {
            int dataMax = readings.Count > 0 ? readings.Max(r => r.Sgv) : 0;
            int dataMin = readings.Count > 0 ? readings.Min(r => r.Sgv) : 40;
            int top = Math.Max(250, (int)Math.Ceiling((Math.Max(dataMax, (int)maxTarget) + 10) / 50.0) * 50);
            int bottom = dataMin < 40 ? 0 : 40;
            return (bottom, Math.Min(top, 450));
        }

        private float X(long date, Rectangle plot) => plot.Left + (float)(date - StartMs) / (endMs - StartMs) * plot.Width;

        private static float Y(double sgv, Rectangle plot, (int Min, int Max) range)
        {
            double clamped = Math.Clamp(sgv, range.Min, range.Max);
            return plot.Bottom - (float)((clamped - range.Min) / (range.Max - range.Min) * plot.Height);
        }

        private static DateTime Local(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(BackColor);
            if (endMs == 0)
            {
                DrawMessage(g);
                return;
            }

            Rectangle plot = PlotArea;
            var range = YRange();

            float bandTop = Y((double)maxTarget, plot, range);
            float bandBottom = Y((double)minTarget, plot, range);
            using (var band = new SolidBrush(Color.FromArgb(22, Theme.Accent)))
                g.FillRectangle(band, plot.Left, bandTop, plot.Width, bandBottom - bandTop);

            DrawGrid(g, plot, range);

            using (var targetPen = new Pen(Color.FromArgb(110, Theme.Accent), 1f) { DashStyle = DashStyle.Dash })
            {
                g.DrawLine(targetPen, plot.Left, bandTop, plot.Right, bandTop);
                g.DrawLine(targetPen, plot.Left, bandBottom, plot.Right, bandBottom);
            }
            using (var lowPen = new Pen(Color.FromArgb(90, Theme.Danger), 1f) { DashStyle = DashStyle.Dot })
            {
                float yLow = Y(UrgentLow, plot, range);
                g.DrawLine(lowPen, plot.Left, yLow, plot.Right, yLow);
            }

            DrawPoints(g, plot, range);
            DrawHover(g, plot, range);

            if (readings.Count == 0)
                DrawMessage(g);
        }

        private void DrawGrid(Graphics g, Rectangle plot, (int Min, int Max) range)
        {
            using var gridPen = new Pen(Color.FromArgb(44, 47, 54));
            var flags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
            for (int value = (range.Min + 49) / 50 * 50; value <= range.Max; value += 50)
            {
                float y = Y(value, plot, range);
                g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                TextRenderer.DrawText(g, value.ToString(CultureInfo.CurrentCulture), Font,
                    new Rectangle(0, (int)y - S(10), plot.Left - S(8), S(20)), Theme.TextMuted, flags);
            }

            int stepMinutes = hours switch { <= 3 => 30, <= 6 => 60, <= 12 => 120, _ => 180 };
            DateTime start = Local(StartMs);
            DateTime tick = start.Date.AddMinutes(Math.Ceiling(start.TimeOfDay.TotalMinutes / stepMinutes) * stepMinutes);
            DateTime end = Local(endMs);
            for (; tick <= end; tick = tick.AddMinutes(stepMinutes))
            {
                long ms = new DateTimeOffset(tick).ToUnixTimeMilliseconds();
                float x = X(ms, plot);
                g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
                TextRenderer.DrawText(g, tick.ToString("t", CultureInfo.CurrentCulture), Font,
                    new Rectangle((int)x - S(40), plot.Bottom + S(6), S(80), S(20)), Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding);
            }
        }

        private void DrawPoints(Graphics g, Rectangle plot, (int Min, int Max) range)
        {
            if (readings.Count == 0)
                return;

            float preferred = hours switch { <= 3 => 4f, <= 6 => 3.5f, <= 12 => 3f, _ => 2.5f };
            float spacing = plot.Width / (float)Math.Max(1, readings.Count);
            float radius = Math.Max(1.5f, Math.Min(preferred, spacing * 0.6f)) * DeviceDpi / 96f;

            using var accent = new SolidBrush(Theme.Accent);
            using var warning = new SolidBrush(Theme.Warning);
            using var danger = new SolidBrush(Theme.Danger);
            foreach (GlucoseReading reading in readings)
            {
                Color color = ColorFor(reading.Sgv, minTarget, maxTarget);
                Brush brush = color == Theme.Danger ? danger : color == Theme.Warning ? warning : accent;
                float x = X(reading.Date, plot);
                float y = Y(reading.Sgv, plot, range);
                g.FillEllipse(brush, x - radius, y - radius, radius * 2, radius * 2);
            }
        }

        private void DrawHover(Graphics g, Rectangle plot, (int Min, int Max) range)
        {
            int index = hoverIndex;
            if (index < 0 && highlightedDate.HasValue)
                index = readings.FindIndex(r => r.Date == highlightedDate.Value);
            if (index < 0 || index >= readings.Count)
                return;

            GlucoseReading reading = readings[index];
            float x = X(reading.Date, plot);
            float y = Y(reading.Sgv, plot, range);
            using (var linePen = new Pen(Color.FromArgb(90, Theme.Text)) { DashStyle = DashStyle.Dot })
                g.DrawLine(linePen, x, plot.Top, x, plot.Bottom);

            float ring = S(6);
            Color color = ColorFor(reading.Sgv, minTarget, maxTarget);
            using (var fill = new SolidBrush(color))
            using (var ringPen = new Pen(Theme.Text, 2f))
            {
                g.FillEllipse(fill, x - ring, y - ring, ring * 2, ring * 2);
                g.DrawEllipse(ringPen, x - ring, y - ring, ring * 2, ring * 2);
            }

            string value = $"{reading.Sgv}  {NightscoutParser.GetSymbol(reading.Direction)}  {NightscoutParser.FormatDelta(reading.Delta)}";
            string time = ReadingsList.FormatTime(reading.Date);
            Size valueSize = TextRenderer.MeasureText(value, Theme.BodyStrong);
            Size timeSize = TextRenderer.MeasureText(time, Font);
            int padding = S(10);
            int boxWidth = Math.Max(valueSize.Width, timeSize.Width) + padding * 2;
            int boxHeight = valueSize.Height + timeSize.Height + padding * 2 - S(2);

            float left = x + S(14);
            if (left + boxWidth > plot.Right)
                left = x - S(14) - boxWidth;
            float top = Math.Clamp(y - boxHeight / 2f, plot.Top, plot.Bottom - boxHeight);
            var box = new RectangleF(left, top, boxWidth, boxHeight);
            using (var path = Theme.RoundedRect(box, S(6)))
            using (var back = new SolidBrush(Theme.Input))
            using (var border = new Pen(Theme.Border))
            {
                g.FillPath(back, path);
                g.DrawPath(border, path);
            }
            TextRenderer.DrawText(g, value, Theme.BodyStrong, new Point((int)left + padding, (int)top + padding - S(1)), color);
            TextRenderer.DrawText(g, time, Font, new Point((int)left + padding, (int)top + padding + valueSize.Height - S(2)), Theme.TextMuted);
        }

        private void DrawMessage(Graphics g)
        {
            if (string.IsNullOrEmpty(message))
                return;
            TextRenderer.DrawText(g, message, Theme.Body, ClientRectangle, Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = -1;
            if (readings.Count > 0 && endMs > 0)
            {
                Rectangle plot = PlotArea;
                float best = S(24);
                for (int i = 0; i < readings.Count; i++)
                {
                    float distance = Math.Abs(X(readings[i].Date, plot) - e.X);
                    if (distance < best)
                    {
                        best = distance;
                        index = i;
                    }
                }
            }
            if (index != hoverIndex)
            {
                hoverIndex = index;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverIndex = -1;
            Invalidate();
        }
    }
}
