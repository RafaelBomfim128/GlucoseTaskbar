// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.ComponentModel;
using System.Globalization;

namespace GlucoseTaskbar.UI
{
    // Numeric input with themed - / + buttons, replacing the light NumericUpDown
    internal class NumberBox : UserControl
    {
        private readonly TextBox textBox;
        private readonly Label minusButton;
        private readonly Label plusButton;
        private decimal value;

        public NumberBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.Input;

            textBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Input,
                ForeColor = Theme.Text,
                Font = Theme.Body,
                TextAlign = HorizontalAlignment.Center,
            };
            textBox.Leave += (_, _) => CommitText();
            textBox.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter) { CommitText(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Up) { Step(1); e.Handled = true; }
                else if (e.KeyCode == Keys.Down) { Step(-1); e.Handled = true; }
            };
            textBox.MouseWheel += (_, e) => Step(Math.Sign(e.Delta));

            minusButton = CreateStepButton("−", -1);
            plusButton = CreateStepButton("+", 1);
            Controls.AddRange([textBox, minusButton, plusButton]);
            Size = new Size(120, 34);
            UpdateText();
        }

        public event EventHandler? ValueChanged;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public decimal Minimum { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public decimal Maximum { get; set; } = 100;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public decimal Increment { get; set; } = 1;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public int DecimalPlaces { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public decimal Value
        {
            get => value;
            set
            {
                decimal clamped = Math.Round(Math.Clamp(value, Minimum, Maximum), DecimalPlaces);
                bool changed = clamped != this.value;
                this.value = clamped;
                UpdateText();
                if (changed)
                    ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private Label CreateStepButton(string text, int direction)
        {
            var button = new Label
            {
                Text = text,
                Font = Theme.BodyStrong,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.Input,
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
            };
            button.MouseEnter += (_, _) => button.ForeColor = Theme.Accent;
            button.MouseLeave += (_, _) => button.ForeColor = Theme.TextMuted;
            button.MouseDown += (_, _) => { CommitText(); Step(direction); };
            return button;
        }

        private void Step(int direction) => Value += Increment * direction;

        private void CommitText()
        {
            if (decimal.TryParse(textBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal parsed))
                Value = parsed;
            else
                UpdateText();
        }

        private void UpdateText() => textBox.Text = value.ToString("F" + DecimalPlaces, CultureInfo.CurrentCulture);

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int button = Math.Min(Height - 4, Theme.Scale(this, 28));
            minusButton.SetBounds(2, 2, button, Height - 4);
            plusButton.SetBounds(Width - button - 2, 2, button, Height - 4);
            textBox.SetBounds(button + 2, (Height - textBox.Height) / 2, Width - button * 2 - 4, textBox.Height);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);
            g.Clear(Parent?.BackColor ?? Theme.Surface);
            using var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.Scale(this, 6));
            using var brush = new SolidBrush(Theme.Input);
            using var pen = new Pen(textBox.Focused ? Theme.Accent : Theme.Border);
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }

        protected override void OnEnter(EventArgs e) { Invalidate(); base.OnEnter(e); }
        protected override void OnLeave(EventArgs e) { Invalidate(); base.OnLeave(e); }
    }
}
