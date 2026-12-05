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

using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace GlucoseTaskbar.UI
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(23, 24, 28);
        public static readonly Color Sidebar = Color.FromArgb(17, 18, 21);
        public static readonly Color Surface = Color.FromArgb(32, 34, 39);
        public static readonly Color Input = Color.FromArgb(42, 45, 51);
        public static readonly Color InputHover = Color.FromArgb(50, 53, 60);
        public static readonly Color Border = Color.FromArgb(54, 57, 64);
        public static readonly Color Text = Color.FromArgb(232, 234, 237);
        public static readonly Color TextMuted = Color.FromArgb(154, 160, 166);
        public static readonly Color Accent = Color.FromArgb(47, 191, 113);
        public static readonly Color AccentHover = Color.FromArgb(62, 210, 128);
        public static readonly Color AccentText = Color.FromArgb(12, 32, 20);
        public static readonly Color Warning = Color.FromArgb(242, 201, 76);
        public static readonly Color Danger = Color.FromArgb(235, 87, 87);
        public static readonly Color ToggleOff = Color.FromArgb(74, 78, 87);

        private static readonly string FontFamilyName = IsFontInstalled("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
        private static readonly string IconFontName = IsFontInstalled("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

        public static Font Body { get; } = new(FontFamilyName, 10f);
        public static Font BodySmall { get; } = new(FontFamilyName, 9f);
        public static Font BodyStrong { get; } = new(FontFamilyName, 10f, FontStyle.Bold);
        public static Font CardTitle { get; } = new(FontFamilyName, 11f, FontStyle.Bold);
        public static Font PageTitle { get; } = new(FontFamilyName, 18f, FontStyle.Bold);
        public static Font AppTitle { get; } = new(FontFamilyName, 12f, FontStyle.Bold);
        public static Font Icons { get; } = new(IconFontName, 11f);

        public static int Scale(Control control, int value) => (int)Math.Round(value * control.DeviceDpi / 96f);

        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void PrepareGraphics(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static void ApplyWindowChrome(Form form)
        {
            void Apply()
            {
                if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
                    return;
                int enabled = 1;
                DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref enabled, sizeof(int));
                if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
                {
                    int round = DWMWCP_ROUND;
                    DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
                    int caption = ColorTranslator.ToWin32(Background);
                    DwmSetWindowAttribute(form.Handle, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
                }
            }

            if (form.IsHandleCreated)
                Apply();
            else
                form.HandleCreated += (_, _) => Apply();
        }

        // Windows 11 draws its own 1px frame around rounded windows
        public static void SetBorderColor(Form form, Color color)
        {
            void Apply()
            {
                if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
                    return;
                int value = ColorTranslator.ToWin32(color);
                DwmSetWindowAttribute(form.Handle, DWMWA_BORDER_COLOR, ref value, sizeof(int));
            }

            if (form.IsHandleCreated)
                Apply();
            else
                form.HandleCreated += (_, _) => Apply();
        }

        // Dark scrollbars for scrollable controls (Windows 10 1809+)
        public static void UseDarkScrollbars(Control control)
        {
            if (control.IsHandleCreated)
                SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            else
                control.HandleCreated += (_, _) => SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
        }

        public static ToolTip CreateToolTip()
        {
            var toolTip = new ToolTip { OwnerDraw = true, InitialDelay = 300, AutoPopDelay = 20000, ReshowDelay = 100 };
            toolTip.Popup += (_, e) =>
            {
                Control control = e.AssociatedControl!;
                Size text = TextRenderer.MeasureText(toolTip.GetToolTip(control), BodySmall, new Size(Scale(control, 360), 0), TextFormatFlags.WordBreak);
                e.ToolTipSize = new Size(text.Width + Scale(control, 20), text.Height + Scale(control, 14));
            };
            toolTip.Draw += (_, e) =>
            {
                using (var background = new SolidBrush(Input))
                    e.Graphics.FillRectangle(background, e.Bounds);
                using (var border = new Pen(Border))
                    e.Graphics.DrawRectangle(border, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
                var textBounds = Rectangle.Inflate(e.Bounds, -Scale(e.AssociatedControl!, 10), -Scale(e.AssociatedControl!, 7));
                TextRenderer.DrawText(e.Graphics, e.ToolTipText, BodySmall, textBounds, Text, TextFormatFlags.WordBreak | TextFormatFlags.Left);
            };
            return toolTip;
        }

        private static bool IsFontInstalled(string name)
        {
            using var collection = new InstalledFontCollection();
            return collection.Families.Any(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string? appName, string? idList);
    }
}
