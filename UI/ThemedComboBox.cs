// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis
// Licensed under the GNU General Public License v3.0 or later. See LICENSE.

using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace GlucoseTaskbar.UI
{
    internal class ThemedComboBox : ComboBox
    {
        private const int WM_PAINT = 0x000F;
        private const int WM_NCPAINT = 0x0085;

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        public ThemedComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.Input;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            Cursor = Cursors.Hand;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ItemHeight = Theme.Scale(this, 26);
            Theme.UseDarkScrollbars(this);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;

            bool editArea = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool highlighted = !editArea && (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(highlighted ? Theme.Accent : Theme.Input))
                e.Graphics.FillRectangle(brush, e.Bounds);

            Rectangle textBounds = new(e.Bounds.X + Theme.Scale(this, 8), e.Bounds.Y, e.Bounds.Width - Theme.Scale(this, 8), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, textBounds,
                highlighted ? Theme.AccentText : Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg is WM_PAINT or WM_NCPAINT)
                PaintChrome();
        }

        // Painted in window coordinates: the native flat style draws a light frame that includes the non-client border
        private void PaintChrome()
        {
            IntPtr hdc = GetWindowDC(Handle);
            if (hdc == IntPtr.Zero)
                return;
            try
            {
                using Graphics g = Graphics.FromHdc(hdc);
                int arrowWidth = SystemInformation.VerticalScrollBarWidth + 2;
                var arrowArea = new Rectangle(Width - arrowWidth - 2, 2, arrowWidth, Height - 4);
                using (var brush = new SolidBrush(Theme.Input))
                    g.FillRectangle(brush, arrowArea);

                g.SmoothingMode = SmoothingMode.AntiAlias;
                float cx = arrowArea.X + arrowArea.Width / 2f;
                float cy = Height / 2f;
                float size = Theme.Scale(this, 4);
                using (var pen = new Pen(Theme.TextMuted, 1.6f))
                    g.DrawLines(pen, [new PointF(cx - size, cy - size / 2), new PointF(cx, cy + size / 2), new PointF(cx + size, cy - size / 2)]);

                g.SmoothingMode = SmoothingMode.None;
                using (var inner = new Pen(Theme.Input))
                    g.DrawRectangle(inner, 1, 1, Width - 3, Height - 3);
                using var border = new Pen(Focused ? Theme.Accent : Theme.Border);
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }
            finally
            {
                ReleaseDC(Handle, hdc);
            }
        }
    }
}
