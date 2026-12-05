// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis

// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.

// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See the GNU General Public License for more details.

// You should have received a copy of the GNU General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Resources;
using GlucoseTaskbar.UI;
using Microsoft.Win32;

namespace GlucoseTaskbar
{
    public partial class SettingsForm : Form
    {
        private const string DocumentationUrl = "https://github.com/RafaelBomfim128/GlucoseTaskbar";
        private static readonly string[] Languages = ["English (US)", "Português (Brasil)"];

        private sealed record ComboItem(string Key, string Text)
        {
            public override string ToString() => Text;
        }

        private sealed record SettingsSnapshot(string Language, string Url, string Token, decimal MinTarget, decimal MaxTarget,
            bool ShowIobCob, string? Battery, string BatteryDeviceUri, decimal RefreshInterval, decimal Opacity,
            decimal ProgramSize, bool ForceAlwaysInFront, bool SpeedUpDataFetching, bool Startup, AlertConfig Alerts, string ManualSensorStart);

        private static readonly (decimal Days, string Name)[] SensorPresets =
        [
            (14m, "Libre 2 / Libre 3"),
            (15m, "Libre 2 Plus / Libre 3 Plus"),
            (10m, "Dexcom G6"),
            (10.5m, "Dexcom G7"),
        ];

        readonly GlucoseTaskbar glucoseTaskbar;
        readonly NightscoutData nightscoutData;
        readonly CultureManager cultureManager;
        readonly ResourceManager resourceManager;
        readonly ToolTip toolTip = Theme.CreateToolTip();
        readonly List<(Action<string> Apply, string Key)> texts = [];
        readonly List<(Control Control, string HelpKey)> infoTips = [];
        readonly List<(SidebarButton Button, Panel Page)> navigation = [];

        Panel contentHost = null!;
        Panel sidebar = null!;
        ThemedComboBox languageComboBox = null!;
        ThemedTextBox urlTextBox = null!;
        ThemedTextBox tokenTextBox = null!;
        NumberBox minTargetBox = null!;
        NumberBox maxTargetBox = null!;
        ToggleSwitch showIobCobToggle = null!;
        SegmentedControl batterySegmented = null!;
        ThemedComboBox phoneDeviceComboBox = null!;
        Control phoneDeviceRow = null!;
        CardPanel extrasCard = null!;
        NumberBox opacityBox = null!;
        NumberBox programSizeBox = null!;
        NumberBox refreshIntervalBox = null!;
        ToggleSwitch accelerateToggle = null!;
        ToggleSwitch forceOnTopToggle = null!;
        ToggleSwitch startupToggle = null!;
        RichTextBox logsRichTextBox = null!;
        ToggleSwitch urgentLowToggle = null!, lowToggle = null!, highToggle = null!, noDataToggle = null!;
        ToggleSwitch phoneBatteryToggle = null!, sensorBatteryToggle = null!, soundToggle = null!, sensorReminderToggle = null!;
        NumberBox urgentLowBox = null!, lowBox = null!, highBox = null!, noDataBox = null!;
        NumberBox phoneBatteryBox = null!, sensorBatteryBox = null!, sensorDaysBox = null!, firstLeadBox = null!, secondLeadBox = null!;
        ThemedComboBox sensorPresetComboBox = null!;
        ThemedTextBox sensorStartTextBox = null!;
        Label sensorStatusLabel = null!;
        long? sensorStartTextMs;
        bool syncingSensorPreset;
        Panel notificationsPage = null!;
        Label versionLabel = null!;
        bool loadingValues;

        public SettingsForm(GlucoseTaskbar glucoseTaskbar, NightscoutData nightscoutData)
        {
            this.glucoseTaskbar = glucoseTaskbar;
            this.nightscoutData = nightscoutData;
            this.cultureManager = new CultureManager(glucoseTaskbar, nightscoutData);
            resourceManager = new("GlucoseTaskbar.Resources", typeof(Program).Assembly);
            InitializeComponent();
            BuildLayout();
            Theme.ApplyWindowChrome(this);
            LogManager.LogEvent += LogMessage;
            Disposed += (_, _) => LogManager.LogEvent -= LogMessage;
        }

        private int S(int value) => Theme.Scale(this, value);

        private string T(string key) => resourceManager.GetString(key) ?? key;

        private void Localize(string key, Action<string> apply)
        {
            texts.Add((apply, key));
            apply(T(key));
        }

        private void ApplyTexts()
        {
            foreach (var (apply, key) in texts)
                apply(T(key));
            foreach (var (control, helpKey) in infoTips)
                toolTip.SetToolTip(control, T($"{helpKey}InfoShort"));
            versionLabel.Text = string.Format(T("AboutVersion"), GetVersion());
            batterySegmented.SetItems(BatteryItems());
            RefreshPhoneDevices();
            long? manualStart = sensorStartTextMs;
            RefreshSensorPresets();
            if (manualStart.HasValue)
                sensorStartTextBox.Text = AlertManager.FormatDate(manualStart.Value);
            UpdateSensorStatus();
        }

