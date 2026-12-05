// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

namespace GlucoseTaskbar.UI
{
    internal class ToggleSwitch : CheckBox
    {
        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            Cursor = Cursors.Hand;
            Size = new Size(44, 24);
            Margin = new Padding(3);
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            Size = new Size(Theme.Scale(this, 44), Theme.Scale(this, 24));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(Parent?.BackColor ?? Theme.Surface);

            RectangleF track = new(1, 1, Width - 3, Height - 3);
            Color trackColor = !Enabled ? Theme.Border : Checked ? Theme.Accent : Theme.ToggleOff;
            using (var path = Theme.RoundedRect(track, track.Height / 2))
            using (var brush = new SolidBrush(trackColor))
                g.FillPath(brush, path);

            if (Focused && ShowFocusCues)
            {
                using var path = Theme.RoundedRect(track, track.Height / 2);
                using var pen = new Pen(Theme.Text, 1.5f);
                g.DrawPath(pen, path);
            }

            float knob = track.Height - 6;
            float x = Checked ? track.Right - knob - 3 : track.X + 3;
            using var knobBrush = new SolidBrush(Checked ? Color.White : Theme.Text);
            g.FillEllipse(knobBrush, x, track.Y + 3, knob, knob);
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }
    }
}
