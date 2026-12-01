using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PaperClip.Annoyances;

namespace PaperClip
{
    internal sealed class TrayIconManager : IDisposable
    {
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private readonly NotifyIcon _notifyIcon;
        private readonly Icon _customIcon;
        private readonly IntPtr _iconHandle;
        private readonly Dictionary<string, ToolStripMenuItem> _toggleItemsById = new Dictionary<string, ToolStripMenuItem>(StringComparer.OrdinalIgnoreCase);

        private readonly ToolStripMenuItem _freqFastItem;
        private readonly ToolStripMenuItem _freqClassicItem;
        private readonly ToolStripMenuItem _freqChillItem;
        private readonly ToolStripMenuItem _freqRareItem;

        private readonly ToolStripMenuItem _ambientHabitsMenuItem;
        private readonly ToolStripMenuItem _paperBackdropMenuItem;
        private readonly ToolStripMenuItem _muteMenuItem;
        private readonly ToolStripMenuItem _snoringSoundMenuItem;
        private readonly ToolStripMenuItem _launchWithWindowsItem;
        private readonly ToolStripMenuItem _autoUpdateCheckItem;

        private bool _disposed;

        public event EventHandler<string>? TriggerAnnoyanceRequested;
        public event EventHandler? TriggerRandomAnnoyanceRequested;
        public event EventHandler? TriggerRandomAmbientHabitRequested;
        public event EventHandler? WipeGraffitiRequested;
        public event EventHandler<(string ModuleId, bool Enabled)>? AnnoyanceToggled;
        public event EventHandler<(AnnoyanceCategory Category, bool Enabled)>? SetCategoryFeaturesRequested;
        public event EventHandler<bool>? SetAllFeaturesRequested;
        public event EventHandler<double>? FrequencyChanged;
        public event EventHandler<bool>? AmbientHabitsToggled;
        public event EventHandler<bool>? PaperBackdropToggled;
        public event EventHandler<bool>? MuteToggled;
        public event EventHandler<bool>? SnoringSoundToggled;
        public event EventHandler<bool>? LaunchWithWindowsToggled;
        public event EventHandler<bool>? AutoUpdateCheckToggled;
        public event EventHandler? ResetPositionRequested;
        public event EventHandler? CheckForUpdatesRequested;
        public event EventHandler? ExitRequested;