        #region Layout

        private void BuildLayout()
        {
            SuspendLayout();
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            ClientSize = new Size(S(920), S(640));

            contentHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
            Controls.Add(contentHost);
            Controls.Add(BuildFooter());
            Controls.Add(BuildSidebar());

            AddPage("NavConnection", "\uE774", "PageConnectionSubtitle", BuildConnectionPage);
            AddPage("NavDisplay", "\uE7F4", "PageDisplaySubtitle", BuildDisplayPage);
            AddPage("NavNotifications", "\uEA8F", "PageNotificationsSubtitle", BuildNotificationsPage);
            AddPage("NavAdvanced", "\uE713", "PageAdvancedSubtitle", BuildAdvancedPage);
            AddPage("NavLogs", "\uE9D9", "PageLogsSubtitle", BuildLogsPage, scrollable: false);
            AddPage("NavAbout", "\uE946", "PageAboutSubtitle", BuildAboutPage);

            Localize("SettingsForm", t => Text = t);
            ShowPage(navigation[0].Page);
            ResumeLayout(true);
        }

        private Panel BuildSidebar()
        {
            sidebar = new Panel { Dock = DockStyle.Left, Width = S(220), BackColor = Theme.Sidebar, Padding = new Padding(0, S(20), 0, S(20)) };

            var header = new Panel { Dock = DockStyle.Top, Height = S(56), BackColor = Theme.Sidebar };
            var logo = new PictureBox
            {
                Image = Icon?.ToBitmap(),
                SizeMode = PictureBoxSizeMode.Zoom,
                Bounds = new Rectangle(S(22), S(4), S(28), S(28)),
            };
            var title = new Label
            {
                Text = "Glucose Taskbar",
                Font = Theme.AppTitle,
                ForeColor = Theme.Text,
                AutoSize = true,
                Location = new Point(S(58), S(6)),
            };
            header.Controls.AddRange([logo, title]);
            sidebar.Controls.Add(header);

            var languagePanel = new Panel { Dock = DockStyle.Bottom, Height = S(70), BackColor = Theme.Sidebar, Padding = new Padding(S(22), 0, S(22), 0) };
            var languageLabel = new Label { Dock = DockStyle.Top, Height = S(26), ForeColor = Theme.TextMuted, Font = Theme.BodySmall, TextAlign = ContentAlignment.BottomLeft };
            Localize("SettingLanguage", t => languageLabel.Text = t);
            languageComboBox = new ThemedComboBox { Dock = DockStyle.Top };
            languageComboBox.Items.AddRange(Languages);
            languageComboBox.SelectedIndexChanged += LanguageComboBox_SelectedIndexChanged;
            languagePanel.Controls.Add(languageComboBox);
            languagePanel.Controls.Add(languageLabel);
            sidebar.Controls.Add(languagePanel);
            return sidebar;
        }

        private Panel BuildFooter()
        {
            var footer = new Panel { Dock = DockStyle.Bottom, Height = S(68), BackColor = Theme.Background, Padding = new Padding(S(32), S(16), S(24), S(16)) };
            footer.Paint += (_, e) =>
            {
                using var pen = new Pen(Theme.Border);
                e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                AutoSize = true,
                BackColor = Theme.Background,
            };
            var saveButton = new FlatButton { ButtonStyle = FlatButtonStyle.Primary, Margin = new Padding(S(8), 0, 0, 0) };
            var cancelButton = new FlatButton { ButtonStyle = FlatButtonStyle.Secondary, Margin = Padding.Empty };
            Localize("SaveButton", t => { saveButton.Text = t; saveButton.Size = saveButton.GetPreferredSize(Size.Empty); });
            Localize("CancelButton", t => { cancelButton.Text = t; cancelButton.Size = cancelButton.GetPreferredSize(Size.Empty); });
            saveButton.Click += SaveButton_Click;
            cancelButton.Click += (_, _) => Close();
            buttons.Controls.AddRange([saveButton, cancelButton]);

            var hint = new Label { Dock = DockStyle.Fill, ForeColor = Theme.TextMuted, Font = Theme.BodySmall, TextAlign = ContentAlignment.MiddleLeft };
            Localize("ViewSettingsScreenLabel", t => hint.Text = t);

            footer.Controls.Add(hint);
            footer.Controls.Add(buttons);
            return footer;
        }

        private void AddPage(string titleKey, string glyph, string subtitleKey, Action<Panel> build, bool scrollable = true)
        {
            var page = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = scrollable,
                BackColor = Theme.Background,
                Padding = new Padding(S(32), S(24), S(32), S(24)),
                Visible = false,
            };
            Theme.UseDarkScrollbars(page);

