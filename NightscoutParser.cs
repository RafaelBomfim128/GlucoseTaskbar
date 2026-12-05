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

using System.Globalization;
using Newtonsoft.Json.Linq;

namespace GlucoseTaskbar
{
    public enum Directions
    {
        DoubleUp,
        SingleUp,
        FortyFiveUp,
        Flat,
        FortyFiveDown,
        SingleDown,
        DoubleDown,
        NOT_COMPUTABLE,
        OUT_OF_RANGE,
        NONE,
    }

    internal sealed record GlucoseReading(int Sgv, long Date, Directions Direction, double? Delta);

    internal sealed record BatteryDevice(string Uri, string Name, bool IsBridge, int Battery, long Mills, IReadOnlyList<long> StatusMills);

    internal sealed record TreatmentValue(decimal Value, long? Mills, string? Source);

    internal sealed record SensorAge(string EventType, long StartMills);

    internal sealed class NightscoutProperties
    {
        public List<BatteryDevice> Devices { get; } = [];
        public TreatmentValue? Iob { get; set; }
        public TreatmentValue? Cob { get; set; }
        public SensorAge? Sensor { get; set; }
    }

    internal static class NightscoutParser
    {
        public const long StaleMs = 15 * 60 * 1000;
        private const long FiveMinutesMs = 5 * 60 * 1000;
        private const long MaxUploadLagMs = 60 * 1000;

        private static readonly Dictionary<string, Directions> DirectionNames = new(StringComparer.OrdinalIgnoreCase)
        {
            { "DoubleUp", Directions.DoubleUp },
            { "SingleUp", Directions.SingleUp },
            { "FortyFiveUp", Directions.FortyFiveUp },
            { "Flat", Directions.Flat },
            { "FortyFiveDown", Directions.FortyFiveDown },
            { "SingleDown", Directions.SingleDown },
            { "DoubleDown", Directions.DoubleDown },
            { "NOT COMPUTABLE", Directions.NOT_COMPUTABLE },
            { "OUT OF RANGE", Directions.OUT_OF_RANGE },
            { "NONE", Directions.NONE },
        };

        private static readonly Dictionary<Directions, string> Symbols = new()
        {
            { Directions.DoubleUp, "⇈" },
            { Directions.SingleUp, "↑" },
            { Directions.FortyFiveUp, "↗" },
            { Directions.Flat, "→" },
            { Directions.FortyFiveDown, "↘" },
            { Directions.SingleDown, "↓" },
            { Directions.DoubleDown, "⇊" },
            { Directions.NOT_COMPUTABLE, "?" },
            { Directions.OUT_OF_RANGE, "?" },
            { Directions.NONE, "?" },
        };

        public static string GetSymbol(Directions direction) => Symbols[direction];

        public static Directions ParseDirection(string? name) =>
            name != null && DirectionNames.TryGetValue(name.Trim(), out Directions direction) ? direction : Directions.NONE;

        public static bool IsComputable(Directions direction) =>
            direction is not (Directions.NOT_COMPUTABLE or Directions.OUT_OF_RANGE or Directions.NONE);

        public static bool IsChangingQuickly(Directions direction) =>
            direction is Directions.DoubleUp or Directions.SingleUp or Directions.SingleDown or Directions.DoubleDown;

        // Same per-minute thresholds used by Nightscout/xDrip
        public static Directions DirectionFromDelta(double deltaPerFiveMinutes)
        {
            double perMinute = deltaPerFiveMinutes / 5;
            return perMinute switch
            {
                <= -3.5 => Directions.DoubleDown,
                <= -2 => Directions.SingleDown,
                <= -1 => Directions.FortyFiveDown,
                <= 1 => Directions.Flat,
                <= 2 => Directions.FortyFiveUp,
                <= 3.5 => Directions.SingleUp,
                _ => Directions.DoubleUp,
            };
        }

