using Xunit;

namespace GlucoseTaskbar.Tests
{
    public class NightscoutParserTests
    {
        // Moment the fixtures were captured
        private const long CapturedAt = 1796430593579;

        private static string Fixture(string name) =>
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

        [Fact]
        public void XDripEntries_KeepUploadedDeltaAndDirection()
        {
            var readings = NightscoutParser.ParseEntries(Fixture("xdrip_two_phones_entries.json"));

            Assert.Equal(12, readings.Count);
            Assert.True(readings.Zip(readings.Skip(1)).All(p => p.First.Date >= p.Second.Date));
            Assert.Equal(123, readings[0].Sgv);
            Assert.Equal(Directions.Flat, readings[0].Direction);
            Assert.Equal(Directions.FortyFiveDown, readings[4].Direction);
            Assert.Equal(-5.002, readings[4].Delta!.Value, 3);
        }

        [Fact]
        public void AapsEntries_WithoutDirection_ComputeFiveMinuteDeltaAndDirection()
        {
            var readings = NightscoutParser.ParseEntries(Fixture("aaps_pump_entries.json"));

            Assert.Equal(129, readings[0].Sgv);
            Assert.Equal(12, readings[0].Delta!.Value, 3);
            Assert.Equal(Directions.SingleUp, readings[0].Direction);
            Assert.All(readings.Where(r => r.Delta.HasValue), r => Assert.True(NightscoutParser.IsComputable(r.Direction)));
        }

        [Fact]
        public void XDripProperties_CareportalIobCobAndTwoPhones()
        {
            var properties = NightscoutParser.ParseProperties(Fixture("xdrip_two_phones_properties.json"));

            Assert.Equal(2, properties.Devices.Count(d => !d.IsBridge));
            Assert.DoesNotContain(properties.Devices, d => d.IsBridge);
            Assert.NotNull(properties.Iob);
            Assert.Equal(4.414m, properties.Iob!.Value, 3);
            Assert.Null(properties.Iob.Mills);
            Assert.Equal("Care Portal", properties.Iob.Source);
            Assert.Equal(31.5m, Math.Round(properties.Cob!.Value, 1));
            Assert.Equal("Sensor Start", properties.Sensor!.EventType);
        }

        [Fact]
        public void AapsProperties_PhoneBatteryWithoutTypeIsKept()
        {
            var properties = NightscoutParser.ParseProperties(Fixture("aaps_pump_properties.json"));

            BatteryDevice phone = Assert.Single(properties.Devices);
            Assert.False(phone.IsBridge);
            Assert.Equal("Phone AAPS", phone.Name);
            Assert.Equal(56, phone.Battery);
            Assert.Equal(3.256m, properties.Iob!.Value, 3);
            Assert.NotNull(properties.Iob.Mills);
            Assert.Equal("OpenAPS", properties.Iob.Source);
            Assert.NotNull(properties.Cob);
            Assert.Equal("Sensor Change", properties.Sensor!.EventType);
        }

        [Fact]
        public void SelectPhone_Automatic_PicksTheMainUploader()
        {
            var readings = NightscoutParser.ParseEntries(Fixture("xdrip_two_phones_entries.json"));
            var properties = NightscoutParser.ParseProperties(Fixture("xdrip_two_phones_properties.json"));

            var phone = NightscoutParser.SelectPhone(properties.Devices, readings, null, null, CapturedAt);

            Assert.Equal("Phone Main", phone!.Name);
        }

        [Fact]
        public void SelectPhone_StaysOnStickyDeviceWhileFresh()
        {
            var readings = NightscoutParser.ParseEntries(Fixture("xdrip_two_phones_entries.json"));
            var properties = NightscoutParser.ParseProperties(Fixture("xdrip_two_phones_properties.json"));
            string followerUri = properties.Devices.Single(d => d.Name == "Phone Follower").Uri;

            var phone = NightscoutParser.SelectPhone(properties.Devices, readings, null, followerUri, CapturedAt);

            Assert.Equal(followerUri, phone!.Uri);
        }