            var title = new Label { Dock = DockStyle.Top, Height = S(42), Font = Theme.PageTitle, ForeColor = Theme.Text };
            var subtitle = new Label { Dock = DockStyle.Top, Height = S(30), ForeColor = Theme.TextMuted, TextAlign = ContentAlignment.TopLeft };
            Localize(titleKey, t => title.Text = t);
            Localize(subtitleKey, t => subtitle.Text = t);
            Stack(page, title);
            Stack(page, subtitle);
            Stack(page, Spacer(8));
            build(page);
            contentHost.Controls.Add(page);

            var button = new SidebarButton { Glyph = glyph, Height = S(40) };
            Localize(titleKey, t => button.Text = t);
            button.Click += (_, _) => ShowPage(page);
            // Buttons go between the header (top) and the language panel (bottom)
            sidebar.Controls.Add(button);
            sidebar.Controls.SetChildIndex(button, 0);
            navigation.Add((button, page));
        }

        private void ShowPage(Panel page)
        {
            foreach (var (button, p) in navigation)
            {
                button.Selected = p == page;
                p.Visible = p == page;
            }
        }

        private static void Stack(Control parent, Control child)
        {
            parent.Controls.Add(child);
            child.BringToFront();
        }

        private Panel Spacer(int height) => new() { Dock = DockStyle.Top, Height = S(height), BackColor = Theme.Background };

        private CardPanel NewCard(Panel page, string titleKey)
        {
            var card = new CardPanel { Padding = new Padding(S(20), S(10), S(20), S(10)) };
            var title = new Label { Dock = DockStyle.Top, Height = S(38), Font = Theme.CardTitle, ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft };
            Localize(titleKey, t => title.Text = t);
            Stack(card, title);
            Stack(page, card);
            Stack(page, Spacer(16));
            return card;
        }

