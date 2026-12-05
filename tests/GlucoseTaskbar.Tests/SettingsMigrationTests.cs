using System.Drawing;
using Xunit;

namespace GlucoseTaskbar.Tests
{
    public class SettingsMigrationTests : IDisposable
    {
        private readonly string root = Path.Combine(Path.GetTempPath(), "gt-migration-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }

        private string WriteConfig(string folder, string version, string url, DateTime written, string extra = "")
        {
            string dir = Path.Combine(root, folder, version);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "user.config");
            File.WriteAllText(path, $"""
                <?xml version="1.0" encoding="utf-8"?>
                <configuration>
                  <userSettings>
                    <GlucoseTaskbar.Properties.Settings>
                      <setting name="Url" serializeAs="String"><value>{url}</value></setting>
                      <setting name="MinTarget" serializeAs="String"><value>75.5</value></setting>
                      <setting name="CustomPosition" serializeAs="String"><value>10, 20</value></setting>
                      <setting name="ForceAlwaysInFront" serializeAs="String"><value>True</value></setting>
                      <setting name="IsUpgradeRequired" serializeAs="String"><value>False</value></setting>
                      <setting name="RemovedSetting" serializeAs="String"><value>x</value></setting>
                      {extra}
                    </GlucoseTaskbar.Properties.Settings>
                  </userSettings>
                </configuration>
                """);
            File.SetLastWriteTimeUtc(path, written);
            return path;
        }

        [Fact]
        public void Imports_the_most_recent_other_install_with_a_url()
        {
            WriteConfig("GlucoseTaskbar_Url_old", "1.0.0.0", "https://older.example", new DateTime(2025, 1, 1));
            WriteConfig("GlucoseTaskbar_Url_x86", "1.1.0.0", "https://newer.example", new DateTime(2026, 1, 1));
            WriteConfig("GlucoseTaskbar_Url_empty", "1.1.0.0", "", new DateTime(2026, 6, 1));
            string current = Path.Combine(root, "GlucoseTaskbar_Url_new", "1.2.1.0", "user.config");
            var settings = new Properties.Settings();

            Assert.True(SettingsMigration.Import(settings, current, root));
            Assert.Equal("https://newer.example", settings.Url);
            Assert.Equal(75.5m, settings.MinTarget);
            Assert.Equal(new Point(10, 20), settings.CustomPosition);
            Assert.True(settings.ForceAlwaysInFront);
            Assert.True(settings.IsUpgradeRequired);
        }

        [Fact]
        public void Ignores_the_current_config_and_missing_folders()
        {
            string current = WriteConfig("GlucoseTaskbar_Url_new", "1.2.1.0", "https://current.example", new DateTime(2026, 1, 1));
            var settings = new Properties.Settings();

            Assert.False(SettingsMigration.Import(settings, current, root));
            Assert.False(SettingsMigration.Import(settings, current, Path.Combine(root, "missing")));
        }
    }
}
