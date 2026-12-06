// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using Microsoft.Win32;
using System.ComponentModel;
using System.Diagnostics;

namespace GlucoseTaskbar
{
    // The copy installed by the GitHub installer (Inno Setup). The Microsoft Store version offers to remove it,
    // so the two don't run side by side; the installer does the opposite (installer/GlucoseTaskbarInstaller.iss).
    internal static class ClassicInstall
    {
        // Same AppId as the installer; up to 1.1.0 it was registered in the 32-bit view
        private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{7C40F2DC-8810-4458-B50F-B2B346F4F232}_is1";
        private const int ERROR_CANCELLED = 1223;

        public static string? FindUninstaller()
        {
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                using RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using RegistryKey? key = baseKey.OpenSubKey(UninstallKey);
                if (key?.GetValue("UninstallString") is string value)
                {
                    string path = value.Trim().Trim('"');
                    if (File.Exists(path))
                        return path;
                }
            }
            return null;
        }

        public static void OfferRemoval(IWin32Window owner, Func<string, string> text)
        {
            var settings = Properties.Settings.Default;
            if (!StartupManager.IsPackaged || settings.SkipClassicInstallCheck)
                return;
            string? uninstaller;
            try
            {
                uninstaller = FindUninstaller();
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error looking for the installer version: {ex.Message}");
                return;
            }
            if (uninstaller == null)
                return;

            if (MessageBox.Show(owner, text("ClassicInstallFoundMessage"), "Glucose Taskbar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                settings.SkipClassicInstallCheck = true;
                try
                {
                    MutexManager.Acquire();
                    settings.Save();
                }
                finally
                {
                    MutexManager.Release();
                }
                return;
            }

            try
            {
                // The installer version is per machine, so its uninstaller asks for administrator rights
                Process.Start(new ProcessStartInfo(uninstaller, "/SILENT /SUPPRESSMSGBOXES /NORESTART") { UseShellExecute = true, Verb = "runas" });
                LogManager.Log("Uninstalling the installer version.");
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ERROR_CANCELLED)
            {
                LogManager.Log("Uninstall of the installer version cancelled; asking again next time.");
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error uninstalling the installer version: {ex.Message}");
            }
        }
    }
}