        private TableLayoutPanel AddRow(CardPanel card, string labelKey, Control input, string? helpKey, Image? helpImage = null)
        {
            if (card.Controls.Count > 1)
                Stack(card, new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border });

            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = S(58),
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Theme.Surface,
                Margin = Padding.Empty,
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var label = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(S(input is ToggleSwitch ? 500 : 280), 0),
                Anchor = AnchorStyles.Left,
                ForeColor = Theme.Text,
                Margin = Padding.Empty,
            };
            Localize(labelKey, t => label.Text = t);
            row.Controls.Add(label, 0, 0);

            if (helpKey != null)
            {
                var info = new InfoIcon { HelpKey = helpKey, HelpImage = helpImage, Anchor = AnchorStyles.Left, Margin = new Padding(S(8), 0, 0, 0) };
                info.Click += (_, _) => ShowHelp(info.HelpKey, info.HelpImage);
                infoTips.Add((info, helpKey));
                toolTip.SetToolTip(info, T($"{helpKey}InfoShort"));
                row.Controls.Add(info, 1, 0);
            }

            input.Anchor = AnchorStyles.Right;
            input.Margin = new Padding(S(16), 0, 0, 0);
            row.Controls.Add(input, 3, 0);
            Stack(card, row);
            card.FitHeight();
            return row;
        }

        private FlowLayoutPanel Inline(params Control[] controls)
        {
            var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Theme.Surface, Margin = Padding.Empty };
            foreach (Control control in controls)
            {
                control.Margin = new Padding(S(6), 0, 0, 0);
                panel.Controls.Add(control);
            }
            controls[0].Margin = Padding.Empty;
            return panel;
        }

        private Label InlineLabel(string? key = null, string? text = null)
        {
            var label = new Label
            {
                AutoSize = false,
                Height = S(34),
                ForeColor = Theme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft,
            };
            void SetText(string t)
            {
                label.Text = t;
                label.Width = Math.Max(TextRenderer.MeasureText(t, Theme.Body).Width + S(4), S(24));
            }
            if (key != null)
                Localize(key, SetText);
            else
                SetText(text ?? string.Empty);
            return label;
        }

        private NumberBox NewNumberBox(decimal min, decimal max, decimal increment, int decimals = 0) => new()
        {
            Minimum = min,
            Maximum = max,
            Increment = increment,
            DecimalPlaces = decimals,
            Size = new Size(S(116), S(34)),
        };

        private void BuildConnectionPage(Panel page)
        {
            CardPanel card = NewCard(page, "CardNightscout");
            urlTextBox = new ThemedTextBox { Size = new Size(S(340), S(34)) };
            urlTextBox.Inner.PlaceholderText = "https://...";
            AddRow(card, "SettingUrl", urlTextBox, "Url", Properties.Resources.information_nightscout_url);

            tokenTextBox = new ThemedTextBox { Size = new Size(S(340), S(34)) };
            tokenTextBox.Inner.UseSystemPasswordChar = true;
            tokenTextBox.Inner.Enter += (_, _) => tokenTextBox.Inner.UseSystemPasswordChar = false;
            tokenTextBox.Inner.Leave += (_, _) => tokenTextBox.Inner.UseSystemPasswordChar = true;
            AddRow(card, "SettingToken", tokenTextBox, "Token");
        }

        private void BuildDisplayPage(Panel page)
        {
            CardPanel glucoseCard = NewCard(page, "CardGlucose");
            minTargetBox = NewNumberBox(60, 120, 1);
            maxTargetBox = NewNumberBox(121, 250, 1);
            AddRow(glucoseCard, "SettingTarget", Inline(minTargetBox, InlineLabel("SettingTargetTo"), maxTargetBox, InlineLabel(text: "mg/dL")), "Target");

            extrasCard = NewCard(page, "CardWidgetExtras");
            showIobCobToggle = new ToggleSwitch();
            AddRow(extrasCard, "SettingShowIobCob", showIobCobToggle, "IobCob");

            batterySegmented = new SegmentedControl();
            batterySegmented.SetItems(BatteryItems());
            batterySegmented.SelectedKeyChanged += (_, _) => UpdatePhoneDeviceVisibility();
            AddRow(extrasCard, "SettingBattery", batterySegmented, "Battery");

            phoneDeviceComboBox = new ThemedComboBox { Width = S(260) };
            phoneDeviceRow = AddRow(extrasCard, "SettingPhoneDevice", phoneDeviceComboBox, "PhoneDevice");

            CardPanel appearanceCard = NewCard(page, "CardAppearance");
            opacityBox = NewNumberBox(20, 100, 5);
            AddRow(appearanceCard, "SettingOpacity", Inline(opacityBox, InlineLabel(text: "%")), "Opacity");
            programSizeBox = NewNumberBox(0.7m, 5, 0.1m, 1);
            AddRow(appearanceCard, "SettingProgramSize", Inline(programSizeBox, InlineLabel(text: "x")), "ProgramSize");
        }

        private void BuildNotificationsPage(Panel page)
        {
            notificationsPage = page;
            CardPanel glucoseCard = NewCard(page, "CardGlucoseAlerts");
            (urgentLowToggle, urgentLowBox) = AddAlertRow(glucoseCard, "AlertUrgentLow", 40, 70, 1, "mg/dL");
            (lowToggle, lowBox) = AddAlertRow(glucoseCard, "AlertLow", 55, 120, 1, "mg/dL");
            (highToggle, highBox) = AddAlertRow(glucoseCard, "AlertHigh", 120, 400, 5, "mg/dL");

            CardPanel deviceCard = NewCard(page, "CardDeviceAlerts");
            (noDataToggle, noDataBox) = AddAlertRow(deviceCard, "AlertNoData", 10, 120, 5, "min");
            (phoneBatteryToggle, phoneBatteryBox) = AddAlertRow(deviceCard, "AlertPhoneBattery", 5, 50, 5, "%");
            (sensorBatteryToggle, sensorBatteryBox) = AddAlertRow(deviceCard, "AlertSensorBattery", 5, 50, 5, "%");

            CardPanel sensorCard = NewCard(page, "CardSensorChange");
            sensorReminderToggle = new ToggleSwitch();
            AddRow(sensorCard, "SettingSensorReminder", sensorReminderToggle, "SensorReminder");

            sensorPresetComboBox = new ThemedComboBox { Width = S(250) };
            sensorPresetComboBox.SelectedIndexChanged += (_, _) =>
            {
                if (syncingSensorPreset || sensorPresetComboBox.SelectedItem is not ComboItem { Key.Length: > 0 } item)
                    return;
                sensorDaysBox.Value = decimal.Parse(item.Key, CultureInfo.InvariantCulture);
            };
            sensorDaysBox = NewNumberBox(1, 30, 0.5m, 1);
            sensorDaysBox.ValueChanged += (_, _) => { SyncSensorPreset(); UpdateSensorStatus(); };
            AddRow(sensorCard, "SettingSensorDuration", Inline(sensorPresetComboBox, sensorDaysBox, InlineLabel("DaysLabel")), "SensorDuration");

            firstLeadBox = NewNumberBox(0, 72, 1);
            secondLeadBox = NewNumberBox(0, 24, 1);
            AddRow(sensorCard, "SettingSensorLead", Inline(firstLeadBox, InlineLabel("SensorLeadAnd"), secondLeadBox, InlineLabel("SensorLeadHours")), "SensorReminderLead");

            sensorStartTextBox = new ThemedTextBox { Size = new Size(S(190), S(34)) };
            Localize("SensorStartPlaceholder", t => sensorStartTextBox.Inner.PlaceholderText = t);
            sensorStartTextBox.Inner.TextChanged += (_, _) => UpdateSensorStatus();
            var nowButton = new FlatButton { ButtonStyle = FlatButtonStyle.Secondary };
            Localize("SensorStartNowButton", t => { nowButton.Text = t; nowButton.Size = new Size(TextRenderer.MeasureText(t, Theme.Body).Width + S(28), S(34)); });
            nowButton.Click += (_, _) => sensorStartTextBox.Text = AlertManager.FormatDate(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            AddRow(sensorCard, "SettingSensorStart", Inline(sensorStartTextBox, nowButton), "SensorStart");

            sensorStatusLabel = new Label { Dock = DockStyle.Top, Height = S(66), ForeColor = Theme.TextMuted, Font = Theme.BodySmall, Padding = new Padding(0, S(2), 0, S(8)) };
            Stack(sensorCard, sensorStatusLabel);
            sensorCard.FitHeight();

            CardPanel optionsCard = NewCard(page, "CardAlertOptions");
            soundToggle = new ToggleSwitch();
            AddRow(optionsCard, "SettingAlertSound", soundToggle, "AlertSound");
            var testButton = new FlatButton { ButtonStyle = FlatButtonStyle.Secondary };
            Localize("AlertTestButton", t => { testButton.Text = t; testButton.Size = testButton.GetPreferredSize(Size.Empty); });
            testButton.Click += (_, _) => glucoseTaskbar.Alerts.ShowTest(soundToggle.Checked);
            AddRow(optionsCard, "SettingAlertTest", testButton, null);
        }

        private (ToggleSwitch, NumberBox) AddAlertRow(CardPanel card, string key, decimal min, decimal max, decimal increment, string unit)
        {
            var toggle = new ToggleSwitch();
            NumberBox box = NewNumberBox(min, max, increment);
            Label unitLabel = InlineLabel(text: unit);
            // Same width for every unit, so the boxes line up across rows
            unitLabel.Width = Math.Max(unitLabel.Width, TextRenderer.MeasureText("mg/dL", Theme.Body).Width + S(4));
            FlowLayoutPanel input = Inline(box, unitLabel, toggle);
            toggle.Margin = new Padding(S(16), (box.Height - toggle.Height) / 2, 0, 0);
            AddRow(card, $"Setting{key}", input, key);
            return (toggle, box);
        }

        private void SyncSensorPreset()
        {
            syncingSensorPreset = true;
            string key = SensorPresets.Any(p => p.Days == sensorDaysBox.Value) ? sensorDaysBox.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
            sensorPresetComboBox.SelectedItem = sensorPresetComboBox.Items.Cast<ComboItem>().FirstOrDefault(i => i.Key == key);
            syncingSensorPreset = false;
        }

        private void RefreshSensorPresets()
        {
            syncingSensorPreset = true;
            sensorPresetComboBox.Items.Clear();
            foreach (var (days, name) in SensorPresets)
                sensorPresetComboBox.Items.Add(new ComboItem(days.ToString(CultureInfo.InvariantCulture),
                    $"{name} ({string.Format(CultureInfo.CurrentCulture, T("SensorPresetDays"), days)})"));
            sensorPresetComboBox.Items.Add(new ComboItem(string.Empty, T("SensorPresetCustom")));
            syncingSensorPreset = false;
            SyncSensorPreset();
        }

        private static bool TryParseLocalDate(string text, out long ms)
        {
            ms = 0;
            if (!DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces, out DateTime date))
                return false;
            ms = new DateTimeOffset(date).ToUnixTimeMilliseconds();
            return true;
        }

        private void UpdateSensorStatus()
        {
            string text = sensorStartTextBox.Text.Trim();
            bool invalid = text.Length > 0 && !TryParseLocalDate(text, out _);
            sensorStartTextMs = text.Length > 0 && TryParseLocalDate(text, out long parsed) ? parsed : null;

            var lines = new List<string>();
            SensorAge? detected = nightscoutData.Sensor;
            lines.Add(detected == null
                ? T("SensorStatusNotFound")
                : string.Format(CultureInfo.CurrentCulture, T("SensorStatusDetected"), AlertManager.FormatDate(detected.StartMills), detected.EventType));

            long? start = sensorStartTextMs ?? detected?.StartMills;
            if (invalid)
                lines.Add(string.Format(CultureInfo.CurrentCulture, T("SensorStatusInvalid"), AlertManager.FormatDate(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())));
            else if (sensorStartTextMs.HasValue)
                lines.Add(string.Format(CultureInfo.CurrentCulture, T("SensorStatusManual"), AlertManager.FormatDate(sensorStartTextMs.Value)));

            if (start.HasValue && !invalid)
            {
                long end = start.Value + (long)(sensorDaysBox.Value * 24 * 3600 * 1000);
                long remaining = end - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                lines.Add(remaining > 0
                    ? string.Format(CultureInfo.CurrentCulture, T("SensorStatusEnd"), AlertManager.FormatDate(end), AlertManager.FormatRemaining(remaining))
                    : string.Format(CultureInfo.CurrentCulture, T("SensorStatusEnded"), AlertManager.FormatDate(end)));
            }
            else if (!start.HasValue)
                lines.Add(T("SensorStatusNoStart"));

            sensorStatusLabel.ForeColor = invalid ? Theme.Danger : Theme.TextMuted;
            sensorStatusLabel.Text = string.Join(Environment.NewLine, lines);
        }

        private AlertConfig AlertConfigFromForm() => new(
            urgentLowToggle.Checked, (int)urgentLowBox.Value,
            lowToggle.Checked, (int)lowBox.Value,
            highToggle.Checked, (int)highBox.Value,
            noDataToggle.Checked, (int)noDataBox.Value,
            phoneBatteryToggle.Checked, (int)phoneBatteryBox.Value,
            sensorBatteryToggle.Checked, (int)sensorBatteryBox.Value,
            sensorReminderToggle.Checked, sensorDaysBox.Value, (int)firstLeadBox.Value, (int)secondLeadBox.Value,
            soundToggle.Checked);

        private void LoadAlertValues(AlertConfig c)
        {
            (urgentLowToggle.Checked, urgentLowBox.Value) = (c.UrgentLowEnabled, c.UrgentLow);
            (lowToggle.Checked, lowBox.Value) = (c.LowEnabled, c.Low);
            (highToggle.Checked, highBox.Value) = (c.HighEnabled, c.High);
            (noDataToggle.Checked, noDataBox.Value) = (c.NoDataEnabled, c.NoDataMinutes);
            (phoneBatteryToggle.Checked, phoneBatteryBox.Value) = (c.PhoneBatteryEnabled, c.PhoneBattery);
            (sensorBatteryToggle.Checked, sensorBatteryBox.Value) = (c.SensorBatteryEnabled, c.SensorBattery);
            sensorReminderToggle.Checked = c.SensorReminderEnabled;
            sensorDaysBox.Value = c.SensorDurationDays;
            firstLeadBox.Value = c.FirstReminderHours;
            secondLeadBox.Value = c.SecondReminderHours;
            soundToggle.Checked = c.Sound;
            sensorStartTextBox.Text = ManualSensorStartText();
            UpdateSensorStatus();
        }

        private string ManualSensorStartText()
        {
            long? manual = SensorStart.ManualIfActive(nightscoutData.Sensor, Properties.Settings.Default);
            return manual.HasValue ? AlertManager.FormatDate(manual.Value) : string.Empty;
        }

        private void BuildAdvancedPage(Panel page)
        {
            CardPanel fetchCard = NewCard(page, "CardDataFetch");
            refreshIntervalBox = NewNumberBox(10, 60, 5);
            AddRow(fetchCard, "SettingRefreshInterval", Inline(refreshIntervalBox, InlineLabel("SecondsLabel")), "RefreshInterval");
            accelerateToggle = new ToggleSwitch();
            AddRow(fetchCard, "SettingAccelerate", accelerateToggle, "Accelerate");

            CardPanel behaviorCard = NewCard(page, "CardBehavior");
            forceOnTopToggle = new ToggleSwitch();
            AddRow(behaviorCard, "SettingForceOnTop", forceOnTopToggle, "ForceOnTop");
            startupToggle = new ToggleSwitch();
            AddRow(behaviorCard, "SettingStartup", startupToggle, "Startup");
        }

        private void BuildLogsPage(Panel page)
        {
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = S(52), FlowDirection = FlowDirection.RightToLeft, BackColor = Theme.Background, Padding = new Padding(0, S(12), 0, 0) };
            var clearButton = new FlatButton { ButtonStyle = FlatButtonStyle.Secondary, Margin = new Padding(S(8), 0, 0, 0) };
            var saveButton = new FlatButton { ButtonStyle = FlatButtonStyle.Secondary, Margin = Padding.Empty };
            Localize("ClearLogsButton", t => { clearButton.Text = t; clearButton.Size = clearButton.GetPreferredSize(Size.Empty); });
            Localize("SaveLogsButton", t => { saveButton.Text = t; saveButton.Size = saveButton.GetPreferredSize(Size.Empty); });
            clearButton.Click += ClearLogsButton_Click;
            saveButton.Click += SaveLogsButton_Click;
            buttons.Controls.AddRange([clearButton, saveButton]);

            var frame = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(S(12)) };
            logsRichTextBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                Font = new Font("Consolas", 9.5f),
                ReadOnly = true,
            };
            Theme.UseDarkScrollbars(logsRichTextBox);
            frame.Controls.Add(logsRichTextBox);

            page.Controls.Add(frame);
            page.Controls.Add(buttons);
            frame.BringToFront();
        }

        private void BuildAboutPage(Panel page)
        {
            CardPanel card = NewCard(page, "CardAbout");
            versionLabel = new Label { Dock = DockStyle.Top, Height = S(28), ForeColor = Theme.TextMuted, TextAlign = ContentAlignment.MiddleLeft };
            var description = new Label { Dock = DockStyle.Top, Height = S(30), ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft };
            var license = new Label { Dock = DockStyle.Top, Height = S(30), ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft };
            var link = new LinkLabel
            {
                Dock = DockStyle.Top,
                Height = S(34),
                TextAlign = ContentAlignment.MiddleLeft,
                LinkColor = Theme.Accent,
                ActiveLinkColor = Theme.AccentHover,
                VisitedLinkColor = Theme.Accent,
                LinkBehavior = LinkBehavior.HoverUnderline,
            };
            var copyright = new Label { Dock = DockStyle.Top, Height = S(28), ForeColor = Theme.TextMuted, Font = Theme.BodySmall, TextAlign = ContentAlignment.MiddleLeft, Text = "Copyright (C) 2026 Rafael Assis" };
            Localize("AboutDescription", t => description.Text = t);
            Localize("AboutLicense", t => license.Text = t);
            Localize("AboutDocumentation", t => link.Text = t);
            link.LinkClicked += DocLinkLabel_LinkClicked;
            foreach (Control control in new Control[] { versionLabel, description, license, link, copyright })
                Stack(card, control);
            card.FitHeight();
        }

        #endregion

        private IEnumerable<(string Key, string Text)> BatteryItems() =>
        [
            (BatteryDisplay.CellPhone, T("CellPhoneRadioButton")),
            (BatteryDisplay.Sensor, T("SensorRadioButton")),
            (BatteryDisplay.Both, T("BothRadioButton")),
            (BatteryDisplay.None, T("NoneRadioButton")),
        ];

        private void UpdatePhoneDeviceVisibility()
        {
            bool visible = batterySegmented.SelectedKey is BatteryDisplay.CellPhone or BatteryDisplay.Both;
            if (extrasCard.IsCollapsed(phoneDeviceRow) != visible)
                return;

            // The separator docked right above the row follows its visibility
            int index = extrasCard.Controls.GetChildIndex(phoneDeviceRow);
            if (index + 1 < extrasCard.Controls.Count && extrasCard.Controls[index + 1] is Panel { Height: 1 } separator)
                extrasCard.SetCollapsed(separator, !visible);
            extrasCard.SetCollapsed(phoneDeviceRow, !visible);
        }

        private void RefreshPhoneDevices()
        {
            string selected = (phoneDeviceComboBox.SelectedItem as ComboItem)?.Key ?? Properties.Settings.Default.BatteryDeviceUri ?? string.Empty;
            var items = new List<ComboItem> { new(string.Empty, T("PhoneDeviceAutomatic")) };
            items.AddRange(nightscoutData.PhoneDevices.Select(d => new ComboItem(d.Uri, d.Name)));
            if (selected.Length > 0 && items.All(i => i.Key != selected))
                items.Add(new ComboItem(selected, selected));

            phoneDeviceComboBox.Items.Clear();
            phoneDeviceComboBox.Items.AddRange([.. items]);
            phoneDeviceComboBox.SelectedItem = items.First(i => i.Key == selected);
        }

        private void ShowHelp(string helpKey, Image? image)
        {
            using var form = new InformationForm(T($"{helpKey}InfoTitle"), T($"{helpKey}InfoText"), image);
            form.ShowDialog(this);
        }

        private static string GetVersion()
        {
            Version? version = Assembly.GetExecutingAssembly().GetName().Version;
            return version == null ? "?" : $"{version.Major}.{version.Minor}.{version.Build}";
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible)
                LoadValues();
        }

        private void LoadValues()
        {
            loadingValues = true;
            var settings = Properties.Settings.Default;
            languageComboBox.SelectedItem = Languages.Contains(settings.Language) ? settings.Language : Languages[1];
            phoneDeviceComboBox.SelectedItem = null;
            ApplyTexts();
            urlTextBox.Text = settings.Url;
            tokenTextBox.Text = settings.Token;
            minTargetBox.Value = settings.MinTarget;
            maxTargetBox.Value = settings.MaxTarget;
            showIobCobToggle.Checked = settings.ShowIobCob;
            batterySegmented.SelectedKey = string.IsNullOrEmpty(settings.ShowBattery) ? BatteryDisplay.CellPhone : settings.ShowBattery;
            UpdatePhoneDeviceVisibility();
            refreshIntervalBox.Value = settings.DataRefreshInterval;
            opacityBox.Value = settings.Opacity;
            programSizeBox.Value = settings.ProgramSize;
            forceOnTopToggle.Checked = settings.ForceAlwaysInFront;
            accelerateToggle.Checked = settings.SpeedUpDataFetching;
            startupToggle.Checked = IsInStartup();
            LoadAlertValues(AlertConfig.Load(settings));
            if (string.IsNullOrWhiteSpace(settings.Url))
                ShowPage(navigation[0].Page);
            loadingValues = false;
        }

        private SettingsSnapshot SnapshotFromSettings()
        {
            var s = Properties.Settings.Default;
            return new(s.Language, s.Url, s.Token, s.MinTarget, s.MaxTarget, s.ShowIobCob, s.ShowBattery, s.BatteryDeviceUri ?? string.Empty,
                s.DataRefreshInterval, s.Opacity, s.ProgramSize, s.ForceAlwaysInFront, s.SpeedUpDataFetching, IsInStartup(),
                AlertConfig.Load(s), ManualSensorStartText());
        }

        private SettingsSnapshot SnapshotFromForm() =>
            new(languageComboBox.Text, urlTextBox.Text.Trim(), tokenTextBox.Text.Trim(), minTargetBox.Value, maxTargetBox.Value, showIobCobToggle.Checked,
                batterySegmented.SelectedKey, (phoneDeviceComboBox.SelectedItem as ComboItem)?.Key ?? string.Empty,
                refreshIntervalBox.Value, opacityBox.Value, programSizeBox.Value, forceOnTopToggle.Checked, accelerateToggle.Checked, startupToggle.Checked,
                AlertConfigFromForm(), sensorStartTextBox.Text.Trim());

        public void LogMessage(string message)
        {
            if (logsRichTextBox.Text.Length != 0) logsRichTextBox.AppendText("\n\n");
            logsRichTextBox.AppendText(message);
            logsRichTextBox.ScrollToCaret();
        }

        private async void SaveButton_Click(object? sender, EventArgs e)
        {
            SettingsSnapshot values = SnapshotFromForm();
            var settings = Properties.Settings.Default;
            long manualStart = 0;
            if (values.ManualSensorStart.Length > 0 && !TryParseLocalDate(values.ManualSensorStart, out manualStart))
            {
                ShowPage(notificationsPage);
                MessageBox.Show(string.Format(CultureInfo.CurrentCulture, T("SensorStartInvalidMessage"), AlertManager.FormatDate(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())),
                    T("MessageBoxTitleWarning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                sensorStartTextBox.Inner.Focus();
                return;
            }
            this.Enabled = false;

            // Only touch the override when the text changed, so its reference to the Nightscout event is kept
            if (values.ManualSensorStart != ManualSensorStartText())
            {
                bool hasManual = values.ManualSensorStart.Length > 0;
                settings.SensorManualStartMills = hasManual ? SensorStart.FormatMills(manualStart) : string.Empty;
                settings.SensorManualBaseMills = hasManual ? SensorStart.FormatMills(nightscoutData.Sensor?.StartMills) : string.Empty;
            }
            values.Alerts.Save(settings);

            settings.Language = values.Language;
            settings.Url = values.Url;
            settings.Token = values.Token;
            settings.MinTarget = values.MinTarget;
            settings.MaxTarget = values.MaxTarget;
            settings.ShowIobCob = values.ShowIobCob;
            settings.ShowBattery = values.Battery;
            settings.BatteryDeviceUri = values.BatteryDeviceUri;
            settings.DataRefreshInterval = values.RefreshInterval;
            settings.Opacity = values.Opacity;
            settings.ProgramSize = values.ProgramSize;
            settings.ForceAlwaysInFront = values.ForceAlwaysInFront;
            settings.SpeedUpDataFetching = values.SpeedUpDataFetching;

            try
            {
                MutexManager.Acquire();
                settings.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{T("MessageBoxSaveSettingsErrorMessage")}: {ex.Message}", T("MessageBoxTitleError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogManager.Log($"Error: {ex.GetType()}: {ex.Message}");
            }
            finally
            {
                MutexManager.Release();
            }

            AddToStartup(values.Startup);

            glucoseTaskbar.SetOpacity();
            glucoseTaskbar.SetProgramSize();
            glucoseTaskbar.FixPosition();
            glucoseTaskbar.SetForceAlwaysInFrontTimer();

            if (await glucoseTaskbar.RefreshGlucoseData(true))
                this.Close();

            this.Enabled = true;
        }

        private void LanguageComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (loadingValues)
                return;
            cultureManager.UpdateCulture(languageComboBox.Text);
            SuspendLayout();
            ApplyTexts();
            ResumeLayout(true);
        }

        private void SettingsForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            cultureManager.UpdateCulture(Properties.Settings.Default.Language); //Returning the culture to the value saved in the config (adjusts the culture if the new one is not saved)
        }

        private void SettingsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (SnapshotFromForm() != SnapshotFromSettings())
            {
                DialogResult result = MessageBox.Show(T("MessageBoxDiscardMessage"), T("MessageBoxTitleWarning"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.No)
                    e.Cancel = true;
            }
        }

        private void SaveLogsButton_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog saveFileDialog = new();
            saveFileDialog.FileName = $"log_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            saveFileDialog.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
                File.WriteAllText(saveFileDialog.FileName, logsRichTextBox.Text);
        }

        private void ClearLogsButton_Click(object? sender, EventArgs e)
        {
            logsRichTextBox.Clear();
        }

        public static void AddToStartup(bool enable)
        {
            string appName = "Glucose Taskbar";
            string value = $"\"{Application.ExecutablePath}\"";

            using RegistryKey? rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
            if (rk == null)
                return;
            if (enable)
                rk.SetValue(appName, value);
            else
                rk.DeleteValue(appName, false);
        }

        public static bool IsInStartup()
        {
            using RegistryKey? rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", false);
            return rk?.GetValue("Glucose Taskbar") is string registryValue
                && registryValue.Equals($"\"{Application.ExecutablePath}\"", StringComparison.OrdinalIgnoreCase);
        }

        private void DocLinkLabel_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(DocumentationUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{T("OpenLinkDocError")}: {ex.Message}", T("MessageBoxTitleError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogManager.Log($"Error: {ex.GetType()}: {ex.Message}");
            }
        }
    }
}
