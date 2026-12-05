using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GlucoseTaskbar
{
    public partial class InformationForm : Form
    {
        private Panel? cardPanel;
        private TableLayoutPanel? cardLayout;
        private Label? titleLabel;
        private Label? subtitleLabel;
        private PictureBox titleEmojiPictureBox;
        private Label? descriptionLabel;
        private PictureBox? infoPictureBox;

        private const int OuterPadding = 30;
        private const int CardPadding = 16;
        private const int Spacing = 10;
        private const int MaxFormWidthLimit = 900;

        public InformationForm(string title, string description, Image? image = null, string? subtitle = null)
        {
            InitializeComponent();
            InitializeDynamicLayout();

            int screenWidth = SystemInformation.WorkingArea.Width;
            int maxContentWidth = Math.Min(MaxFormWidthLimit, (int)(screenWidth * 0.7));

            AddTitleRow(title, maxContentWidth);
            if (!string.IsNullOrWhiteSpace(subtitle))
                AddSubtitle(subtitle!, maxContentWidth);

            AddDescription(description, maxContentWidth);

            if (image != null)
                AddImage(image, maxContentWidth);

            // Ajusta tamanho e centraliza após layout final
            this.Shown += (s, e) =>
            {
                AdjustSizeAndCenter();
            };
        }

        private void InformationForm_Load(object sender, EventArgs e)
        {
            //ControlPropertiesManager.AdjustWidthFormSize(this);
        }

        private void InitializeDynamicLayout()
        {
            // Painel que será o "card" (branco) centralizado
            cardPanel = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(CardPadding),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            // Layout interno do card: 1 coluna, várias linhas
            cardLayout = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 0,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill
            };

            cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cardPanel.Controls.Add(cardLayout);

            // Adiciona o card ao Form; iremos centralizar depois
            this.Controls.Add(cardPanel);

            // Margem entre card e bordas do form
            cardPanel.Location = new Point(OuterPadding, OuterPadding);
        }

        private void AddTitleRow(string title, int maxWidth)
        {
            // Container (duas colunas): título e emoji
            var titleRow = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
            };
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            titleLabel = new Label
            {
                Text = title,
                Font = new Font(this.Font.FontFamily, 16f, FontStyle.Bold),
                AutoSize = true,
                MaximumSize = new Size(maxWidth, 0),
                ForeColor = Color.FromArgb(20, 30, 48), // título escuro
                TextAlign = ContentAlignment.MiddleLeft,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, Spacing, 0)
            };

            titleEmojiPictureBox = new PictureBox
            {
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(40, 40),
                Dock = DockStyle.Right,
                Margin = new Padding(0)
            };

            // Se tiver recurso de emoji, atribua; senão, pode deixar vazio
            try
            {
                // Substitua pelo seu recurso, se existir
                titleEmojiPictureBox.Image = Properties.Resources.thinking_face;
            }
            catch
            {
                // ignore se não existir
                titleEmojiPictureBox.Image = null;
            }

            titleRow.Controls.Add(titleLabel, 0, 0);
            titleRow.Controls.Add(titleEmojiPictureBox, 1, 0);

            cardLayout?.Controls.Add(titleRow);
        }

        private void AddSubtitle(string subtitle, int maxWidth)
        {
            subtitleLabel = new Label
            {
                Text = subtitle,
                Font = new Font(this.Font.FontFamily, 9f, FontStyle.Regular),
                AutoSize = true,
                MaximumSize = new Size(maxWidth, 0),
                ForeColor = Color.FromArgb(90, 90, 90), // cinza escuro
                Dock = DockStyle.Top,
                Margin = new Padding(0, 6, 0, Spacing)
            };

            cardLayout?.Controls.Add(subtitleLabel);
        }

        private void AddDescription(string description, int maxWidth)
        {
            descriptionLabel = new Label
            {
                Text = description,
                Font = new Font(this.Font.FontFamily, 10f, FontStyle.Regular),
                AutoSize = true,
                MaximumSize = new Size(maxWidth, 0),
                ForeColor = Color.FromArgb(68, 68, 68), // #444
                TextAlign = ContentAlignment.TopLeft,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, Spacing)
            };

            cardLayout?.Controls.Add(descriptionLabel);
        }

        private void AddImage(Image image, int maxWidth)
        {
            infoPictureBox = new PictureBox
            {
                Image = image,
                SizeMode = PictureBoxSizeMode.Zoom,
                MaximumSize = new Size(maxWidth, 800),
                Size = new Size(Math.Min(maxWidth, image.Width), Math.Min(400, image.Height)),
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, Spacing)
            };

            cardLayout?.Controls.Add(infoPictureBox);
        }

        private void AdjustSizeAndCenter()
        {
            if (cardPanel == null) return;

            // Força layout para obter medidas finais (DPI, fontes, etc.)
            this.PerformLayout();
            cardPanel.PerformLayout();

            // Determina tamanho cliente desejado
            int desiredClientWidth = cardPanel.Width + (OuterPadding * 2);
            int desiredClientHeight = cardPanel.Height + (OuterPadding * 2);

            // LIMITES razoáveis
            int screenW = SystemInformation.WorkingArea.Width;
            int screenH = SystemInformation.WorkingArea.Height;
            desiredClientWidth = Math.Min(desiredClientWidth, screenW - 40);
            desiredClientHeight = Math.Min(desiredClientHeight, screenH - 40);

            this.ClientSize = new Size(desiredClientWidth, desiredClientHeight);

            // Centraliza o card dentro do form
            cardPanel.Left = (this.ClientSize.Width - cardPanel.Width) / 2;
            cardPanel.Top = (this.ClientSize.Height - cardPanel.Height) / 2;

            // Agora centraliza o formulário na tela
            this.StartPosition = FormStartPosition.Manual;
            this.CenterToScreen();
        }
    }
}
