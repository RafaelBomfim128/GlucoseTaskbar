// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Runtime.InteropServices;

namespace GlucoseTaskbar
{
    // Detects another app in use that covers a whole monitor (a game, a full-screen video)
    internal static class FullScreenApp
    {
        private const int WS_CAPTION = 0x00C00000;
        private const int GWL_STYLE = -16;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hwnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hwnd, ref Point point);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder className, int maxCount);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        // The area is the widget's: a full-screen app on another monitor doesn't count
        public static bool IsUnder(Rectangle area)
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
                return false;
            GetWindowThreadProcessId(hwnd, out uint processId);
            return processId != (uint)Environment.ProcessId && IsUnder(hwnd, area);
        }

        internal static bool IsUnder(IntPtr hwnd, Rectangle area)
        {
            var className = new System.Text.StringBuilder(64);
            GetClassName(hwnd, className, className.Capacity);
            // The desktop and the taskbar
            if (className.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
                return false;

            RECT rect;
            var origin = Point.Empty;
            if ((GetWindowLong(hwnd, GWL_STYLE) & WS_CAPTION) == WS_CAPTION)
            {
                // A maximized window also covers the monitor when the taskbar hides itself.
                // Some games keep the title bar style, but draw over the whole monitor.
                if (IsZoomed(hwnd) || !GetClientRect(hwnd, out rect) || !ClientToScreen(hwnd, ref origin))
                    return false;
            }
            else if (!GetWindowRect(hwnd, out rect))
                return false;

            var window = new Rectangle(origin.X + rect.Left, origin.Y + rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
            return window.Contains(Screen.FromHandle(hwnd).Bounds) && window.IntersectsWith(area);
        }
    }
}
