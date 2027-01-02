// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2027 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Globalization;
using System.Resources;
using GlucoseTaskbar.UI;

namespace GlucoseTaskbar
{
    // Non-modal window with the chart and list of the last hours of readings
    internal sealed class LatestReadsForm : Form
    {
        private static readonly int[] RangeHours = [3, 6, 12, 24];
        private const int HistoryHours = 24;
        private const long HourMs = 3600 * 1000;

        private readonly NightscoutData nsData;
        private readonly Action openSettings;
        private readonly ResourceManager resourceManager = new("GlucoseTaskbar.Resources", typeof(Program).Assembly);
        private readonly GlucoseChart chart = new() { Dock = DockStyle.Fill };
        private readonly ReadingsList list = new() { Dock = DockStyle.Fill };
        private readonly SegmentedControl rangeControl = new();
        private readonly FlatButton refreshButton = new() { ButtonStyle = FlatButtonStyle.Secondary };
        private readonly FlatButton settingsButton = new() { ButtonStyle = FlatButtonStyle.Secondary };
        private readonly Label titleLabel = new();
        private readonly Panel listHeader = new();
        private readonly Label statsLabel = new();

        private List<GlucoseReading> history = [];
        private CancellationTokenSource? loadCancellation;
        private bool loading;
        private bool loadFailed;

        public LatestReadsForm(NightscoutData nsData, Action openSettings)
        {
            this.nsData = nsData;
            this.openSettings = openSettings;
            BuildLayout();

            nsData.DataRefreshed += NsData_DataRefreshed;
            Shown += async (_, _) => await LoadHistoryAsync();
            FormClosed += (_, _) =>
            {
                nsData.DataRefreshed -= NsData_DataRefreshed;
                loadCancellation?.Cancel();
            };
        }

        private string T(string key) => resourceManager.GetString(key) ?? key;

        private int S(int value) => Theme.Scale(this, value);

        private int SelectedHours => int.TryParse(rangeControl.SelectedKey, out int hours) ? hours : RangeHours[0];

        private void BuildLayout()
        {
            SuspendLayout();
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(1000), S(620));
            MinimumSize = new Size(S(800), S(460));
            KeyPreview = true;
            KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Theme.ApplyWindowChrome(this);

            var header = new Panel { Dock = DockStyle.Top, Height = S(64), Padding = new Padding(S(24), S(18), S(24), 0), BackColor = Theme.Background };
            titleLabel.Font = Theme.PageTitle;
            titleLabel.ForeColor = Theme.Text;
            titleLabel.AutoSize = true;
            titleLabel.Dock = DockStyle.Left;

            var actions = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.RightToLeft, BackColor = Theme.Background };
            settingsButton.Margin = new Padding(S(12), 0, 0, 0);
            settingsButton.Click += async (_, _) => await OpenSettingsAsync();
            refreshButton.Margin = new Padding(S(12), 0, 0, 0);
            refreshButton.Click += async (_, _) => await LoadHistoryAsync();
            rangeControl.SetItems(RangeHours.Select(h => (h.ToString(CultureInfo.InvariantCulture), $"{h} h")));
            int savedHours = Properties.Settings.Default.LatestReadsHours;
            rangeControl.SelectedKey = (RangeHours.Contains(savedHours) ? savedHours : RangeHours[0]).ToString(CultureInfo.InvariantCulture);
            rangeControl.Margin = new Padding(0, S(1), 0, 0);
            rangeControl.SelectedKeyChanged += (_, _) =>
            {
                Properties.Settings.Default.LatestReadsHours = SelectedHours;
                Properties.Settings.Default.Save();
                Render();
            };
            actions.Controls.AddRange([settingsButton, refreshButton, rangeControl]);
            header.Controls.Add(titleLabel);
            header.Controls.Add(actions);

