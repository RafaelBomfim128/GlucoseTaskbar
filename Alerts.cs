// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Globalization;

namespace GlucoseTaskbar
{
    // Ordered by severity: the first ones are shown on top
    internal enum AlertKind
    {
        UrgentLow,
        Low,
        High,
        NoData,
        SensorBattery,
        PhoneBattery,
        SensorChange,
    }

    internal sealed record AlertConfig(
        bool UrgentLowEnabled, int UrgentLow,
        bool LowEnabled, int Low,
        bool HighEnabled, int High,
        bool NoDataEnabled, int NoDataMinutes,
        bool PhoneBatteryEnabled, int PhoneBattery,
        bool SensorBatteryEnabled, int SensorBattery,
        bool SensorReminderEnabled, decimal SensorDurationDays, int FirstReminderHours, int SecondReminderHours,
        bool Sound)
    {
        public static AlertConfig Load(Properties.Settings s) => new(
            s.AlertUrgentLowEnabled, s.AlertUrgentLowValue,
            s.AlertLowEnabled, s.AlertLowValue,
            s.AlertHighEnabled, s.AlertHighValue,
            s.AlertNoDataEnabled, s.AlertNoDataMinutes,
            s.AlertPhoneBatteryEnabled, s.AlertPhoneBatteryValue,
            s.AlertSensorBatteryEnabled, s.AlertSensorBatteryValue,
            s.SensorReminderEnabled, s.SensorDurationDays, s.SensorReminderFirstHours, s.SensorReminderSecondHours,
            s.AlertSound);

        public void Save(Properties.Settings s)
        {
            s.AlertUrgentLowEnabled = UrgentLowEnabled;
            s.AlertUrgentLowValue = UrgentLow;
            s.AlertLowEnabled = LowEnabled;
            s.AlertLowValue = Low;
            s.AlertHighEnabled = HighEnabled;
            s.AlertHighValue = High;
            s.AlertNoDataEnabled = NoDataEnabled;
            s.AlertNoDataMinutes = NoDataMinutes;
            s.AlertPhoneBatteryEnabled = PhoneBatteryEnabled;
            s.AlertPhoneBatteryValue = PhoneBattery;
            s.AlertSensorBatteryEnabled = SensorBatteryEnabled;
            s.AlertSensorBatteryValue = SensorBattery;
            s.SensorReminderEnabled = SensorReminderEnabled;
            s.SensorDurationDays = SensorDurationDays;
            s.SensorReminderFirstHours = FirstReminderHours;
            s.SensorReminderSecondHours = SecondReminderHours;
            s.AlertSound = Sound;
        }
    }

    internal sealed record AlertSnapshot(
        GlucoseReading? Latest, bool GlucoseOld, long? LastReadingMs, long StartedAtMs,
        int PhoneBattery, bool PhoneOld, int SensorBattery, bool SensorOld,
        long? SensorStartMs);

    // Value: glucose, battery %, minutes without data or the sensor end time (ms), depending on the kind
    internal sealed record AlertCondition(AlertKind Kind, string EpisodeKey, long Value);

    internal static class AlertEvaluator
    {
        // An active alert only ends after the value moves this far back, so it doesn't flap around the threshold
        public const int Hysteresis = 5;
        private const long MinuteMs = 60 * 1000;
        private const long HourMs = 60 * MinuteMs;

        public static List<AlertCondition> Evaluate(AlertConfig c, AlertSnapshot s, IReadOnlySet<AlertKind> active, long nowMs)
        {
            var result = new List<AlertCondition>();
            int Margin(AlertKind kind) => active.Contains(kind) ? Hysteresis : 0;

            if (s.Latest != null && !s.GlucoseOld)
            {
                int sgv = s.Latest.Sgv;
                bool urgent = c.UrgentLowEnabled && sgv < c.UrgentLow + Margin(AlertKind.UrgentLow);
                if (urgent)
                    result.Add(new(AlertKind.UrgentLow, nameof(AlertKind.UrgentLow), sgv));
                else if (c.LowEnabled && sgv < c.Low + Margin(AlertKind.Low))
                    result.Add(new(AlertKind.Low, nameof(AlertKind.Low), sgv));
                if (c.HighEnabled && sgv > c.High - Margin(AlertKind.High))
                    result.Add(new(AlertKind.High, nameof(AlertKind.High), sgv));
            }

            if (c.NoDataEnabled)
            {
                long since = s.LastReadingMs ?? s.StartedAtMs;
                long minutes = (nowMs - since) / MinuteMs;
                if (minutes >= c.NoDataMinutes)
                    result.Add(new(AlertKind.NoData, nameof(AlertKind.NoData), s.LastReadingMs.HasValue ? minutes : -1));
            }

            if (c.PhoneBatteryEnabled && s.PhoneBattery >= 0 && !s.PhoneOld && s.PhoneBattery < c.PhoneBattery + Margin(AlertKind.PhoneBattery))
                result.Add(new(AlertKind.PhoneBattery, nameof(AlertKind.PhoneBattery), s.PhoneBattery));

            if (c.SensorBatteryEnabled && s.SensorBattery >= 0 && !s.SensorOld && s.SensorBattery < c.SensorBattery + Margin(AlertKind.SensorBattery))
                result.Add(new(AlertKind.SensorBattery, nameof(AlertKind.SensorBattery), s.SensorBattery));

            if (c.SensorReminderEnabled && s.SensorStartMs.HasValue && c.SensorDurationDays > 0)
            {
                long end = s.SensorStartMs.Value + (long)(c.SensorDurationDays * 24 * HourMs);
                string? stage = null;
                if (nowMs >= end)
                    stage = "expired";
                else
                {
                    int[] reached = new[] { c.FirstReminderHours, c.SecondReminderHours }
                        .Where(h => h > 0 && nowMs >= end - h * HourMs).ToArray();
                    if (reached.Length > 0)
                        stage = $"{reached.Min()}h";
                }
                // The key includes the sensor start, so a new sensor starts new reminders
                if (stage != null)
                    result.Add(new(AlertKind.SensorChange, $"{nameof(AlertKind.SensorChange)}:{s.SensorStartMs.Value}:{stage}", end));
            }

            return result;
        }
    }

    // Nightscout may report a misleading sensor start (e.g. xDrip backdates a restarted sensor by 24 h),
    // so a manual start wins until Nightscout reports a different sensor event than the one seen when it was set
    internal static class SensorStart
    {
        public static long? Effective(SensorAge? detected, long? manualStart, long? manualBase)
        {
            if (manualStart.HasValue && detected?.StartMills == manualBase)
                return manualStart;
            return detected?.StartMills;
        }

        public static long? ManualIfActive(SensorAge? detected, long? manualStart, long? manualBase) =>
            manualStart.HasValue && detected?.StartMills == manualBase ? manualStart : null;

        public static long? ParseMills(string? value) =>
            long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long result) ? result : null;

        public static string FormatMills(long? value) =>
            value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

        public static long? Effective(SensorAge? detected, Properties.Settings s) =>
            Effective(detected, ParseMills(s.SensorManualStartMills), ParseMills(s.SensorManualBaseMills));

        public static long? ManualIfActive(SensorAge? detected, Properties.Settings s) =>
            ManualIfActive(detected, ParseMills(s.SensorManualStartMills), ParseMills(s.SensorManualBaseMills));
    }
}
