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

using System.Configuration;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Newtonsoft.Json;
using System.Resources;
using System.Windows.Forms;
using GlucoseTaskbar.UI;
using System.Net.Http.Headers;
using static System.Net.Mime.MediaTypeNames;

namespace GlucoseTaskbar
{
    public partial class GlucoseTaskbar : Form
    {
        readonly ResourceManager resourceManager;
        readonly NightscoutData nsData;
        readonly SettingsForm settingsForm;
        readonly ControlPropertiesManager controlPropertiesManager;
        BatteryIcon? SensorBatteryIcon;
        BatteryIcon? CellPhoneBatteryIcon;
        IobCobIcon? IobIcon;
        Label? IobLabel;
        IobCobIcon? CobIcon;
        Label? CobLabel;
        Label? SettingsOpenLabel;
        readonly float dpiScale;
        readonly ToolStripMenuItem LatestReadsToolStripMenuItem = new();
        readonly AlertManager alertManager;
        readonly TopmostKeeper topmostKeeper;
        LatestReadsForm? latestReadsForm;
        long lastLeftClickTicks;
        Point lastLeftClickPosition;

        //Importing native Windows functions to allow draggin the Form
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_CAPTION = 0x00C00000;
        private const int GWL_STYLE = -16;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder className, int maxCount);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        // Tool window: kept out of Alt+Tab. No-activate: clicking or dragging the widget doesn't take focus from a game.
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation => true;

        IntPtr foregroundBeforeMenu;
        int deltaBaseLeft;

        public GlucoseTaskbar()
        {
            if (Properties.Settings.Default.IsUpgradeRequired)
            {
                Properties.Settings.Default.Upgrade();
                if (string.IsNullOrWhiteSpace(Properties.Settings.Default.Url))
                    SettingsMigration.ImportFromOtherInstall(Properties.Settings.Default);
                Properties.Settings.Default.IsUpgradeRequired = false;
                Properties.Settings.Default.Save();
            }

            resourceManager = new("GlucoseTaskbar.Resources", typeof(Program).Assembly);
            nsData = new NightscoutData();
            alertManager = new AlertManager(this, nsData);
            settingsForm = new(this, nsData);
            controlPropertiesManager = new ControlPropertiesManager(this);
            dpiScale = DeviceDpi / 96f;
            InitializeComponent();
            InitializeOtherComponents();
            // Paused while the context menu is open, so the widget doesn't cover it
            topmostKeeper = new TopmostKeeper(this, () => MenuContextMenuStrip.Visible);
            FormClosed += (_, _) => topmostKeeper.Dispose();
        }

        private async void GlucoseTaskbar_LoadAsync(object sender, EventArgs e)
        {
            SetFormPosition();
            SetDataFetchInterval();
            if (Properties.Settings.Default.Url.Trim() == String.Empty)
            {
                OpenSettingsForm(); //Open settings if url is not defined
            }
            else
            {
                await RefreshGlucoseData(true);
                DataFetchTimer.Start();
            }
            this.TopLevel = true;
            this.TopMost = true;
            this.BringToFront();
            SetForceAlwaysInFront();
            BeginInvoke(() => ClassicInstall.OfferRemoval(this, key => resourceManager.GetString(key) ?? key));
        }

        private void SetContextMenuTexts()
        {
            LatestReadsToolStripMenuItem.Text = resourceManager.GetString("LatestReadsToolStripMenuItem");
            SettingsToolStripMenuItem.Text = resourceManager.GetString("SettingsToolStripMenuItem");
            RefreshDataToolStripMenuItem.Text = resourceManager.GetString("RefreshDataToolStripMenuItem");
            LockPositionToolStripMenuItem.Text = resourceManager.GetString("LockPositionToolStripMenuItem");
            MoveToToolStripMenuItem.Text = resourceManager.GetString("MoveToToolStripMenuItem");
            BottomLeftCornerToolStripMenuItem.Text = resourceManager.GetString("BottomLeftCornerToolStripMenuItem");
            CenterScreenToolStripMenuItem.Text = resourceManager.GetString("CenterScreenToolStripMenuItem");
            BottomRightCornerToolStripMenuItem.Text = resourceManager.GetString("BottomRightCornerToolStripMenuItem");
            SaveCustomPositionToolStripMenuItem.Text = resourceManager.GetString("SaveCustomPositionToolStripMenuItem");
            RestoreCustomPositionToolStripMenuItem.Text = resourceManager.GetString("RestoreCustomPositionToolStripMenuItem");
            ExitToolStripMenuItem.Text = resourceManager.GetString("ExitToolStripMenuItem");
        }

