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

using System.Net;
using System.Resources;

namespace GlucoseTaskbar
{
    public class NightscoutDataLastReads
    {
        public string Sgv { get; set; } = "N/A";
        public string Delta { get; set; } = "N/A";
        public string Direction { get; set; } = "?";
        public long Date { get; set; }
        public string TimeDiffLastUpdate { get; set; } = "N/A";
    }

    public class NightscoutData
    {
        private const string EntriesUrl = "api/v1/entries.json?find[type]=sgv&count=36";
        private const string PropertiesUrl = "api/v2/properties/upbat,iob,cob,sage";
        private const int OldDataMinutes = 15;

        readonly ResourceManager resourceManager;
        private List<GlucoseReading> readings = [];

        public NightscoutData()
        {
            resourceManager = new("GlucoseTaskbar.Resources", typeof(Program).Assembly);
            ResetGlucose();
        }

        public event EventHandler? DataRefreshed;

        public List<NightscoutDataLastReads> NsDataLastReads { get; private set; } = [];
        internal IReadOnlyList<GlucoseReading> Readings => readings;
        internal IReadOnlyList<BatteryDevice> PhoneDevices { get; private set; } = [];
        internal SensorAge? Sensor { get; private set; }
        public string? CurrentPhoneUri { get; private set; }
        public bool OldDataGlucose { get; private set; }
        public int SensorBattery { get; private set; } = -1;
        public int CellPhoneBattery { get; private set; } = -1;
        public bool OldDataBatterySensor { get; private set; }
        public bool OldDataBatteryCellPhone { get; private set; }
        public decimal? Iob { get; private set; }
        public decimal? Cob { get; private set; }
        public bool OldDataIob { get; private set; }
        public bool OldDataCob { get; private set; }
        public bool GlucoseChangingQuickly { get; private set; }

        public async Task<bool> RefreshGlucoseData(bool showError = false)
        {
            if (!NightscoutClient.TryCreate(Properties.Settings.Default.Url, Properties.Settings.Default.Token, out NightscoutClient? client))
            {
                LogManager.Log(resourceManager.GetString("RefreshGlucoseDataInvalidUrl") ?? "Invalid Nightscout URL");
                if (showError)
                    ShowError("RefreshGlucoseDataInvalidUrl");
                ResetAll();
                return false;
            }

            string entriesJson, propertiesJson;
            try
            {
                Task<string> entriesTask = client!.GetStringAsync(EntriesUrl);
                Task<string> propertiesTask = client.GetStringAsync(PropertiesUrl);
                await Task.WhenAll(entriesTask, propertiesTask);
                entriesJson = entriesTask.Result;
                propertiesJson = propertiesTask.Result;

                if (!IsJson(entriesJson) || !IsJson(propertiesJson))
                    throw new InvalidOperationException("The content returned from the Nightscout API is not a JSON");
            }
            catch (Exception ex)
            {
                LogManager.Log(resourceManager.GetString("RefreshGlucoseDataGenericError") ?? string.Empty);
                LogManager.Log($"Error: {ex.GetType()}: {ex.Message}");

                if (showError)
                {
                    bool unauthorized = ex is HttpRequestException { StatusCode: HttpStatusCode.Unauthorized };
                    ShowError(unauthorized ? "RefreshGlucoseDataHttpRequestException401" : "RefreshGlucoseDataGenericError");
                }

                ResetAll();
                return false;
            }

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            try
            {
                ApplyReadings(NightscoutParser.ParseEntries(entriesJson), now);
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error: {ex.GetType()}: {ex.Message}");
                ResetGlucose();
            }

            try
            {
                ApplyProperties(NightscoutParser.ParseProperties(propertiesJson), now);
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error: {ex.GetType()}: {ex.Message}");
                ResetProperties();
            }

            DataRefreshed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        private void ApplyReadings(List<GlucoseReading> newReadings, long now)
        {
            if (newReadings.Count == 0)
            {
                LogManager.Log("The Nightscout returned no glucose readings.");
                ResetGlucose();
                return;
            }

            readings = newReadings;
            NsDataLastReads = readings.Select(r => new NightscoutDataLastReads
            {
                Sgv = r.Sgv.ToString(),
                Delta = NightscoutParser.FormatDelta(r.Delta),
                Direction = NightscoutParser.GetSymbol(r.Direction),
                Date = r.Date,
            }).ToList();

            OldDataGlucose = (now - readings[0].Date) / 60000 >= OldDataMinutes;
            GlucoseChangingQuickly = NightscoutParser.IsChangingQuickly(readings[0].Direction);
            UpdateTextsCulture();
        }

        private void ApplyProperties(NightscoutProperties properties, long now)
        {
            PhoneDevices = properties.Devices.Where(d => !d.IsBridge).ToList();

            BatteryDevice? phone = NightscoutParser.SelectPhone(properties.Devices, readings,
                Properties.Settings.Default.BatteryDeviceUri, CurrentPhoneUri, now);
            if (phone != null && phone.Uri != CurrentPhoneUri && PhoneDevices.Count > 1)
                LogManager.Log($"Phone battery source: {phone.Name}. Detected phones: {string.Join(", ", PhoneDevices.Select(d => d.Name))}");
            CurrentPhoneUri = phone?.Uri;
            CellPhoneBattery = phone?.Battery ?? -1;
            OldDataBatteryCellPhone = phone == null || IsOld(phone.Mills, now);

            BatteryDevice? bridge = NightscoutParser.SelectBridge(properties.Devices);
            SensorBattery = bridge?.Battery ?? -1;
            OldDataBatterySensor = bridge == null || IsOld(bridge.Mills, now);

            Iob = properties.Iob?.Value;
            OldDataIob = properties.Iob?.Mills is long iobMills && IsOld(iobMills, now);
            Cob = properties.Cob?.Value;
            OldDataCob = properties.Cob?.Mills is long cobMills && IsOld(cobMills, now);

            Sensor = properties.Sensor;
        }

        private static bool IsOld(long mills, long now) => (now - mills) / 60000 >= OldDataMinutes;

        private void ResetAll()
        {
            ResetGlucose();
            ResetProperties();
        }

        private void ResetGlucose()
        {
            readings = [];
            NsDataLastReads = [new NightscoutDataLastReads()];
            OldDataGlucose = false;
            GlucoseChangingQuickly = false;
        }

        private void ResetProperties()
        {
            CellPhoneBattery = -1;
            SensorBattery = -1;
            Iob = null;
            Cob = null;
            OldDataIob = false;
            OldDataCob = false;
        }

        private void ShowError(string resourceKey)
        {
            MessageBox.Show(resourceManager.GetString(resourceKey), resourceManager.GetString("MessageBoxTitleError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static bool IsJson(string content)
        {
            content = content.Trim();
            return (content.StartsWith('{') && content.EndsWith('}')) ||
                   (content.StartsWith('[') && content.EndsWith(']'));
        }

        //Public method that updates the texts when the language is changed
        public void UpdateTextsCulture()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (NightscoutDataLastReads read in NsDataLastReads)
            {
                if (read.Date <= 0)
                    continue;

                long timeDiff = (now - read.Date) / 60000;
                read.TimeDiffLastUpdate = timeDiff switch
                {
                    <= 0 => resourceManager.GetString("LastUpdateNow") ?? string.Empty,
                    1 => $"{timeDiff} {resourceManager.GetString("LastUpdate1Minute")}",
                    _ => $"{timeDiff} {resourceManager.GetString("LastUpdateMore1Minute")}",
                };
            }
        }
    }
}