        public TrayIconManager(AppSettings initialSettings, IReadOnlyList<IAnnoyanceModule> modules)
        {
            _customIcon = CreateClippyTrayIcon(out _iconHandle);
            ContextMenuStrip menu = new ContextMenuStrip();

            // Group modules by category while preserving registry order inside each category
            Dictionary<AnnoyanceCategory, List<IAnnoyanceModule>> byCategory = new Dictionary<AnnoyanceCategory, List<IAnnoyanceModule>>();
            for (int i = 0; i < modules.Count; i++)
            {
                IAnnoyanceModule mod = modules[i];
                if (!byCategory.TryGetValue(mod.Category, out List<IAnnoyanceModule>? list))
                {
                    list = new List<IAnnoyanceModule>();
                    byCategory[mod.Category] = list;
                }
                list.Add(mod);
            }

            AnnoyanceCategory[] orderedCategories = (AnnoyanceCategory[])Enum.GetValues(typeof(AnnoyanceCategory));

            // 1. Dynamically populated "Trigger Annoyance Now" with categorized cascading sub-menus
            ToolStripMenuItem triggerRoot = new ToolStripMenuItem("Trigger Annoyance Now");
            ToolStripMenuItem randomAnnoyanceItem = new ToolStripMenuItem("Trigger Random Annoyance");
            randomAnnoyanceItem.Click += (_, _) => TriggerRandomAnnoyanceRequested?.Invoke(this, EventArgs.Empty);
            triggerRoot.DropDownItems.Add(randomAnnoyanceItem);
            triggerRoot.DropDownItems.Add(new ToolStripSeparator());

            for (int c = 0; c < orderedCategories.Length; c++)
            {
                AnnoyanceCategory cat = orderedCategories[c];
                if (!byCategory.TryGetValue(cat, out List<IAnnoyanceModule>? catModules) || catModules.Count == 0)
                {
                    continue;
                }

                ToolStripMenuItem catSubMenu = new ToolStripMenuItem(EscapeMnemonic(AnnoyanceCategoryInfo.GetDisplayName(cat)));
                for (int i = 0; i < catModules.Count; i++)
                {
                    string moduleId = catModules[i].Id;
                    ToolStripMenuItem item = new ToolStripMenuItem(EscapeMnemonic(catModules[i].MenuTitle));
                    item.Click += (_, _) => TriggerAnnoyanceRequested?.Invoke(this, moduleId);
                    catSubMenu.DropDownItems.Add(item);
                }
                triggerRoot.DropDownItems.Add(catSubMenu);
            }
            menu.Items.Add(triggerRoot);

            ToolStripMenuItem randomFidgetItem = new ToolStripMenuItem("Trigger Random Corner Fidget");
            randomFidgetItem.Click += (_, _) => TriggerRandomAmbientHabitRequested?.Invoke(this, EventArgs.Empty);
            menu.Items.Add(randomFidgetItem);

            ToolStripMenuItem wipeItem = new ToolStripMenuItem("Wipe Screen Overlay Clean");
            wipeItem.Click += (_, _) => WipeGraffitiRequested?.Invoke(this, EventArgs.Empty);
            menu.Items.Add(wipeItem);

            menu.Items.Add(new ToolStripSeparator());

            // 2. Dynamically populated "Enabled Annoyances" with categorized cascading sub-menus
            ToolStripMenuItem enabledRoot = new ToolStripMenuItem("Enabled Annoyances");
            for (int c = 0; c < orderedCategories.Length; c++)
            {
                AnnoyanceCategory cat = orderedCategories[c];
                if (!byCategory.TryGetValue(cat, out List<IAnnoyanceModule>? catModules) || catModules.Count == 0)
                {
                    continue;
                }

                ToolStripMenuItem catSubMenu = new ToolStripMenuItem(EscapeMnemonic(AnnoyanceCategoryInfo.GetDisplayName(cat)));
                for (int i = 0; i < catModules.Count; i++)
                {
                    string moduleId = catModules[i].Id;
                    ToolStripMenuItem toggle = new ToolStripMenuItem(EscapeMnemonic(catModules[i].ToggleTitle)) { CheckOnClick = true };
                    toggle.Click += (_, _) => AnnoyanceToggled?.Invoke(this, (moduleId, toggle.Checked));
                    _toggleItemsById[moduleId] = toggle;
                    catSubMenu.DropDownItems.Add(toggle);
                }

                catSubMenu.DropDownItems.Add(new ToolStripSeparator());

                ToolStripMenuItem enableCat = new ToolStripMenuItem("Enable All in Category");
                enableCat.Click += (_, _) => SetCategoryFeaturesRequested?.Invoke(this, (cat, true));
                catSubMenu.DropDownItems.Add(enableCat);

                ToolStripMenuItem disableCat = new ToolStripMenuItem("Disable All in Category");
                disableCat.Click += (_, _) => SetCategoryFeaturesRequested?.Invoke(this, (cat, false));
                catSubMenu.DropDownItems.Add(disableCat);

                enabledRoot.DropDownItems.Add(catSubMenu);
            }

            enabledRoot.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem enableAllItem = new ToolStripMenuItem("Enable All Annoyances");
            enableAllItem.Click += (_, _) => SetAllFeaturesRequested?.Invoke(this, true);
            enabledRoot.DropDownItems.Add(enableAllItem);

            ToolStripMenuItem disableAllItem = new ToolStripMenuItem("Disable All Automatic Annoyances");
            disableAllItem.Click += (_, _) => SetAllFeaturesRequested?.Invoke(this, false);
            enabledRoot.DropDownItems.Add(disableAllItem);

            menu.Items.Add(enabledRoot);

            // 3. Annoyance Frequency submenu
            ToolStripMenuItem freqRoot = new ToolStripMenuItem("Annoyance Frequency");
            _freqFastItem = new ToolStripMenuItem("Relentless (Every 10s)");
            _freqClassicItem = new ToolStripMenuItem("Classic Office 97 (Every 25s)");
            _freqChillItem = new ToolStripMenuItem("Polite-ish (Every 60s)");
            _freqRareItem = new ToolStripMenuItem("Occasional Ambush (Every 3m)");

            _freqFastItem.Click += (_, _) => FrequencyChanged?.Invoke(this, 10.0);
            _freqClassicItem.Click += (_, _) => FrequencyChanged?.Invoke(this, 25.0);
            _freqChillItem.Click += (_, _) => FrequencyChanged?.Invoke(this, 60.0);
            _freqRareItem.Click += (_, _) => FrequencyChanged?.Invoke(this, 180.0);

            freqRoot.DropDownItems.Add(_freqFastItem);
            freqRoot.DropDownItems.Add(_freqClassicItem);
            freqRoot.DropDownItems.Add(_freqChillItem);
            freqRoot.DropDownItems.Add(_freqRareItem);
            menu.Items.Add(freqRoot);

            menu.Items.Add(new ToolStripSeparator());

            // 4. App & Startup Settings
            _ambientHabitsMenuItem = new ToolStripMenuItem("Silent Corner Fidgets") { CheckOnClick = true };
            _ambientHabitsMenuItem.Click += (_, _) => AmbientHabitsToggled?.Invoke(this, _ambientHabitsMenuItem.Checked);
            menu.Items.Add(_ambientHabitsMenuItem);

            _paperBackdropMenuItem = new ToolStripMenuItem("Show Yellow Notepad Sheet") { CheckOnClick = true };
            _paperBackdropMenuItem.Click += (_, _) => PaperBackdropToggled?.Invoke(this, _paperBackdropMenuItem.Checked);
            menu.Items.Add(_paperBackdropMenuItem);

            _muteMenuItem = new ToolStripMenuItem("Mute Sound Effects") { CheckOnClick = true };
            _muteMenuItem.Click += (_, _) => MuteToggled?.Invoke(this, _muteMenuItem.Checked);
            menu.Items.Add(_muteMenuItem);

            _snoringSoundMenuItem = new ToolStripMenuItem("Play Snoring Sound") { CheckOnClick = true };
            _snoringSoundMenuItem.Click += (_, _) => SnoringSoundToggled?.Invoke(this, _snoringSoundMenuItem.Checked);
            menu.Items.Add(_snoringSoundMenuItem);

            _launchWithWindowsItem = new ToolStripMenuItem("Launch with Windows") { CheckOnClick = true };
            _launchWithWindowsItem.Click += (_, _) => LaunchWithWindowsToggled?.Invoke(this, _launchWithWindowsItem.Checked);
            menu.Items.Add(_launchWithWindowsItem);

            _autoUpdateCheckItem = new ToolStripMenuItem("Check for Updates Automatically") { CheckOnClick = true };
            _autoUpdateCheckItem.Click += (_, _) => AutoUpdateCheckToggled?.Invoke(this, _autoUpdateCheckItem.Checked);
            menu.Items.Add(_autoUpdateCheckItem);

            ToolStripMenuItem resetPosItem = new ToolStripMenuItem("Summon Back to Corner");
            resetPosItem.Click += (_, _) => ResetPositionRequested?.Invoke(this, EventArgs.Empty);
            menu.Items.Add(resetPosItem);

            ToolStripMenuItem checkUpdatesItem = new ToolStripMenuItem("Check for Updates");
            checkUpdatesItem.Click += (_, _) => CheckForUpdatesRequested?.Invoke(this, EventArgs.Empty);
            menu.Items.Add(checkUpdatesItem);

            Version currentVersion = UpdateChecker.GetCurrentVersion();
            ToolStripMenuItem versionInfoItem = new ToolStripMenuItem($"PaperClip v{currentVersion}") { Enabled = false };
            menu.Items.Add(versionInfoItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit PaperClip");
            exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
            menu.Items.Add(exitItem);

            SyncFromSettings(initialSettings);

            _notifyIcon = new NotifyIcon
            {
                Icon = _customIcon,
                Text = $"PaperClip Desktop Assistant v{currentVersion}",
                ContextMenuStrip = menu,
                Visible = true
            };

            _notifyIcon.DoubleClick += (_, _) => TriggerAnnoyanceRequested?.Invoke(this, "ClassicBusyTips");
        }

        private static string EscapeMnemonic(string text) => text.Replace("&", "&&");

        public void SyncFromSettings(AppSettings settings)
        {
            foreach (KeyValuePair<string, ToolStripMenuItem> kvp in _toggleItemsById)
            {
                kvp.Value.Checked = settings.IsAnnoyanceEnabled(kvp.Key);
            }

            _freqFastItem.Checked = Math.Abs(settings.CooldownIntervalSeconds - 10.0) < 0.1;
            _freqClassicItem.Checked = Math.Abs(settings.CooldownIntervalSeconds - 25.0) < 0.1;
            _freqChillItem.Checked = Math.Abs(settings.CooldownIntervalSeconds - 60.0) < 0.1;
            _freqRareItem.Checked = Math.Abs(settings.CooldownIntervalSeconds - 180.0) < 0.1;

            _ambientHabitsMenuItem.Checked = settings.EnableAmbientHabits;
            _paperBackdropMenuItem.Checked = settings.ShowPaperBackdrop;
            _muteMenuItem.Checked = settings.IsMuted;
            _snoringSoundMenuItem.Checked = settings.EnableSnoringSound;
            _launchWithWindowsItem.Checked = settings.LaunchWithWindows;
            _autoUpdateCheckItem.Checked = settings.CheckForUpdatesAutomatically;
        }

        private static Icon CreateClippyTrayIcon(out IntPtr hIcon)
        {
            using Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using SolidBrush yellowPad = new SolidBrush(Color.FromArgb(255, 255, 252, 190));
                using Pen padBorder = new Pen(Color.FromArgb(255, 110, 105, 65), 1.5f);
                g.FillRectangle(yellowPad, 3, 4, 25, 25);
                g.DrawRectangle(padBorder, 3, 4, 25, 25);

                using Pen wireDark = new Pen(Color.FromArgb(255, 55, 60, 78), 4.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                using Pen wireSilver = new Pen(Color.FromArgb(255, 195, 202, 222), 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };

                GraphicsPath path = new GraphicsPath();
                path.AddArc(9, 4, 13, 12, 180, 180);
                path.AddLine(22, 10, 22, 22);
                path.AddArc(9, 16, 13, 11, 0, 180);
                path.AddLine(9, 21, 9, 10);

                g.DrawPath(wireDark, path);
                g.DrawPath(wireSilver, path);

                g.FillEllipse(Brushes.White, 6, 9, 9, 9);
                g.DrawEllipse(Pens.Black, 6, 9, 9, 9);
                g.FillEllipse(Brushes.Black, 9, 12, 4, 4);

                g.FillEllipse(Brushes.White, 16, 10, 9, 9);
                g.DrawEllipse(Pens.Black, 16, 10, 9, 9);
                g.FillEllipse(Brushes.Black, 19, 13, 4, 4);
            }

            hIcon = bmp.GetHicon();
            return Icon.FromHandle(hIcon);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _customIcon.Dispose();

            if (_iconHandle != IntPtr.Zero)
            {
                DestroyIcon(_iconHandle);
            }
        }
    }
}
