// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using GlucoseTaskbar.UI;

namespace GlucoseTaskbar
{
    // Topmost alert card that never takes focus, so it doesn't interrupt typing or games in borderless windows
    internal sealed class AlertForm : Form
    {
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private readonly Color accent;
        private readonly Label titleLabel;
        private readonly Label messageLabel;

        public event Action<int>? SnoozeRequested;
        public event EventHandler? DismissRequested;

        public AlertForm(Color accent, string glyph, string title, string message,
            IReadOnlyList<(int Minutes, string Text)> snoozeOptions, string snoozeLabel, string? dismissText)
        {
            this.accent = accent;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            DoubleBuffered = true;
            Theme.ApplyWindowChrome(this);
            Theme.SetBorderColor(this, Color.FromArgb(160, accent));

            int width = S(400);
            int left = S(64);
            var icon = new Label
            {
                Text = glyph,
                Font = new Font(Theme.Icons.FontFamily, 18f),
                ForeColor = accent,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(S(16), S(18), S(36), S(36)),
            };
            titleLabel = new Label
            {
                Text = title,
                Font = Theme.CardTitle,
                ForeColor = Theme.Text,
                AutoSize = true,
                MaximumSize = new Size(width - left - S(16), 0),
                Location = new Point(left, S(16)),
            };
            messageLabel = new Label
            {
                Text = message,
                ForeColor = Theme.Text,
                AutoSize = true,
                MaximumSize = new Size(width - left - S(16), 0),
                Location = new Point(left, S(42)),
            };
            Controls.AddRange([icon, titleLabel, messageLabel]);

            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                BackColor = Theme.Surface,
                Location = new Point(left, 0),
            };
            if (snoozeOptions.Count > 0)
            {
                buttons.Controls.Add(new Label
                {
                    Text = snoozeLabel,
                    ForeColor = Theme.TextMuted,
                    Font = Theme.BodySmall,
                    AutoSize = true,
                    Margin = new Padding(0, S(8), S(6), 0),
                });
            }
            foreach (var (minutes, text) in snoozeOptions)
                buttons.Controls.Add(SmallButton(text, FlatButtonStyle.Secondary, () => SnoozeRequested?.Invoke(minutes)));
            if (dismissText != null)
                buttons.Controls.Add(SmallButton(dismissText, FlatButtonStyle.Primary, () => DismissRequested?.Invoke(this, EventArgs.Empty)));
            Controls.Add(buttons);

            ClientSize = new Size(width, S(100));
            LayoutContent(buttons);
        }

        private int S(int value) => Theme.Scale(this, value);

        private FlatButton SmallButton(string text, FlatButtonStyle style, Action onClick)
        {
            var button = new FlatButton { Text = text, ButtonStyle = style, Font = Theme.BodySmall, Margin = new Padding(0, 0, S(6), 0) };
            button.Size = new Size(TextRenderer.MeasureText(text, Theme.BodySmall).Width + S(20), S(30));
            button.Click += (_, _) => onClick();
            return button;
        }

        private void LayoutContent(Control buttons)
        {
            messageLabel.Top = titleLabel.Bottom + S(4);
            buttons.Top = messageLabel.Bottom + S(14);
            ClientSize = new Size(ClientSize.Width, buttons.Top + buttons.PreferredSize.Height + S(16));
        }

        public void UpdateText(string title, string message)
        {
            if (titleLabel.Text == title && messageLabel.Text == message)
                return;
            titleLabel.Text = title;
            messageLabel.Text = message;
            LayoutContent(Controls.OfType<FlowLayoutPanel>().First());
        }

        protected override bool ShowWithoutActivation => true;

        // Topmost through the style, because setting TopMost later would activate the window
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var brush = new SolidBrush(accent);
            e.Graphics.FillRectangle(brush, 0, 0, S(4), Height);
        }
    }
}