        [Fact]
        public void SelectPhone_PreferredDeviceWins()
        {
            var properties = NightscoutParser.ParseProperties(Fixture("xdrip_two_phones_properties.json"));
            string followerUri = properties.Devices.Single(d => d.Name == "Phone Follower").Uri;

            var phone = NightscoutParser.SelectPhone(properties.Devices, [], followerUri, null, CapturedAt);

            Assert.Equal(followerUri, phone!.Uri);
        }

        [Fact]
        public void SelectPhone_AllStale_ReturnsMostRecent()
        {
            var properties = NightscoutParser.ParseProperties(Fixture("xdrip_two_phones_properties.json"));
            long muchLater = CapturedAt + 2 * NightscoutParser.StaleMs;

            var phone = NightscoutParser.SelectPhone(properties.Devices, [], null, null, muchLater);

            Assert.Equal(properties.Devices.Max(d => d.Mills), phone!.Mills);
        }

        [Fact]
        public void SelectPhone_StickyDeviceGoesStale_SwitchesToFreshOne()
        {
            var devices = new List<BatteryDevice>
            {
                new("a", "A", false, 50, CapturedAt - NightscoutParser.StaleMs - 1, [CapturedAt - NightscoutParser.StaleMs - 1]),
                new("b", "B", false, 80, CapturedAt - 1000, [CapturedAt - 1000]),
            };

            var phone = NightscoutParser.SelectPhone(devices, [], null, "a", CapturedAt);

            Assert.Equal("b", phone!.Uri);
        }

        [Theory]
        [InlineData(null, "N/A")]
        [InlineData(-0.4, "+0")]
        [InlineData(-4.999, "-5")]
        [InlineData(2.5, "+3")]
        public void FormatDelta(double? delta, string expected) =>
            Assert.Equal(expected, NightscoutParser.FormatDelta(delta));

        [Theory]
        [InlineData(0, Directions.Flat)]
        [InlineData(5, Directions.Flat)]
        [InlineData(7, Directions.FortyFiveUp)]
        [InlineData(12, Directions.SingleUp)]
        [InlineData(20, Directions.DoubleUp)]
        [InlineData(-6, Directions.FortyFiveDown)]
        [InlineData(-11, Directions.SingleDown)]
        [InlineData(-18, Directions.DoubleDown)]
        public void DirectionFromDelta(double delta, Directions expected) =>
            Assert.Equal(expected, NightscoutParser.DirectionFromDelta(delta));

        [Fact]
        public void EmptyAndInvalidEntriesAreSkipped()
        {
            var readings = NightscoutParser.ParseEntries("[{\"sgv\":0,\"date\":1},{\"date\":2},{\"sgv\":100,\"date\":3,\"direction\":\"NOT COMPUTABLE\"}]");

            GlucoseReading reading = Assert.Single(readings);
            Assert.Equal(Directions.NOT_COMPUTABLE, reading.Direction);
            Assert.Null(reading.Delta);
        }

        [Fact]
        public void PropertiesWithoutLoopPlugins_ReturnNulls()
        {
            var properties = NightscoutParser.ParseProperties("{\"upbat\":{\"display\":\"?\"}}");

            Assert.Empty(properties.Devices);
            Assert.Null(properties.Iob);
            Assert.Null(properties.Cob);
            Assert.Null(properties.Sensor);
        }
    }

    public class NightscoutClientTests
    {
        [Theory]
        [InlineData("my.nightscout.com", "https://my.nightscout.com/")]
        [InlineData("  http://my.nightscout.com/ns  ", "http://my.nightscout.com/ns/")]
        [InlineData("https://x.fly.dev/", "https://x.fly.dev/")]
        public void NormalizesValidUrls(string input, string expected)
        {
            Assert.True(NightscoutClient.TryNormalizeBaseUri(input, out Uri? uri));
            Assert.Equal(expected, uri!.ToString());
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("ftp://my.nightscout.com")]
        [InlineData("https://")]
        public void RejectsInvalidUrls(string? input) =>
            Assert.False(NightscoutClient.TryNormalizeBaseUri(input, out _));

        [Fact]
        public void HashIsLowercaseSha1() =>
            Assert.Equal("a94a8fe5ccb19ba61c4c0873d391e987982fbbd3", NightscoutClient.GetHashSha1("test"));
    }
}