            statsLabel.Dock = DockStyle.Top;
            statsLabel.Height = S(36);
            statsLabel.Padding = new Padding(S(24), 0, S(24), 0);
            statsLabel.ForeColor = Theme.TextMuted;
            statsLabel.TextAlign = ContentAlignment.MiddleLeft;

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(S(24), S(4), S(24), S(24)), BackColor = Theme.Background };
            var chartCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(S(10), S(14), S(14), S(8)) };
            chartCard.Controls.Add(chart);

            var listCard = new CardPanel { Dock = DockStyle.Right, Width = S(320), Padding = new Padding(S(6)) };
            listHeader.Dock = DockStyle.Top;
            listHeader.Height = S(38);
            listHeader.BackColor = Theme.Surface;
            listHeader.Paint += (_, e) => PaintListHeader(e.Graphics, listHeader);
            listCard.Controls.Add(list);
            listCard.Controls.Add(listHeader);
            list.SelectedIndexChanged += (_, _) => chart.HighlightedDate = (list.SelectedItem as GlucoseReading)?.Date;

            var gap = new Panel { Dock = DockStyle.Right, Width = S(16), BackColor = Theme.Background };
            body.Controls.Add(chartCard);
            body.Controls.Add(gap);
            body.Controls.Add(listCard);

            Controls.Add(body);
            Controls.Add(statsLabel);
            Controls.Add(header);
            ApplyTexts();
            ResumeLayout(true);
        }

        private void ApplyTexts()
        {
            Text = titleLabel.Text = T("LatestReadsTitle");
            settingsButton.Text = T("SettingsToolStripMenuItem");
            settingsButton.Size = settingsButton.GetPreferredSize(Size.Empty);
            refreshButton.Text = T("RefreshDataToolStripMenuItem");
            refreshButton.Size = refreshButton.GetPreferredSize(Size.Empty);
            listHeader.Invalidate();
        }

        // Another way to the settings for people who don't find the widget's right-click menu
        private async Task OpenSettingsAsync()
        {
            var settings = Properties.Settings.Default;
            (string url, string token) = (settings.Url, settings.Token);
            openSettings();
            if (IsDisposed)
                return;

            ApplyTexts();
            if (settings.Url != url || settings.Token != token)
            {
                // Readings from another Nightscout must not stay on the screen
                history = [];
                await LoadHistoryAsync();
            }
            else
            {
                Render();
            }
        }

        private void PaintListHeader(Graphics g, Control header)
        {
            int[] columns = list.Columns;
            string[] titles = [T("LatestReadsColumnTime"), T("LatestReadsColumnGlucose"), T("LatestReadsColumnTrend"), T("LatestReadsColumnDelta")];
            for (int i = 0; i < titles.Length; i++)
            {
                int right = i + 1 < columns.Length ? columns[i + 1] : header.Width;
                TextRenderer.DrawText(g, titles[i], Theme.BodySmall, new Rectangle(columns[i], 0, right - columns[i], header.Height), Theme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
            using var pen = new Pen(Theme.Border);
            g.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        }

        private async Task LoadHistoryAsync()
        {
            if (loading)
                return;
            if (!NightscoutClient.TryCreate(Properties.Settings.Default.Url, Properties.Settings.Default.Token, out NightscoutClient? client))
            {
                loadFailed = true;
                Render();
                return;
            }

            loading = true;
            refreshButton.Enabled = false;
            Render();
            loadCancellation = new CancellationTokenSource();
            try
            {
                long from = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - HistoryHours * HourMs;
                string json = await client!.GetEntriesSinceAsync(from, HistoryHours * 60 + 60, loadCancellation.Token);
                history = NightscoutParser.ParseEntries(json).OrderBy(r => r.Date).ToList();
                Merge(nsData.Readings);
                loadFailed = false;
            }
            catch (OperationCanceledException) when (loadCancellation.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error loading latest readings: {ex.GetType()}: {ex.Message}");
                loadFailed = true;
            }
            finally
            {
                loading = false;
            }

            if (IsDisposed)
                return;
            refreshButton.Enabled = true;
            Render();
        }

        private async void NsData_DataRefreshed(object? sender, EventArgs e)
        {
            if (IsDisposed)
                return;
            if (loadFailed && !loading)
            {
                await LoadHistoryAsync();
                return;
            }
            Merge(nsData.Readings);
            Render();
        }

        // Adds the widget's latest readings so the window stays current without downloading the whole history again
        private void Merge(IEnumerable<GlucoseReading> latest)
        {
            var byDate = history.ToDictionary(r => r.Date);
            foreach (GlucoseReading reading in latest)
            {
                if (!byDate.TryGetValue(reading.Date, out GlucoseReading? existing) || (existing.Delta == null && reading.Delta != null))
                    byDate[reading.Date] = reading;
            }
            long cutoff = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - HistoryHours * HourMs;
            history = byDate.Values.Where(r => r.Date >= cutoff).OrderBy(r => r.Date).ToList();
        }

        private void Render()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            int hours = SelectedHours;
            decimal min = Properties.Settings.Default.MinTarget;
            decimal max = Properties.Settings.Default.MaxTarget;
            List<GlucoseReading> visible = history.Where(r => r.Date >= now - hours * HourMs).ToList();

            chart.Message = loading ? T("LatestReadsLoading") : loadFailed ? T("LatestReadsError") : T("LatestReadsNoData");
            chart.SetData(history, now, hours, min, max);
            list.SetReadings(Enumerable.Reverse(visible), min, max);

            if (visible.Count == 0)
            {
                statsLabel.Text = string.Empty;
                return;
            }
            int inRange = visible.Count(r => r.Sgv >= min && r.Sgv <= max);
            int below = visible.Count(r => r.Sgv < min);
            int above = visible.Count(r => r.Sgv > max);
            statsLabel.Text = string.Format(CultureInfo.CurrentCulture, T("LatestReadsStats"),
                Percent(inRange, visible.Count), Percent(below, visible.Count), Percent(above, visible.Count),
                Math.Round(visible.Average(r => r.Sgv)), visible.Min(r => r.Sgv), visible.Max(r => r.Sgv), visible.Count);
        }

        private static int Percent(int part, int total) => (int)Math.Round(part * 100.0 / total, MidpointRounding.AwayFromZero);
    }
}
