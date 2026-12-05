// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Globalization;

namespace GlucoseTaskbar.UI
{
    // Newest-first list of readings: time, value, trend arrow and delta
    internal class ReadingsList : ListBox
    {
        private decimal minTarget = 70;
        private decimal maxTarget = 180;

        public ReadingsList()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            IntegralHeight = false;
        }

        // Column x offsets, shared with the header painted by the form
        public int[] Columns => [S(12), S(132), S(190), S(226)];

        private int S(int value) => Theme.Scale(this, value);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ItemHeight = S(30);
            Theme.UseDarkScrollbars(this);
        }

        public void SetReadings(IEnumerable<GlucoseReading> newestFirst, decimal min, decimal max)
        {
            minTarget = min;
            maxTarget = max;
            long? selected = (SelectedItem as GlucoseReading)?.Date;
            int top = TopIndex;

            BeginUpdate();
            Items.Clear();
            foreach (GlucoseReading reading in newestFirst)
                Items.Add(reading);
            if (selected.HasValue)
            {
                for (int i = 0; i < Items.Count; i++)
                    if (((GlucoseReading)Items[i]).Date == selected.Value)
                    {
                        SelectedIndex = i;
                        break;
                    }
            }
            if (top < Items.Count)
                TopIndex = top;
            EndUpdate();
        }

        public static string FormatTime(long ms)
        {
            DateTime local = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
            string time = local.ToString("t", CultureInfo.CurrentCulture);
            return local.Date == DateTime.Today ? time : $"{local.ToString("ddd", CultureInfo.CurrentCulture)} {time}";
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count)
                return;

            Graphics g = e.Graphics;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var back = new SolidBrush(selected ? Theme.Input : Theme.Surface))
                g.FillRectangle(back, e.Bounds);

            var reading = (GlucoseReading)Items[e.Index];
            int[] columns = Columns;
            Rectangle Cell(int column, int width) => new(e.Bounds.X + columns[column], e.Bounds.Y, width, e.Bounds.Height);
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

            TextRenderer.DrawText(g, FormatTime(reading.Date), Font, Cell(0, columns[1] - columns[0]), Theme.TextMuted, flags);
            TextRenderer.DrawText(g, reading.Sgv.ToString(CultureInfo.CurrentCulture), Theme.BodyStrong, Cell(1, columns[2] - columns[1]),
                GlucoseChart.ColorFor(reading.Sgv, minTarget, maxTarget), flags);
            TextRenderer.DrawText(g, NightscoutParser.GetSymbol(reading.Direction), Font, Cell(2, columns[3] - columns[2]), Theme.Text, flags);
            TextRenderer.DrawText(g, reading.Delta.HasValue ? NightscoutParser.FormatDelta(reading.Delta) : "—", Font,
                Cell(3, Math.Max(0, e.Bounds.Width - columns[3])), Theme.TextMuted, flags);
        }
    }
}
