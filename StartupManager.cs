// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace GlucoseTaskbar
{
    internal enum StartupResult { Done, BlockedByUser, BlockedByPolicy }

    // Opens the app when the user signs in. The installer version uses the HKCU Run key; the Microsoft Store (MSIX)
    // version can't, because packaged apps write HKCU to a private copy, so it uses the package's StartupTask.
    internal static class StartupManager
    {
        private const string RunKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run";
        private const string RunValue = "Glucose Taskbar";
        // Must match the TaskId in installer/msix/AppxManifest.xml
        private const string StartupTaskId = "GlucoseTaskbarStartup";
        private const int APPMODEL_ERROR_NO_PACKAGE = 15700;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, char[]? packageFullName);

        public static bool IsPackaged { get; } = DetectPackage();

        private static bool DetectPackage()
        {
            int length = 0;
            return GetCurrentPackageFullName(ref length, null) != APPMODEL_ERROR_NO_PACKAGE;
        }

        public static bool IsEnabled()
        {
#if MSIX
            if (IsPackaged)
            {
                var task = GetTask();
                return task != null && task.State is Windows.ApplicationModel.StartupTaskState.Enabled
                    or Windows.ApplicationModel.StartupTaskState.EnabledByPolicy;
            }
#endif
            using RegistryKey? rk = Registry.CurrentUser.OpenSubKey(RunKey, false);
            return rk?.GetValue(RunValue) is string registryValue
                && registryValue.Equals($"\"{Application.ExecutablePath}\"", StringComparison.OrdinalIgnoreCase);
        }

        public static async Task<StartupResult> SetEnabledAsync(bool enable)
        {
#if MSIX
            if (IsPackaged)
                return await SetPackageTaskAsync(enable);
#endif
            using RegistryKey? rk = Registry.CurrentUser.OpenSubKey(RunKey, true);
            if (rk != null)
            {
                if (enable)
                    rk.SetValue(RunValue, $"\"{Application.ExecutablePath}\"");
                else
                    rk.DeleteValue(RunValue, false);
            }
            return await Task.FromResult(StartupResult.Done);
        }

        public static void OpenWindowsStartupSettings()
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error opening the startup settings: {ex.Message}");
            }
        }

#if MSIX
        private static Windows.ApplicationModel.StartupTask? GetTask()
        {
            try
            {
                return Windows.ApplicationModel.StartupTask.GetAsync(StartupTaskId).AsTask().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error reading the startup task: {ex.Message}");
                return null;
            }
        }

        private static async Task<StartupResult> SetPackageTaskAsync(bool enable)
        {
            try
            {
                var task = await Windows.ApplicationModel.StartupTask.GetAsync(StartupTaskId);
                if (!enable)
                {
                    if (task.State == Windows.ApplicationModel.StartupTaskState.EnabledByPolicy)
                        return StartupResult.BlockedByPolicy;
                    task.Disable();
                    return StartupResult.Done;
                }

                var state = task.State;
                if (state == Windows.ApplicationModel.StartupTaskState.Disabled)
                    state = await task.RequestEnableAsync();
                return state switch
                {
                    Windows.ApplicationModel.StartupTaskState.DisabledByUser => StartupResult.BlockedByUser,
                    Windows.ApplicationModel.StartupTaskState.DisabledByPolicy => StartupResult.BlockedByPolicy,
                    _ => StartupResult.Done,
                };
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error changing the startup task: {ex.Message}");
                return StartupResult.BlockedByPolicy;
            }
        }
#endif
    }
}
