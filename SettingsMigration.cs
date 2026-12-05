// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.ComponentModel;
using System.Configuration;
using System.Xml.Linq;

namespace GlucoseTaskbar
{
    // .NET keeps user settings in a folder derived from the exe path, so an install in a new folder
    // (1.1.0 lived in Program Files (x86)) starts empty. This copies the most recent settings of another install.
    internal static class SettingsMigration
    {
        public static bool ImportFromOtherInstall(ApplicationSettingsBase settings)
        {
            try
            {
                string current = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath;
                // ...\<company>\<app>_Url_<hash>\<version>\user.config
                string? root = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(current)));
                return root != null && Import(settings, current, root);
            }
            catch (Exception ex)
            {
                LogManager.Log($"Settings import failed: {ex.Message}");
                return false;
            }
        }

        internal static bool Import(ApplicationSettingsBase settings, string currentConfig, string root)
        {
            if (!Directory.Exists(root))
                return false;

            string sectionName = settings.GetType().FullName!;
            var candidates = Directory.EnumerateFiles(root, "user.config", SearchOption.AllDirectories)
                .Where(f => !string.Equals(Path.GetFullPath(f), Path.GetFullPath(currentConfig), StringComparison.OrdinalIgnoreCase))
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.LastWriteTimeUtc);

            foreach (FileInfo file in candidates)
            {
                Dictionary<string, string>? values = Read(file.FullName, sectionName);
                if (values == null || !values.TryGetValue("Url", out string? url) || string.IsNullOrWhiteSpace(url))
                    continue;

                foreach (var (name, value) in values)
                {
                    SettingsProperty? property = settings.Properties[name];
                    if (property == null || name == "IsUpgradeRequired")
                        continue;
                    try
                    {
                        settings[name] = TypeDescriptor.GetConverter(property.PropertyType).ConvertFromInvariantString(value);
                    }
                    catch (Exception ex) when (ex is FormatException or NotSupportedException or ArgumentException)
                    {
                    }
                }
                LogManager.Log("Settings imported from a previous install.");
                return true;
            }
            return false;
        }

        private static Dictionary<string, string>? Read(string path, string sectionName)
        {
            try
            {
                XElement? section = XDocument.Load(path).Root?.Element("userSettings")?.Element(sectionName);
                return section?.Elements("setting")
                    .Where(s => s.Attribute("name") != null && s.Element("value") != null)
                    .GroupBy(s => s.Attribute("name")!.Value)
                    .ToDictionary(g => g.Key, g => g.First().Element("value")!.Value);
            }
            catch (System.Xml.XmlException)
            {
                return null;
            }
        }
    }
}
