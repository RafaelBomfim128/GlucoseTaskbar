// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Runtime.InteropServices;

namespace GlucoseTaskbar
{
    // Keeps a window above other topmost windows (such as the taskbar) without ever activating it.
    // Reacts as soon as another window takes the foreground; a slow timer covers z-order changes without a focus change.
    internal sealed class TopmostKeeper : IDisposable
    {
        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOOWNERZORDER = 0x0200;
        private static readonly IntPtr HWND_TOPMOST = new(-1);

        private delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc callback, uint processId, uint threadId, uint flags);

        [DllImport("user32.dll")]
        private static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

        private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumThreadWindows(uint threadId, EnumWindowsProc callback, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder className, int maxCount);

        private readonly Form form;
        private readonly Func<bool> paused;
        private readonly WinEventProc callback;
        private readonly EnumWindowsProc raiseTooltip;
        private readonly System.Windows.Forms.Timer fallbackTimer = new() { Interval = 500 };
        // The shell may raise the taskbar right after the foreground event, so the window is raised again shortly after
        private readonly System.Windows.Forms.Timer followUpTimer = new() { Interval = 150 };
        private IntPtr hook;

        public TopmostKeeper(Form form, Func<bool> paused)
        {
            this.form = form;
            this.paused = paused;
            callback = OnForegroundChanged;
            raiseTooltip = RaiseIfTooltip;
            fallbackTimer.Tick += (_, _) => Raise();
            followUpTimer.Tick += (_, _) =>
            {
                followUpTimer.Stop();
                Raise();
            };
        }

        public bool Enabled
        {
            get => hook != IntPtr.Zero;
            set
            {
                if (value == Enabled)
                    return;
                if (value)
                {
                    hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, callback, 0, 0,
                        WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
                    fallbackTimer.Start();
                    Raise();
                }
                else
                {
                    UnhookWinEvent(hook);
                    hook = IntPtr.Zero;
                    fallbackTimer.Stop();
                    followUpTimer.Stop();
                }
            }
        }

        // Out-of-context hooks are delivered through this thread's message loop, so this runs on the UI thread
        private void OnForegroundChanged(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            Raise();
            followUpTimer.Stop();
            followUpTimer.Start();
        }

        public void Raise()
        {
            if (!form.IsHandleCreated || !form.Visible || paused())
                return;
            SetWindowPos(form.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
            // A tooltip being shown would otherwise end up behind the widget
            EnumThreadWindows(GetCurrentThreadId(), raiseTooltip, IntPtr.Zero);
        }

        private static bool RaiseIfTooltip(IntPtr hwnd, IntPtr lParam)
        {
            if (!IsWindowVisible(hwnd))
                return true;
            var className = new System.Text.StringBuilder(128);
            GetClassName(hwnd, className, className.Capacity);
            // WinForms superclasses the native tooltip: "WindowsForms10.tooltips_class32.app..."
            if (className.ToString().Contains("tooltips_class32", StringComparison.Ordinal))
                SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
            return true;
        }

        public void Dispose()
        {
            Enabled = false;
            fallbackTimer.Dispose();
            followUpTimer.Dispose();
        }
    }
}
