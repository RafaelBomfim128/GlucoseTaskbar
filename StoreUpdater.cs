// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2027 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Runtime.InteropServices;

namespace GlucoseTaskbar
{
    internal interface IUpdateSource
    {
        // Kept between runs, because the install closes the app
        long LastInstallMills { get; set; }
        // True when an update is downloaded and ready to install
        Task<bool> DownloadAsync();
        // Windows closes the app during the install and opens the new version
        Task InstallAsync();
    }

    // The Microsoft Store downloads updates by itself but can't install them while the app is open (error 0x80073D02),
    // and the widget is always open. So the Store version installs its own updates, when it won't get in the way.
    internal sealed class StoreUpdater(IUpdateSource source, Func<bool> isBusy, Func<TimeSpan, Task> delay, Func<DateTimeOffset> now)
    {
        // Windows only reopens an app that has been running for at least 60 seconds
        internal static readonly TimeSpan FirstCheck = TimeSpan.FromMinutes(5);
        // The Store accepts up to 10 checks a day
        internal static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);
        internal static readonly TimeSpan BusyRetry = TimeSpan.FromMinutes(1);
        // An install that keeps failing must not close the widget over and over
        internal static readonly TimeSpan InstallInterval = TimeSpan.FromHours(24);

        private const int RESTART_NO_CRASH = 1;
        private const int RESTART_NO_HANG = 2;
        private const int RESTART_NO_REBOOT = 8;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterApplicationRestart(string? commandLine, int flags);

        public static void Start(IWin32Window owner, Func<bool> isBusy)
        {
#if MSIX
            if (!StartupManager.IsPackaged)
                return;
            // Also covers an update started by the user in the Store app
            int result = RegisterApplicationRestart(null, RESTART_NO_CRASH | RESTART_NO_HANG | RESTART_NO_REBOOT);
            if (result != 0)
            {
                // Without it an update would close the widget, and its alerts, for good
                LogManager.Log($"Automatic updates are off: restart registration failed (0x{result:X8}).");
                return;
            }
            try
            {
                if (Windows.ApplicationModel.Package.Current.SignatureKind != Windows.ApplicationModel.PackageSignatureKind.Store)
                    return;
                _ = new StoreUpdater(new StoreSource(owner.Handle), isBusy, Task.Delay, () => DateTimeOffset.UtcNow).RunAsync();
            }
            catch (Exception ex)
            {
                LogManager.Log($"Error starting the automatic updates: {ex.Message}");
            }
#endif
        }

        internal async Task RunAsync()
        {
            await delay(FirstCheck);
            while (true)
            {
                try
                {
                    await CheckAsync();
                }
                catch (Exception ex)
                {
                    LogManager.Log($"Error updating from the Microsoft Store: {ex.Message}");
                }
                await delay(CheckInterval);
            }
        }

        internal async Task CheckAsync()
        {
            long sinceInstall = now().ToUnixTimeMilliseconds() - source.LastInstallMills;
            // A time in the future means the clock was changed
            if (sinceInstall >= 0 && sinceInstall < InstallInterval.TotalMilliseconds)
                return;
            if (!await source.DownloadAsync())
                return;
            while (isBusy())
                await delay(BusyRetry);

            source.LastInstallMills = now().ToUnixTimeMilliseconds();
            LogManager.Log("Installing an update from the Microsoft Store.");
            await source.InstallAsync();
        }

#if MSIX
        private sealed class StoreSource : IUpdateSource
        {
            private readonly Windows.Services.Store.StoreContext context = Windows.Services.Store.StoreContext.GetDefault();
            private IReadOnlyList<Windows.Services.Store.StorePackageUpdate> updates = [];

            public StoreSource(IntPtr owner)
            {
                // Desktop apps must give the Store a window, even when nothing is shown
                WinRT.Interop.InitializeWithWindow.Initialize(context, owner);
            }

            public long LastInstallMills
            {
                get => Properties.Settings.Default.LastStoreInstallMills;
                set
                {
                    Properties.Settings.Default.LastStoreInstallMills = value;
                    Properties.Settings.Default.Save();
                }
            }

            public async Task<bool> DownloadAsync()
            {
                updates = await context.GetAppAndOptionalStorePackageUpdatesAsync();
                // False when the user turned off automatic updates in the Store or is on a metered network
                if (updates.Count == 0 || !context.CanSilentlyDownloadStorePackageUpdates)
                    return false;
                var result = await context.TrySilentDownloadStorePackageUpdatesAsync(updates);
                return IsCompleted(result);
            }

            public async Task InstallAsync()
            {
                var result = await context.TrySilentDownloadAndInstallStorePackageUpdatesAsync(updates);
                IsCompleted(result);
            }

            private static bool IsCompleted(Windows.Services.Store.StorePackageUpdateResult result)
            {
                if (result.OverallState == Windows.Services.Store.StorePackageUpdateState.Completed)
                    return true;
                LogManager.Log($"The Microsoft Store update did not finish: {result.OverallState}.");
                return false;
            }
        }
#endif
    }
}