        public static string FormatDelta(double? delta)
        {
            if (!delta.HasValue)
                return "N/A";
            int rounded = (int)Math.Round(delta.Value, MidpointRounding.AwayFromZero);
            return rounded >= 0 ? $"+{rounded}" : rounded.ToString(CultureInfo.InvariantCulture);
        }

        public static List<GlucoseReading> ParseEntries(string json)
        {
            var raw = new List<(int Sgv, long Date, string? Direction, double? Delta)>();
            foreach (JObject entry in JArray.Parse(json).OfType<JObject>())
            {
                int sgv = ReadInt(entry["sgv"]) ?? 0;
                long date = ReadLong(entry["date"]) ?? ReadLong(entry["mills"]) ?? 0;
                if (sgv <= 0 || date <= 0)
                    continue;
                raw.Add((sgv, date, entry["direction"]?.Type == JTokenType.String ? (string?)entry["direction"] : null, ReadDouble(entry["delta"])));
            }

            raw.Sort((a, b) => b.Date.CompareTo(a.Date));

            var readings = new List<GlucoseReading>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                double? delta = raw[i].Delta ?? ComputeDelta(raw, i);
                Directions direction = ParseDirection(raw[i].Direction);
                if (!IsComputable(direction) && delta.HasValue)
                    direction = DirectionFromDelta(delta.Value);
                readings.Add(new GlucoseReading(raw[i].Sgv, raw[i].Date, direction, delta));
            }
            return readings;
        }

        // Normalizes to a 5-minute delta so 1-minute CGMs are comparable to 5-minute ones
        private static double? ComputeDelta(List<(int Sgv, long Date, string? Direction, double? Delta)> raw, int index)
        {
            long target = raw[index].Date - FiveMinutesMs;
            int best = -1;
            long bestDistance = long.MaxValue;

            for (int j = index + 1; j < raw.Count; j++)
            {
                long elapsed = raw[index].Date - raw[j].Date;
                if (elapsed < FiveMinutesMs / 2)
                    continue;
                if (elapsed > FiveMinutesMs * 3 / 2)
                    break;
                long distance = Math.Abs(raw[j].Date - target);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = j;
                }
            }

            if (best < 0)
                return null;

