// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Globalization;
using System.Media;
using System.Resources;
using GlucoseTaskbar.UI;

namespace GlucoseTaskbar
{
    // Turns alert conditions into episodes: each one alerts once, comes back after a snooze and ends when the condition clears
    internal sealed class AlertManager
    {
        private const long UrgentSoundRepeatMs = 10 * 1000;

        private sealed class AlertState(string key)
        {
            public string Key { get; } = key;
            public bool Dismissed { get; set; }
            public long SnoozedUntil { get; set; }
            public AlertForm? Form { get; set; }
            public long LastSoundMs { get; set; }
        }

        private static readonly Dictionary<string, SoundPlayer> Players = [];

        private readonly Form anchor;
        private readonly NightscoutData nsData;
        private readonly ResourceManager resourceManager = new("GlucoseTaskbar.Resources", typeof(Program).Assembly);
        private readonly Dictionary<AlertKind, AlertState> states = [];
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 10 * 1000 };
        private readonly long startedAtMs = Now();
        private long? lastReadingMs;
        private AlertForm? testForm;

        public AlertManager(Form anchor, NightscoutData nsData)
        {
            this.anchor = anchor;
            this.nsData = nsData;
            nsData.DataRefreshed += (_, _) => Evaluate();
            timer.Tick += (_, _) => Evaluate();
            timer.Start();
        }

        private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private string T(string key) => resourceManager.GetString(key) ?? key;

        private int S(int value) => Theme.Scale(anchor, value);

        public void Evaluate()
        {
            long now = Now();
            if (nsData.Readings.Count > 0)
                lastReadingMs = Math.Max(lastReadingMs ?? 0, nsData.Readings[0].Date);

            var settings = Properties.Settings.Default;
            AlertConfig config = AlertConfig.Load(settings);
            var snapshot = new AlertSnapshot(
                nsData.Readings.Count > 0 ? nsData.Readings[0] : null, nsData.OldDataGlucose, lastReadingMs, startedAtMs,
                nsData.CellPhoneBattery, nsData.OldDataBatteryCellPhone, nsData.SensorBattery, nsData.OldDataBatterySensor,
                SensorStart.Effective(nsData.Sensor, settings));

            List<AlertCondition> conditions = AlertEvaluator.Evaluate(config, snapshot, states.Keys.ToHashSet(), now);

            foreach (AlertKind kind in states.Keys.ToList())
            {
                if (!conditions.Any(c => c.Kind == kind && c.EpisodeKey == states[kind].Key))
                {
                    states[kind].Form?.Close();
                    states.Remove(kind);
                }
            }

            foreach (AlertCondition condition in conditions)
            {
                if (!states.TryGetValue(condition.Kind, out AlertState? state))
                {
                    state = new AlertState(condition.EpisodeKey)
                    {
                        Dismissed = condition.Kind == AlertKind.SensorChange && settings.SensorReminderDismissedKey == condition.EpisodeKey,
                    };
                    states[condition.Kind] = state;
                }
                if (state.Dismissed || state.SnoozedUntil > now)
                    continue;

                (string title, string message) = Texts(condition, snapshot.Latest, now);
                bool isNew = state.Form == null;
                if (isNew)
                    state.Form = CreateForm(condition.Kind, title, message);
                else
                    state.Form!.UpdateText(title, message);

                bool repeat = condition.Kind == AlertKind.UrgentLow && now - state.LastSoundMs >= UrgentSoundRepeatMs - 500;
                if (config.Sound && (isNew || repeat))
                {
                    PlaySound(condition.Kind == AlertKind.UrgentLow);
                    state.LastSoundMs = now;
                }
            }

            LayoutForms();
        }

        public void ShowTest(bool sound)
        {
            testForm?.Close();
            testForm = new AlertForm(Theme.Accent, "\uE946", T("AlertTestTitle"), T("AlertTestMessage"), [], T("AlertSnoozeLabel"), T("AlertDismiss"));
            testForm.DismissRequested += (_, _) => testForm?.Close();
            testForm.FormClosed += (_, _) => { testForm = null; LayoutForms(); };
            testForm.Show();
            LayoutForms();
            if (sound)
                PlaySound(false);
        }

        private AlertForm CreateForm(AlertKind kind, string title, string message)
        {
            (int, string)[] snooze = kind switch
            {
                AlertKind.UrgentLow => [(15, "15 min")],
                AlertKind.SensorChange => [(60, "1 h"), (240, "4 h")],
                _ => [(15, "15 min"), (30, "30 min"), (60, "1 h")],
            };
            // Urgent low can only be snoozed, never dismissed for the whole episode
            string? dismiss = kind == AlertKind.UrgentLow ? null : T("AlertDismiss");

            var form = new AlertForm(ColorFor(kind), GlyphFor(kind), title, message, snooze, T("AlertSnoozeLabel"), dismiss);
            form.SnoozeRequested += minutes => Snooze(kind, minutes);
            form.DismissRequested += (_, _) => Dismiss(kind);
            form.FormClosed += (_, _) =>
            {
                if (states.TryGetValue(kind, out AlertState? state) && state.Form == form)
                    state.Form = null;
                LayoutForms();
            };
            form.Show();
            return form;
        }

        private void Snooze(AlertKind kind, int minutes)
        {
            if (!states.TryGetValue(kind, out AlertState? state))
                return;
            state.SnoozedUntil = Now() + minutes * 60 * 1000L;
            state.Form?.Close();
        }

