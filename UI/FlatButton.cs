// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

namespace GlucoseTaskbar.UI
{
    internal enum FlatButtonStyle
    {
        Primary,
        Secondary,
        Danger,
    }

    internal class FlatButton : Button
    {
        private bool hovered;
        private bool pressed;

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Theme.Body;
            Size = new Size(120, 36);
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
        public FlatButtonStyle ButtonStyle { get; set; } = FlatButtonStyle.Secondary;

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = TextRenderer.MeasureText(Text, Font);
            return new Size(Math.Max(text.Width + Theme.Scale(this, 32), Theme.Scale(this, 96)), Theme.Scale(this, 36));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(Parent?.BackColor ?? Theme.Background);

            (Color back, Color fore) = ButtonStyle switch
            {
                FlatButtonStyle.Primary => (hovered ? Theme.AccentHover : Theme.Accent, Theme.AccentText),
                FlatButtonStyle.Danger => (hovered ? Color.FromArgb(70, Theme.Danger) : Color.FromArgb(40, Theme.Danger), Theme.Danger),
                _ => (hovered ? Theme.InputHover : Theme.Input, Theme.Text),
            };
            if (!Enabled)
                (back, fore) = (Theme.Input, Theme.TextMuted);
            if (pressed)
                back = ControlPaint.Dark(back, 0.05f);

            RectangleF bounds = new(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(bounds, Theme.Scale(this, 6)))
            {
                using var brush = new SolidBrush(back);
                g.FillPath(brush, path);
                if (ButtonStyle == FlatButtonStyle.Secondary || (Focused && ShowFocusCues))
                {
                    using var pen = new Pen(Focused && ShowFocusCues ? Theme.Text : Theme.Border);
                    g.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    }
}