        private void SetTooltipsTexts()
        {
            TipsToolTip.SetToolTip(GlucoseValueLabel, resourceManager.GetString("GlucoseValueLabelTip"));
            TipsToolTip.SetToolTip(DeltaLabel, resourceManager.GetString("DeltaLabelTip"));
            TipsToolTip.SetToolTip(LastUpdateLabel, resourceManager.GetString("LastUpdateLabelTip"));
            SetBatteryTooltips();

            if (IobIcon != null)
                TipsToolTip.SetToolTip(IobIcon, resourceManager.GetString("IobTip"));

            if (IobLabel != null)
                TipsToolTip.SetToolTip(IobLabel, resourceManager.GetString("IobTip"));

            if (CobIcon != null)
                TipsToolTip.SetToolTip(CobIcon, resourceManager.GetString("CobTip"));

            if (CobLabel != null)
                TipsToolTip.SetToolTip(CobLabel, resourceManager.GetString("CobTip"));
        }

        private void InitializeOtherComponents()
        {
            SensorBatteryIcon = new BatteryIcon { Size = new Size((int)(19 * dpiScale), (int)(36 * dpiScale)) };
            CellPhoneBatteryIcon = new BatteryIcon { Size = new Size((int)(19 * dpiScale), (int)(36 * dpiScale)) };
            IobIcon = new IobCobIcon { Kind = IobCobKind.Insulin, Size = new Size((int)(19 * dpiScale), (int)(19 * dpiScale)) };
            IobLabel = new Label()
            {
                Text = "0,00 U",
                Font = new System.Drawing.Font("Microsoft Sans Serif", 10),
                ForeColor = Color.White,
                AutoSize = true
            };
            CobIcon = new IobCobIcon { Kind = IobCobKind.Carbs, Size = new Size((int)(19 * dpiScale), (int)(19 * dpiScale)) };
            CobLabel = new Label()
            {
                Text = "0 g",
                Font = new System.Drawing.Font("Microsoft Sans Serif", 10),
                ForeColor = Color.White,
                AutoSize = true
            };
            SettingsOpenLabel = new Label()
            {
                Text = resourceManager.GetString("SettingsOpenLabel"),
                Font = new System.Drawing.Font("Arial", 14),
                ForeColor = Color.White,
                AutoSize = true,
                Visible = false
            };
            SetOpacity();
            CultureManager.SetCulture();
            AttachMouseDownEventToControls(this);
            MenuContextMenuStrip.Closed += MenuContextMenuStrip_Closed;
            // Tooltips also show while another app is active, except over a full-screen app
            TipsToolTip.ShowAlways = true;
            TipsToolTip.Popup += (_, e) => e.Cancel = IsOtherAppFullScreen();
            LatestReadsToolStripMenuItem.Click += (_, _) => OpenLatestReadsForm();
            MenuContextMenuStrip.Items.Insert(0, LatestReadsToolStripMenuItem);
            SetTooltipsTexts();
            SetContextMenuTexts();
            LockPositionToolStripMenuItem.Checked = Properties.Settings.Default.LockPosition;
            SettingsOpenLabel.BringToFront();
            SettingsOpenLabel.Location = new Point((this.ClientSize.Width - SettingsOpenLabel.Width) / 2, (this.ClientSize.Height - SettingsOpenLabel.Height) / 2);
            this.Controls.Add(SettingsOpenLabel);
            AttachMouseDownEventToControls(SensorBatteryIcon);
            AttachMouseDownEventToControls(CellPhoneBatteryIcon);
            AttachMouseDownEventToControls(IobIcon);
            AttachMouseDownEventToControls(IobLabel);
            AttachMouseDownEventToControls(CobIcon);
            AttachMouseDownEventToControls(CobLabel);
            AttachMouseDownEventToControls(SettingsOpenLabel);
            controlPropertiesManager.StoreOriginalProperties(this);
            controlPropertiesManager.StoreOriginalProperties(SettingsOpenLabel);
            controlPropertiesManager.StoreOriginalProperties(SensorBatteryIcon);
            controlPropertiesManager.StoreOriginalProperties(CellPhoneBatteryIcon);
            controlPropertiesManager.StoreOriginalProperties(IobIcon);
            controlPropertiesManager.StoreOriginalProperties(IobLabel);
            controlPropertiesManager.StoreOriginalProperties(CobIcon);
            controlPropertiesManager.StoreOriginalProperties(CobLabel);
            SetProgramSize();
        }

