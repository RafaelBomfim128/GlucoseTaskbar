// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Resources;
using GlucoseTaskbar.UI;

namespace GlucoseTaskbar
{
    public partial class InformationForm : Form
    {
        private const int ContentWidth = 560;

        public InformationForm(string title, string description, Image? image = null)
        {
            InitializeComponent();
            AutoSize = false;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Theme.ApplyWindowChrome(this);

            var resourceManager = new ResourceManager("GlucoseTaskbar.Resources", typeof(Program).Assembly);
            Text = title;
            BuildLayout(title, description, image, resourceManager.GetString("InformationOkButton") ?? "OK");
        }

        private int S(int value) => Theme.Scale(this, value);

        private void BuildLayout(string title, string description, Image? image, string okText)
        {
            int width = S(ContentWidth);
            var layout = new TableLayoutPanel
            {
                ColumnCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(S(28), S(24)),
                BackColor = Theme.Background,
            };

            var titleRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, S(12)), BackColor = Theme.Background };
            titleRow.Controls.Add(new PictureBox
            {
                Image = Properties.Resources.thinking_face,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(S(32), S(32)),
                Margin = new Padding(0, 0, S(12), 0),
            });
            titleRow.Controls.Add(new Label
            {
                Text = title,
                Font = new Font(Theme.CardTitle.FontFamily, 14f, FontStyle.Bold),
                ForeColor = Theme.Text,
                AutoSize = true,
                MaximumSize = new Size(width - S(44), 0),
                Margin = new Padding(0, S(2), 0, 0),
            });
            layout.Controls.Add(titleRow);

            layout.Controls.Add(new Label
            {
                Text = description,
                ForeColor = Theme.Text,
                AutoSize = true,
                MaximumSize = new Size(width, 0),
                Margin = new Padding(0, 0, 0, S(16)),
            });

            if (image != null)
            {
                int imageWidth = Math.Min(width, image.Width);
                int imageHeight = (int)(image.Height * (imageWidth / (float)image.Width));
                layout.Controls.Add(new PictureBox
                {
                    Image = image,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(imageWidth, Math.Min(imageHeight, S(360))),
                    Margin = new Padding(0, 0, 0, S(16)),
                });
            }

            var okButton = new FlatButton { ButtonStyle = FlatButtonStyle.Primary, Text = okText, Anchor = AnchorStyles.Right, Margin = Padding.Empty };
            okButton.Size = okButton.GetPreferredSize(Size.Empty);
            okButton.Click += (_, _) => Close();
            layout.Controls.Add(okButton);
            AcceptButton = okButton;

            Controls.Add(layout);
            layout.PerformLayout();
            Size preferred = layout.GetPreferredSize(Size.Empty);
            layout.Width = Math.Max(preferred.Width, width);
            ClientSize = new Size(layout.Width + S(56), preferred.Height + S(48));
        }
    }
}