        private void Dismiss(AlertKind kind)
        {
            if (!states.TryGetValue(kind, out AlertState? state))
                return;
            state.Dismissed = true;
            state.Form?.Close();

            if (kind != AlertKind.SensorChange)
                return;
            // Survives restarts, so the same sensor stage isn't announced again
            try
            {
                MutexManager.Acquire();
                Properties.Settings.Default.SensorReminderDismissedKey = state.Key;
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error: {ex.GetType()}: {ex.Message}");
            }
            finally
            {
                MutexManager.Release();
            }
        }

        private (string Title, string Message) Texts(AlertCondition condition, GlucoseReading? latest, long now)
        {
            string Glucose() => latest == null ? string.Empty
                : $"{latest.Sgv} mg/dL   {NightscoutParser.GetSymbol(latest.Direction)}   {NightscoutParser.FormatDelta(latest.Delta)}";

            switch (condition.Kind)
            {
                case AlertKind.UrgentLow:
                    return (T("AlertUrgentLowTitle"), Glucose());
                case AlertKind.Low:
                    return (T("AlertLowTitle"), Glucose());
                case AlertKind.High:
                    return (T("AlertHighTitle"), Glucose());
                case AlertKind.NoData:
                    return (T("AlertNoDataTitle"), condition.Value < 0
                        ? T("AlertNoDataNeverMessage")
                        : string.Format(CultureInfo.CurrentCulture, T("AlertNoDataMessage"), condition.Value));
                case AlertKind.PhoneBattery:
                    return (T("AlertPhoneBatteryTitle"), string.Format(CultureInfo.CurrentCulture, T("AlertBatteryMessage"), condition.Value));
                case AlertKind.SensorBattery:
                    return (T("AlertSensorBatteryTitle"), string.Format(CultureInfo.CurrentCulture, T("AlertBatteryMessage"), condition.Value));
                default:
                    string end = FormatDate(condition.Value);
                    if (condition.EpisodeKey.EndsWith(":expired", StringComparison.Ordinal))
                        return (T("AlertSensorExpiredTitle"), string.Format(CultureInfo.CurrentCulture, T("AlertSensorExpiredMessage"), end));
                    return (T("AlertSensorSoonTitle"),
                        string.Format(CultureInfo.CurrentCulture, T("AlertSensorSoonMessage"), FormatRemaining(condition.Value - now), end));
            }
        }

        public static string FormatDate(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime.ToString("g", CultureInfo.CurrentCulture);

        public static string FormatRemaining(long ms)
        {
            var span = TimeSpan.FromMilliseconds(Math.Max(0, ms));
            if (span.TotalDays >= 1)
                return span.Hours > 0 ? $"{(int)span.TotalDays} d {span.Hours} h" : $"{(int)span.TotalDays} d";
            if (span.TotalHours >= 1)
                return span.Minutes > 0 ? $"{(int)span.TotalHours} h {span.Minutes} min" : $"{(int)span.TotalHours} h";
            return $"{Math.Max(1, span.Minutes)} min";
        }

        private static Color ColorFor(AlertKind kind) => kind switch
        {
            AlertKind.UrgentLow or AlertKind.Low => Theme.Danger,
            AlertKind.SensorChange => Theme.Accent,
            _ => Theme.Warning,
        };

        private static string GlyphFor(AlertKind kind) => kind switch
        {
            AlertKind.UrgentLow or AlertKind.Low or AlertKind.High => "\uE7BA",
            AlertKind.NoData => "\uE823",
            AlertKind.PhoneBattery or AlertKind.SensorBattery => "\uE850",
            _ => "\uE787",
        };

        // Stacks the cards next to the widget, on the side with more room
        private void LayoutForms()
        {
            var forms = states.OrderBy(s => s.Key).Select(s => s.Value.Form).OfType<AlertForm>().ToList();
            if (testForm != null)
                forms.Add(testForm);
            if (forms.Count == 0)
                return;

            Rectangle area = Screen.FromControl(anchor).WorkingArea;
            Rectangle widget = anchor.Bounds;
            int gap = S(8);
            bool above = widget.Top - area.Top > area.Bottom - widget.Bottom;
            int y = above ? Math.Min(widget.Top, area.Bottom) - gap : Math.Max(widget.Bottom, area.Top) + gap;
            foreach (AlertForm form in forms)
            {
                int x = Math.Clamp(widget.Left, area.Left + gap, Math.Max(area.Left + gap, area.Right - form.Width - gap));
                if (above)
                {
                    y -= form.Height;
                    form.Location = new Point(x, y);
                    y -= gap;
                }
                else
                {
                    form.Location = new Point(x, y);
                    y += form.Height + gap;
                }
            }
        }

        private static void PlaySound(bool urgent)
        {
            string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media",
                urgent ? "Alarm01.wav" : "Windows Notify System Generic.wav");
            try
            {
                if (File.Exists(file))
                {
                    if (!Players.TryGetValue(file, out SoundPlayer? player))
                        Players[file] = player = new SoundPlayer(file);
                    player.Play();
                    return;
                }
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error playing alert sound: {ex.Message}");
            }
            (urgent ? SystemSounds.Hand : SystemSounds.Exclamation).Play();
        }
    }
}