        public async Task<bool> RefreshGlucoseData(bool showError = false)
        {
            bool success = await nsData.RefreshGlucoseData(showError);
            FillData();
            FixPosition();
            return success;
        }

        private void FillData()
        {
            GlucoseValueLabel.Text = $"{nsData.NsDataLastReads[0].Sgv} {nsData.NsDataLastReads[0].Direction}";
            int sgv;
            decimal minTarget, maxTarget;
            bool oldData = nsData.OldDataGlucose;
            SetDataFetchInterval();

            try
            {
                sgv = int.Parse(nsData.NsDataLastReads[0].Sgv);
                minTarget = Properties.Settings.Default.MinTarget;
                maxTarget = Properties.Settings.Default.MaxTarget;

                if (sgv < minTarget || sgv > maxTarget || oldData) //if off target or old, set yellow color
                {
                    GlucoseValueLabel.ForeColor = Color.Yellow;
                }
                else
                {
                    GlucoseValueLabel.ForeColor = Color.Green;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error: {ex.GetType()}: {ex.Message}");
                GlucoseValueLabel.ForeColor = Color.Yellow;
            }

            DeltaLabel.Text = nsData.NsDataLastReads[0].Delta;
            LastUpdateLabel.Text = nsData.NsDataLastReads[0].TimeDiffLastUpdate;
            // The delta moves right only when the glucose text is wider than usual, so the widget doesn't jitter
            int gap = (int)(4 * dpiScale * (float)Properties.Settings.Default.ProgramSize);
            DeltaLabel.Left = Math.Max(deltaBaseLeft, GlucoseValueLabel.Right + gap);

            FillBattery();
            FillIobCob();

            SetStrikeout(GlucoseValueLabel, oldData);
            SetStrikeout(DeltaLabel, oldData);
            if (IobLabel != null)
                SetStrikeout(IobLabel, oldData || nsData.OldDataIob);
            if (CobLabel != null)
                SetStrikeout(CobLabel, oldData || nsData.OldDataCob);

            SetBatteryTooltips();
        }


        private void SetBatteryTooltips()
        {
            static string Percent(int value) => BatteryIcon.Segments(value) < 0 ? "—" : $"{value}%";
            if (SensorBatteryIcon != null)
                TipsToolTip.SetToolTip(SensorBatteryIcon, $"{resourceManager.GetString("SensorBatteryPictureBoxTip")}: {Percent(nsData.SensorBattery)}");
            if (CellPhoneBatteryIcon != null)
                TipsToolTip.SetToolTip(CellPhoneBatteryIcon, $"{resourceManager.GetString("CellPhoneBatteryPictureBoxTip")}: {Percent(nsData.CellPhoneBattery)}");
        }

        private static void SetStrikeout(Label label, bool strikeout)
        {
            if (label.Font.Strikeout == strikeout)
                return;
            FontStyle style = strikeout ? label.Font.Style | FontStyle.Strikeout : label.Font.Style & ~FontStyle.Strikeout;
            label.Font = new System.Drawing.Font(label.Font, style);
        }

        private void FillBattery()
        {
            decimal scale = Properties.Settings.Default.ProgramSize;

            SensorBatteryIcon?.SetValue(nsData.SensorBattery, nsData.OldDataBatterySensor);
            CellPhoneBatteryIcon?.SetValue(nsData.CellPhoneBattery, nsData.OldDataBatteryCellPhone);

            int x = Math.Max(DeltaLabel.Right, LastUpdateLabel.Right);
            int margin = (int)(5 * dpiScale * (float)scale);
            x += margin;

            string battery = Properties.Settings.Default.ShowBattery;
            if (battery == BatteryDisplay.Sensor && SensorBatteryIcon != null)
            {
                SensorBatteryIcon.Location = new Point(x, 0);
                this.Controls.Remove(CellPhoneBatteryIcon);
                this.Controls.Add(SensorBatteryIcon);
            }
            else if (battery == BatteryDisplay.CellPhone && CellPhoneBatteryIcon != null)
            {
                CellPhoneBatteryIcon.Location = new Point(x, 0);
                this.Controls.Remove(SensorBatteryIcon);
                this.Controls.Add(CellPhoneBatteryIcon);
            }
            else if (battery == BatteryDisplay.Both && SensorBatteryIcon != null && CellPhoneBatteryIcon != null)
            {
                SensorBatteryIcon.Location = new Point(x, 0);
                CellPhoneBatteryIcon.Location = new Point(x + SensorBatteryIcon.Width, 0);
                this.Controls.Add(SensorBatteryIcon);
                this.Controls.Add(CellPhoneBatteryIcon);
            }
            else if (battery == BatteryDisplay.None)
            {
                this.Controls.Remove(SensorBatteryIcon);
                this.Controls.Remove(CellPhoneBatteryIcon);
            }
            
            ControlPropertiesManager.AdjustWidthFormSize(this, margin);
        }

        private void FillIobCob()
        {
            if (IobLabel == null || CobLabel == null || IobIcon == null || CobIcon == null)
                return;
            IobLabel.Text = nsData.Iob is decimal iob ? $"{iob.ToString("0.00", CultureInfo.CurrentCulture)} U" : "— U";
            CobLabel.Text = nsData.Cob is decimal cob ? $"{cob.ToString("0", CultureInfo.CurrentCulture)} g" : "— g";
            decimal scale = Properties.Settings.Default.ProgramSize;
            int margin = (int)(5 * dpiScale * (float)scale);

            var controlsToCompare = new List<Control>();

            if (SensorBatteryIcon != null)
                controlsToCompare.Add(SensorBatteryIcon);

            if (CellPhoneBatteryIcon != null)
                controlsToCompare.Add(CellPhoneBatteryIcon);

            controlsToCompare.Add(DeltaLabel);
            controlsToCompare.Add(LastUpdateLabel);

            int xPictureBox =
                ControlPropertiesManager.GetRightMostControl(this, [.. controlsToCompare])?.Right ?? 0; xPictureBox += margin;

            IobIcon.Location = new Point(xPictureBox, 0);
            CobIcon.Location = new Point(xPictureBox, IobIcon.Bottom);

            int xLabel = IobIcon.Right + margin;
            IobLabel.Location = new Point(xLabel, 0);
            CobLabel.Location = new Point(xLabel, IobIcon.Bottom);

            bool showIobCob = Properties.Settings.Default.ShowIobCob;
            if (showIobCob)
            {
                this.Controls.Add(IobIcon);
                this.Controls.Add(CobIcon);
                this.Controls.Add(IobLabel);
                this.Controls.Add(CobLabel);
            }
            else
            {
                this.Controls.Remove(IobIcon);
                this.Controls.Remove(CobIcon);
                this.Controls.Remove(IobLabel);
                this.Controls.Remove(CobLabel);
            }
            ControlPropertiesManager.AdjustWidthFormSize(this, margin);
        }

        private void OpenSettingsForm()
        {
            if (settingsForm.Visible)
            {
                settingsForm.BringToFront();
                return;
            }

            DataFetchTimer.Stop();

            foreach (Control control in this.Controls)
            {
                control.Visible = false;
            }

            if (SettingsOpenLabel != null)
            {
                SettingsOpenLabel.Location = new Point((this.ClientSize.Width - SettingsOpenLabel.Width) / 2, (this.ClientSize.Height - SettingsOpenLabel.Height) / 2);
                SettingsOpenLabel.Visible = true;
            }

            settingsForm.ShowDialog();

            foreach (Control control in this.Controls)
            {
                control.Visible = true;
            }

            if (SettingsOpenLabel != null)
            {
                SettingsOpenLabel.Visible = false;
            }

            SetDataFetchInterval();
            DataFetchTimer.Start();
        }

        //Scale function
        public void SetProgramSize()
        {
            controlPropertiesManager.RestoreOriginalProperties();
            decimal scale = Properties.Settings.Default.ProgramSize;
            Width = (int)(Width * scale);
            Height = (int)(Height * scale);

            foreach (Control control in Controls)
            {
                int originalX = control.Location.X;
                int originalY = control.Location.Y;

                control.Width = (int)(control.Width * scale);
                control.Height = (int)(control.Height * scale);

                control.Location = new Point((int)(originalX * scale), (int)(originalY * scale));

                control.Font = new System.Drawing.Font(control.Font.FontFamily, control.Font.Size * (float)scale, control.Font.Style);

                control.PerformLayout();
            }

            // Controls that are only added when their setting is on are scaled too, so they are ready when shown
            foreach (Control? control in new Control?[] { SensorBatteryIcon, CellPhoneBatteryIcon, IobIcon, IobLabel, CobIcon, CobLabel })
            {
                if (control == null || Controls.Contains(control))
                    continue;
                control.Size = new Size((int)(control.Width * scale), (int)(control.Height * scale));
                control.Location = new Point((int)(control.Left * scale), (int)(control.Top * scale));
                control.Font = new System.Drawing.Font(control.Font.FontFamily, control.Font.Size * (float)scale, control.Font.Style);
            }

            deltaBaseLeft = DeltaLabel.Left;
        }

        //Public method that updates the texts when the language is changed
        public void UpdateTextsCulture()
        {
            if (nsData.NsDataLastReads.Count > 0)
                LastUpdateLabel.Text = nsData.NsDataLastReads[0].TimeDiffLastUpdate;

            if (SettingsOpenLabel != null)
                SettingsOpenLabel.Text = resourceManager.GetString("SettingsOpenLabel");
            
            SetTooltipsTexts();
            SetContextMenuTexts();
        }

        public void SetOpacity()
        {
            this.Opacity = (double)Properties.Settings.Default.Opacity / 100;
        }

        public void SetForceAlwaysInFront()
        {
            topmostKeeper.Enabled = Properties.Settings.Default.ForceAlwaysInFront;
        }

        //Set the form position. If the position is not defined, set the form above the time and date
        private void SetFormPosition()
        {
            string formXPosition = Properties.Settings.Default.FormXPosition;
            string formYPosition = Properties.Settings.Default.FormYPosition;

            if (string.IsNullOrWhiteSpace(formXPosition) || string.IsNullOrWhiteSpace(formYPosition))
            {
                Rectangle? workingArea = Screen.PrimaryScreen?.WorkingArea;

                if (workingArea != null)
                {
                    int xPosition = workingArea.Value.Right - this.Width;
                    int yPosition = workingArea.Value.Bottom - this.Height;
                    this.Location = new Point(xPosition, yPosition);
                }
            }
            else
            {
                this.Location = new Point(int.Parse(formXPosition), int.Parse(formYPosition));
            }
        }

        public void FixPosition()
        {
            //Checking if the Form is off screen
            Screen screen = Screen.FromControl(this);

            //If ForceAlwaysInFrontCheckBox, limit = after taskbar. Else limit = before taskbar
            Rectangle limitArea = Properties.Settings.Default.ForceAlwaysInFront ? screen.Bounds : screen.WorkingArea;

            //Fix of X position
            if (this.Left < limitArea.Left)
            {
                this.Left = limitArea.Left;
            }
            else if (this.Right > limitArea.Right)
            {
                this.Left = limitArea.Right - this.Width;
            }

            //Fix of Y position
            if (this.Top < limitArea.Top)
            {
                this.Top = limitArea.Top;
            }
            else if (this.Bottom > limitArea.Bottom)
            {
                this.Top = limitArea.Bottom - this.Height;
            }
        }

        //Including MouseDown event on all form controls
        private void AttachMouseDownEventToControls(Control control)
        {
            control.MouseDown += (sender, e) =>
            {
                if (sender != null)
                    GlucoseTaskbar_MouseDown(sender, e);
            };

            foreach (Control childControl in control.Controls)
            {
                AttachMouseDownEventToControls(childControl);
            }
        }

        internal AlertManager Alerts => alertManager;

        private void OpenLatestReadsForm()
        {
            if (latestReadsForm is { IsDisposed: false })
            {
                if (latestReadsForm.WindowState == FormWindowState.Minimized)
                    latestReadsForm.WindowState = FormWindowState.Normal;
                latestReadsForm.Activate();
                return;
            }
            latestReadsForm = new LatestReadsForm(nsData);
            latestReadsForm.Show();
        }

        // The drag loop started on mouse down swallows the native double-click, so it is detected here
        private bool IsDoubleClick(Point screenPosition)
        {
            long now = Environment.TickCount64;
            Size area = SystemInformation.DoubleClickSize;
            bool isDouble = now - lastLeftClickTicks <= SystemInformation.DoubleClickTime
                && Math.Abs(screenPosition.X - lastLeftClickPosition.X) <= area.Width
                && Math.Abs(screenPosition.Y - lastLeftClickPosition.Y) <= area.Height;
            lastLeftClickTicks = isDouble ? 0 : now;
            lastLeftClickPosition = screenPosition;
            return isDouble;
        }

        private void GlucoseTaskbar_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && IsDoubleClick(Cursor.Position))
            {
                OpenLatestReadsForm();
                return;
            }

