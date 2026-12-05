// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

namespace GlucoseTaskbar.UI
{
    // Small "i" button: short tip on hover, full explanation (InformationForm) on click
    internal class InfoIcon : Control
    {
        private bool hovered;

        public InfoIcon()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            Size = new Size(18, 18);
            Margin = new Padding(6, 0, 0, 0);
            TabStop = true;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
        public string HelpKey { get; set; } = string.Empty;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Image? HelpImage { get; set; }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            Size = new Size(Theme.Scale(this, 18), Theme.Scale(this, 18));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(Parent?.BackColor ?? Theme.Surface);

            Color color = hovered || (Focused && ShowFocusCues) ? Theme.Accent : Theme.TextMuted;
            RectangleF circle = new(1, 1, Width - 3, Height - 3);
            using (var pen = new Pen(color, 1.4f))
                g.DrawEllipse(pen, circle);

            float cx = circle.X + circle.Width / 2f;
            float dot = Math.Max(2f, circle.Width / 8f);
            using var brush = new SolidBrush(color);
            g.FillEllipse(brush, cx - dot / 2, circle.Y + circle.Height * 0.22f, dot, dot);
            g.FillRectangle(brush, cx - dot / 2, circle.Y + circle.Height * 0.42f, dot, circle.Height * 0.36f);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space)
                OnClick(EventArgs.Empty);
            base.OnKeyDown(e);
        }
    }
}
