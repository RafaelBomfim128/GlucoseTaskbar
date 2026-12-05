// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace GlucoseTaskbar.UI
{
    // Bordered host for a borderless TextBox, so the frame can follow the dark theme
    internal class ThemedTextBox : UserControl
    {
        private bool hovered;

        public ThemedTextBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.Input;
            Inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Input,
                ForeColor = Theme.Text,
                Font = Theme.Body,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
            };
            Inner.GotFocus += (_, _) => Invalidate();
            Inner.LostFocus += (_, _) => Invalidate();
            Inner.MouseEnter += (_, _) => { hovered = true; Invalidate(); };
            Inner.MouseLeave += (_, _) => { hovered = false; Invalidate(); };
            Inner.TextChanged += (_, e) => OnTextChanged(e);
            Controls.Add(Inner);
            Size = new Size(260, 34);
        }

        public TextBox Inner { get; }

        [AllowNull]
        [Browsable(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public override string Text
        {
            get => Inner.Text;
            set => Inner.Text = value ?? string.Empty;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int side = Theme.Scale(this, 10);
            Inner.SetBounds(side, (Height - Inner.Height) / 2, Width - side * 2, Inner.Height);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { Inner.Focus(); base.OnClick(e); }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(Parent?.BackColor ?? Theme.Surface);
            using var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.Scale(this, 6));
            using var brush = new SolidBrush(Theme.Input);
            Color border = Inner.Focused ? Theme.Accent : hovered ? Theme.TextMuted : Theme.Border;
            using var pen = new Pen(border, Inner.Focused ? 1.5f : 1f);
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
    }
}
