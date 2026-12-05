// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

namespace GlucoseTaskbar.UI
{
    internal class SegmentedControl : Control
    {
        private readonly List<(string Key, string Text)> items = [];
        private int selectedIndex = -1;
        private int hoveredIndex = -1;

        public SegmentedControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = Theme.Body;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public event EventHandler? SelectedKeyChanged;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string? SelectedKey
        {
            get => selectedIndex >= 0 ? items[selectedIndex].Key : null;
            set => Select(items.FindIndex(i => i.Key == value));
        }

        public void SetItems(IEnumerable<(string Key, string Text)> newItems)
        {
            string? key = SelectedKey;
            items.Clear();
            items.AddRange(newItems);
            selectedIndex = items.FindIndex(i => i.Key == key);
            Size = GetPreferredSize(Size.Empty);
            Invalidate();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int padding = Theme.Scale(this, 28);
            int width = items.Sum(i => TextRenderer.MeasureText(i.Text, Font).Width + padding) + 4;
            return new Size(width, Theme.Scale(this, 34));
        }

        private void Select(int index)
        {
            if (index == selectedIndex || index < -1 || index >= items.Count)
                return;
            selectedIndex = index;
            Invalidate();
            SelectedKeyChanged?.Invoke(this, EventArgs.Empty);
        }

        private List<Rectangle> SegmentBounds()
        {
            var bounds = new List<Rectangle>();
            int padding = Theme.Scale(this, 28);
            int total = items.Sum(i => TextRenderer.MeasureText(i.Text, Font).Width + padding);
            float scale = total > 0 ? (Width - 4f) / total : 1f;
            float x = 2;
            foreach (var item in items)
            {
                float w = (TextRenderer.MeasureText(item.Text, Font).Width + padding) * scale;
                bounds.Add(new Rectangle((int)x, 2, (int)w, Height - 4));
                x += w;
            }
            return bounds;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(Parent?.BackColor ?? Theme.Surface);

            float radius = Theme.Scale(this, 6);
            using (var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), radius))
            using (var brush = new SolidBrush(Theme.Input))
            using (var pen = new Pen(Focused && ShowFocusCues ? Theme.Text : Theme.Border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            List<Rectangle> segments = SegmentBounds();
            for (int i = 0; i < items.Count; i++)
            {
                Rectangle r = segments[i];
                if (i == selectedIndex || i == hoveredIndex)
                {
                    using var path = Theme.RoundedRect(new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), radius - 2);
                    using var brush = new SolidBrush(i == selectedIndex ? Theme.Accent : Theme.InputHover);
                    g.FillPath(brush, path);
                }
                Color fore = i == selectedIndex ? Theme.AccentText : Theme.Text;
                TextRenderer.DrawText(g, items[i].Text, Font, r, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = SegmentBounds().FindIndex(r => r.Contains(e.Location));
            if (index != hoveredIndex)
            {
                hoveredIndex = index;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoveredIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            int index = SegmentBounds().FindIndex(r => r.Contains(e.Location));
            if (index >= 0)
                Select(index);
            base.OnMouseDown(e);
        }

        protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left && selectedIndex > 0)
                Select(selectedIndex - 1);
            else if (e.KeyCode == Keys.Right && selectedIndex < items.Count - 1)
                Select(selectedIndex + 1);
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    }
}