            double minutes = (raw[index].Date - raw[best].Date) / 60000.0;
            return (raw[index].Sgv - raw[best].Sgv) * 5 / minutes;
        }

        public static NightscoutProperties ParseProperties(string json)
        {
            var result = new NightscoutProperties();
            JObject root = JObject.Parse(json);

            if (root["upbat"]?["devices"] is JObject devices)
            {
                foreach (JProperty property in devices.Properties())
                {
                    if (property.Value is not JObject device)
                        continue;

                    string uri = (string?)device["uri"] ?? property.Name;
                    string name = (string?)device["name"] ?? uri;
                    var statuses = (device["statuses"] as JArray)?.OfType<JObject>()
                        .Select(s => (Uploader: s["uploader"] as JObject, Mills: ReadLong(s["mills"])))
                        .Where(s => s.Uploader != null && s.Mills.HasValue)
                        .ToList() ?? [];

                    // Statuses without "type" (e.g. AndroidAPS) are phone batteries
                    foreach (var group in statuses.GroupBy(s => string.Equals((string?)s.Uploader!["type"], "BRIDGE", StringComparison.OrdinalIgnoreCase)))
                    {
                        var ordered = group.OrderByDescending(s => s.Mills).ToList();
                        JObject uploader = ordered[0].Uploader!;
                        int? battery = ReadInt(uploader["value"]) ?? ReadInt(uploader["battery"]);
                        if (battery == null)
                            continue;
                        result.Devices.Add(new BatteryDevice(uri, name, group.Key, battery.Value, ordered[0].Mills!.Value,
                            ordered.Select(s => s.Mills!.Value).ToList()));
                    }
                }
            }

            result.Iob = ReadTreatment(root["iob"], "iob");
            result.Cob = ReadTreatment(root["cob"], "cob");
            result.Sensor = ReadSensor(root["sage"]);
            return result;
        }

        public static BatteryDevice? SelectPhone(IEnumerable<BatteryDevice> devices, IReadOnlyList<GlucoseReading> readings,
            string? preferredUri, string? stickyUri, long nowMs)
        {
            var phones = devices.Where(d => !d.IsBridge).ToList();
            if (phones.Count == 0)
                return null;

            if (!string.IsNullOrEmpty(preferredUri))
            {
                BatteryDevice? preferred = phones.FirstOrDefault(d => d.Uri == preferredUri);
                if (preferred != null)
                    return preferred;
            }

            var fresh = phones.Where(d => nowMs - d.Mills < StaleMs).ToList();
            if (fresh.Count == 0)
                return phones.MaxBy(d => d.Mills);

            BatteryDevice? sticky = fresh.FirstOrDefault(d => d.Uri == stickyUri);
            if (sticky != null)
                return sticky;

            if (fresh.Count == 1)
                return fresh[0];

            // The main uploader posts its status right after receiving the reading; followers lag behind
            return fresh.OrderBy(d => MedianUploadLag(d, readings)).ThenByDescending(d => d.Mills).First();
        }

        public static BatteryDevice? SelectBridge(IEnumerable<BatteryDevice> devices) =>
            devices.Where(d => d.IsBridge).MaxBy(d => d.Mills);

        private static double MedianUploadLag(BatteryDevice device, IReadOnlyList<GlucoseReading> readings)
        {
            var lags = new List<long>();
            foreach (long statusMills in device.StatusMills)
            {
                GlucoseReading? reading = readings.Where(r => r.Date <= statusMills).MaxBy(r => r.Date);
                if (reading == null)
                    continue;
                long lag = statusMills - reading.Date;
                if (lag <= MaxUploadLagMs)
                    lags.Add(lag);
            }

            if (lags.Count == 0)
                return double.MaxValue;

            lags.Sort();
            int middle = lags.Count / 2;
            return lags.Count % 2 == 1 ? lags[middle] : (lags[middle - 1] + lags[middle]) / 2.0;
        }

        private static TreatmentValue? ReadTreatment(JToken? token, string valueField)
        {
            if (token is not JObject obj)
                return null;
            decimal? value = ReadDecimal(obj[valueField]) ?? ReadDecimal(obj["display"]);
            if (value == null)
                return null;
            return new TreatmentValue(value.Value, ReadLong(obj["mills"]), (string?)obj["source"]);
        }

        private static SensorAge? ReadSensor(JToken? token)
        {
            if (token is not JObject sage)
                return null;

            string? eventType = sage["min"]?.Type == JTokenType.String ? (string?)sage["min"] : null;
            if (eventType == null)
            {
                eventType = new[] { "Sensor Change", "Sensor Start" }
                    .Where(e => ReadLong(sage[e]?["treatmentDate"]) > 0)
                    .OrderByDescending(e => ReadLong(sage[e]?["treatmentDate"]))
                    .FirstOrDefault();
                if (eventType == null)
                    return null;
            }

            long? start = ReadLong(sage[eventType]?["treatmentDate"]);
            return start > 0 ? new SensorAge(eventType, start.Value) : null;
        }

        private static decimal? ReadDecimal(JToken? token) => token?.Type switch
        {
            JTokenType.Integer or JTokenType.Float => token.Value<decimal>(),
            JTokenType.String => decimal.TryParse((string?)token, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal d) ? d : null,
            _ => null,
        };

        private static double? ReadDouble(JToken? token) => (double?)ReadDecimal(token);

        private static long? ReadLong(JToken? token) => ReadDecimal(token) is decimal d ? (long)d : null;

        private static int? ReadInt(JToken? token) => ReadDecimal(token) is decimal d ? (int)Math.Round(d) : null;
    }
}
