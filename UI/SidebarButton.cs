// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

namespace GlucoseTaskbar.UI
{
    internal class SidebarButton : Button
    {
        private bool hovered;
        private bool selected;

        public SidebarButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Theme.Body;
            Height = 40;
            Dock = DockStyle.Top;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
        public string Glyph { get; set; } = string.Empty;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Selected
        {
            get => selected;
            set
            {
                selected = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(Parent?.BackColor ?? Theme.Sidebar);

            int side = Theme.Scale(this, 8);
            RectangleF item = new(side, 2, Width - side * 2, Height - 4);
            if (selected || hovered)
            {
                using var path = Theme.RoundedRect(item, Theme.Scale(this, 6));
                using var brush = new SolidBrush(selected ? Theme.Surface : Color.FromArgb(26, 28, 32));
                g.FillPath(brush, path);
            }
            if (selected)
            {
                int barHeight = Theme.Scale(this, 16);
                using var path = Theme.RoundedRect(new RectangleF(item.X, (Height - barHeight) / 2f, Theme.Scale(this, 3), barHeight), 1.5f);
                using var brush = new SolidBrush(Theme.Accent);
                g.FillPath(brush, path);
            }

            Color fore = selected ? Theme.Text : Theme.TextMuted;
            int iconLeft = side + Theme.Scale(this, 14);
            int iconWidth = Theme.Scale(this, 20);
            TextRenderer.DrawText(g, Glyph, Theme.Icons, new Rectangle(iconLeft, 0, iconWidth, Height), fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            int textLeft = iconLeft + iconWidth + Theme.Scale(this, 12);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(textLeft, 0, Width - textLeft - side, Height), fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
    }
}
