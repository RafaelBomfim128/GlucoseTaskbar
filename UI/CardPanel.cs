// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

namespace GlucoseTaskbar.UI
{
    internal class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            Dock = DockStyle.Top;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(Parent?.BackColor ?? Theme.Background);
            using var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.Scale(this, 8));
            using var brush = new SolidBrush(BackColor);
            using var pen = new Pen(Theme.Border);
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }

        private readonly HashSet<Control> collapsed = [];

        public bool IsCollapsed(Control child) => collapsed.Contains(child);

        // Visible can't be read back while the card's page is hidden, so collapsed children are tracked here
        public void SetCollapsed(Control child, bool value)
        {
            if (value)
                collapsed.Add(child);
            else
                collapsed.Remove(child);
            child.Visible = !value;
            FitHeight();
        }

        // Children are stacked with Dock = Top, so the card height is their sum
        public void FitHeight()
        {
            int height = Padding.Vertical;
            foreach (Control child in Controls)
                if (!collapsed.Contains(child))
                    height += child.Height;
            Height = height;
        }
    }
}
