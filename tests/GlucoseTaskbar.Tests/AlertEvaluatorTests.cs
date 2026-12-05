using Xunit;

namespace GlucoseTaskbar.Tests
{
    public class AlertEvaluatorTests
    {
        private const long Now = 1_800_000_000_000;
        private const long Minute = 60 * 1000;
        private const long Hour = 60 * Minute;

        private static readonly AlertConfig AllOn = new(
            true, 55, true, 70, true, 250, true, 20, true, 20, true, 20, true, 14, 24, 2, true);

        private static readonly HashSet<AlertKind> None = [];

        private static AlertSnapshot Snapshot(int? sgv = 120, bool glucoseOld = false, long? lastReading = Now,
            int phone = 80, int sensor = 80, long? sensorStart = null) =>
            new(sgv.HasValue ? new GlucoseReading(sgv.Value, lastReading ?? Now, Directions.Flat, 0) : null,
                glucoseOld, lastReading, Now - Hour, phone, false, sensor, false, sensorStart);

        private static List<AlertKind> Kinds(AlertSnapshot s, AlertConfig? c = null, IReadOnlySet<AlertKind>? active = null) =>
            AlertEvaluator.Evaluate(c ?? AllOn, s, active ?? None, Now).Select(a => a.Kind).ToList();

        [Fact]
        public void InRange_NoAlerts() => Assert.Empty(Kinds(Snapshot()));

        [Fact]
        public void DisabledByDefault_NoAlerts()
        {
            var off = AllOn with
            {
                UrgentLowEnabled = false, LowEnabled = false, HighEnabled = false, NoDataEnabled = false,
                PhoneBatteryEnabled = false, SensorBatteryEnabled = false, SensorReminderEnabled = false,
            };
            Assert.Empty(Kinds(Snapshot(sgv: 40, lastReading: Now - 5 * Hour, phone: 1, sensor: 1, sensorStart: Now - 20 * 24 * Hour), off));
        }

        [Fact]
        public void UrgentLow_ReplacesLow() => Assert.Equal([AlertKind.UrgentLow], Kinds(Snapshot(sgv: 50)));

        [Fact]
        public void Low_And_High()
        {
            Assert.Equal([AlertKind.Low], Kinds(Snapshot(sgv: 65)));
            Assert.Equal([AlertKind.High], Kinds(Snapshot(sgv: 260)));
        }

        [Fact]
        public void OldGlucose_DoesNotRaiseGlucoseAlerts() => Assert.Empty(Kinds(Snapshot(sgv: 40, glucoseOld: true)));

        [Fact]
        public void ActiveAlert_UsesHysteresis()
        {
            Assert.Empty(Kinds(Snapshot(sgv: 72)));
            Assert.Equal([AlertKind.Low], Kinds(Snapshot(sgv: 72), active: new HashSet<AlertKind> { AlertKind.Low }));
            Assert.Empty(Kinds(Snapshot(sgv: 75), active: new HashSet<AlertKind> { AlertKind.Low }));
        }

        [Fact]
        public void NoData_AfterThreshold()
        {
            Assert.Empty(Kinds(Snapshot(lastReading: Now - 19 * Minute)));
            var alert = AlertEvaluator.Evaluate(AllOn, Snapshot(sgv: null, lastReading: Now - 25 * Minute), None, Now).Single();
            Assert.Equal(AlertKind.NoData, alert.Kind);
            Assert.Equal(25, alert.Value);
        }

        [Fact]
        public void NoData_WithoutAnyReading_CountsFromStart()
        {
            var alert = AlertEvaluator.Evaluate(AllOn, Snapshot(sgv: null, lastReading: null), None, Now).Single();
            Assert.Equal(AlertKind.NoData, alert.Kind);
            Assert.Equal(-1, alert.Value);
        }

        [Fact]
        public void Battery_IgnoresMissingOrOld()
        {
            Assert.Equal([AlertKind.PhoneBattery], Kinds(Snapshot(phone: 15)));
            Assert.Equal([AlertKind.SensorBattery], Kinds(Snapshot(sensor: 10)));
            Assert.Empty(Kinds(Snapshot(phone: -1, sensor: -1)));
            var old = new AlertSnapshot(null, false, Now, Now, 5, true, 5, true, null);
            Assert.Empty(Kinds(old, AllOn with { NoDataEnabled = false }));
        }

        [Theory]
        [InlineData(14 * 24 - 30, null)]
        [InlineData(14 * 24 - 23, "24h")]
        [InlineData(14 * 24 - 1, "2h")]
        [InlineData(14 * 24 + 5, "expired")]
        public void SensorReminder_Stages(long hoursSinceStart, string? stage)
        {
            long start = Now - hoursSinceStart * Hour;
            var alert = AlertEvaluator.Evaluate(AllOn, Snapshot(sensorStart: start), None, Now).SingleOrDefault();
            if (stage == null)
            {
                Assert.Null(alert);
                return;
            }
            Assert.NotNull(alert);
            Assert.Equal($"SensorChange:{start}:{stage}", alert.EpisodeKey);
            Assert.Equal(start + 14 * 24 * Hour, alert.Value);
        }

        [Fact]
        public void SensorReminder_DisabledLeadIsSkipped()
        {
            long start = Now - (14 * 24 - 10) * Hour;
            Assert.Empty(Kinds(Snapshot(sensorStart: start), AllOn with { FirstReminderHours = 0 }));
        }

        [Fact]
        public void ManualSensorStart_WinsUntilNightscoutReportsAnotherEvent()
        {
            var detected = new SensorAge("Sensor Start", 1000);
            Assert.Equal(1000, SensorStart.Effective(detected, null, null));
            Assert.Equal(500, SensorStart.Effective(detected, 500, 1000));
            Assert.Equal(2000, SensorStart.Effective(new SensorAge("Sensor Start", 2000), 500, 1000));
            Assert.Equal(500, SensorStart.Effective(null, 500, null));
            Assert.Equal(2000, SensorStart.Effective(new SensorAge("Sensor Change", 2000), 500, null));
        }
    }
}