            if (e.Button == MouseButtons.Left && !Properties.Settings.Default.LockPosition) //Move the form
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }

            if (e.Button == MouseButtons.Right)
                ShowContextMenu(sender is Control control ? PointToClient(control.PointToScreen(e.Location)) : e.Location);
        }

        // The menu only closes on an outside click when its window is active, so the widget is activated
        // while the menu is open and the previous app (such as a game) gets focus back when it closes
        private void ShowContextMenu(Point location)
        {
            IntPtr foreground = GetForegroundWindow();
            foregroundBeforeMenu = IsOwnWindow(foreground) ? IntPtr.Zero : foreground;
            SetForegroundWindow(Handle);
            MenuContextMenuStrip.Show(this, location);
        }

        private void MenuContextMenuStrip_Closed(object? sender, ToolStripDropDownClosedEventArgs e)
        {
            IntPtr previous = foregroundBeforeMenu;
            foregroundBeforeMenu = IntPtr.Zero;
            // Deferred so an item that opens a window (Settings, Latest readings, a message box) runs first and keeps the focus
            BeginInvoke(() =>
            {
                if (previous != IntPtr.Zero && IsWindow(previous) && GetForegroundWindow() == Handle)
                    SetForegroundWindow(previous);
            });
        }

        private static bool IsOwnWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
                return false;
            GetWindowThreadProcessId(hwnd, out uint processId);
            return processId == (uint)Environment.ProcessId;
        }

        // A borderless window covering the whole monitor (game, full-screen video): the widget may be hidden behind it
        private static bool IsOtherAppFullScreen()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero || IsOwnWindow(hwnd) || !GetWindowRect(hwnd, out RECT rect))
                return false;
            var className = new System.Text.StringBuilder(64);
            GetClassName(hwnd, className, className.Capacity);
            if (className.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
                return false;
            if ((GetWindowLong(hwnd, GWL_STYLE) & WS_CAPTION) == WS_CAPTION)
                return false;
            Rectangle bounds = Screen.FromHandle(hwnd).Bounds;
            return rect.Left <= bounds.Left && rect.Top <= bounds.Top && rect.Right >= bounds.Right && rect.Bottom >= bounds.Bottom;
        }

        private void GlucoseTaskbar_LocationChanged(object sender, EventArgs e)
        {
            SavePositionTimer.Stop();
            SavePositionTimer.Start();
        }

        //Timer to prevent multiple unnecessary saves
        private void SavePositionTimer_Tick(object sender, EventArgs e)
        {
            SavePositionTimer.Stop();
            Properties.Settings.Default.FormXPosition = this.Location.X.ToString();
            Properties.Settings.Default.FormYPosition = this.Location.Y.ToString();
            Properties.Settings.Default.Save();
            FixPosition();
        }

        private void SetDataFetchInterval()
        {
            if (Properties.Settings.Default.SpeedUpDataFetching && nsData.GlucoseChangingQuickly)
                DataFetchTimer.Interval = 10000;
            else
                DataFetchTimer.Interval = (int)Properties.Settings.Default.DataRefreshInterval * 1000;
        }

        private async void DataFetchTimer_Tick(object sender, EventArgs e)
        {
            await RefreshGlucoseData();
        }

        private void SettingsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenSettingsForm();
        }

        private void LockPositionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.LockPosition = LockPositionToolStripMenuItem.Checked;
            Properties.Settings.Default.Save();
        }

        private void BottomLeftCornerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Screen screen = Screen.FromControl(this);
            int xPosition = screen.WorkingArea.Left;
            int yPosition = screen.WorkingArea.Bottom - this.Height;
            this.Location = new Point(xPosition, yPosition);
        }

        private void CenterScreenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Screen screen = Screen.FromControl(this);
            int xPosition = (screen.WorkingArea.Left + screen.WorkingArea.Right) / 2 - this.Width / 2;
            int yPosition = (screen.WorkingArea.Top + screen.WorkingArea.Bottom) / 2 - this.Height / 2;
            this.Location = new Point(xPosition, yPosition);
        }

        private void BottomRightCornerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Screen screen = Screen.FromControl(this);
            int xPosition = screen.WorkingArea.Right - this.Width;
            int yPosition = screen.WorkingArea.Bottom - this.Height;
            this.Location = new Point(xPosition, yPosition);
        }

        private void SaveCustomPositionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (Properties.Settings.Default.CustomPosition != Point.Empty)
            {
                DialogResult result = MessageBox.Show(resourceManager.GetString("MessageBoxSaveCustomPositionOverwriteMessage"), resourceManager.GetString("MessageBoxTitleWarning"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (result == DialogResult.No)
                    return;
            }
            Properties.Settings.Default.CustomPosition = this.Location;
            Properties.Settings.Default.Save();
        }

        private void RestoreCustomPositionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (Properties.Settings.Default.CustomPosition != Point.Empty)
            {
                this.Location = Properties.Settings.Default.CustomPosition;
            }
            else
            {
                MessageBox.Show(resourceManager.GetString("MessageBoxRestoreCustomPositionErrorMessage"), resourceManager.GetString("MessageBoxTitleError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void RefreshDataToolStripMenuItem_Click(object sender, EventArgs e)
        {
            await RefreshGlucoseData(true);
        }

        private void ExitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            System.Windows.Forms.Application.Exit();
        }

        private void GlucoseTaskbar_ControlAdded(object sender, ControlEventArgs e)
        {
            //ControlPropertiesManager.AdjustWidthFormSize(this);
        }

        private void GlucoseTaskbar_ControlRemoved(object sender, ControlEventArgs e)
        {
            //ControlPropertiesManager.AdjustWidthFormSize(this);
        }
    }
}