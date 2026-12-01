using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using PaperClip.AmbientHabits;
using PaperClip.Annoyances;

namespace PaperClip
{
    public sealed partial class MainWindow : Window
    {
        private enum HostPhase
        {
            Idle,
            EntranceBounce,
            TappingScreen,
            RunningModule,
            WipingPaint,
            ShowingPrompt,
            ShowingFollowUpQuip,
            RunningModalPrank
        }

        private readonly SoundEffects _sounds = new SoundEffects();
        private readonly BusyMonitor _busyMonitor = new BusyMonitor();
        private readonly Stopwatch _frameStopwatch = new Stopwatch();
        private readonly Random _rng = new Random();
        private readonly AnnoyanceRegistry _registry = new AnnoyanceRegistry();
        private readonly AmbientHabitRunner _ambientHabitRunner = new AmbientHabitRunner();
        private readonly Dictionary<string, MenuItem> _wpfToggleMenusById = new Dictionary<string, MenuItem>(StringComparer.OrdinalIgnoreCase);

        private AppSettings _settings = new AppSettings();
        private GraffitiOverlayWindow? _graffitiWindow;
        private TrayIconManager? _trayManager;
        private AnnoyanceContext? _context;

        private HostPhase _phase = HostPhase.Idle;
        private double _phaseElapsed;
        private double _promptTimeoutSeconds = 22.0;
        private int _tapStrikeCount;
        private Action? _onTapComplete;
        private IAnnoyanceModule? _activeModule;
        private IAnnoyanceModule? _promptOwnerModule;

        private int _promptRotationIndex;
        private int _interruptionCount;
        private int _consecutiveDismissCount;
        private double _autoWipePaintCountdown = -1.0;
        private bool _overlayAboveClippy;

        // Polite update check state (only opens installer URL in browser if user accepts!)
        private DispatcherTimer? _updateCheckTimer;
        private Version? _availableUpdateVersion;
        private string? _availableUpdateDownloadUrl;
        private Version? _lastPromptedUpdateVersion;
        private bool _activeUpdatePrompt;
        private bool _activeOfflineReleasesPrompt;
        private bool _isManualUpdateCheckInProgress;

        // DPI-exact window drag state
        private bool _isDragging;
        private int _dragStartCursorX;
        private int _dragStartCursorY;
        private double _dragStartWindowLeft;
        private double _dragStartWindowTop;
        private double _lastFrameTimeSeconds;

        // Screen-off / Workstation-locked / Sleep inactivity state
        private IntPtr _displayPowerNotifyHandle;
        private bool _isWorkstationLocked;
        private bool _isDisplayOff;
        private bool _isSystemSuspended;
        private bool IsSystemInactive => _isWorkstationLocked || _isDisplayOff || _isSystemSuspended;

        internal bool IsIdleAndNotDragging => _phase == HostPhase.Idle && !_isDragging;
        internal bool IsRunningModalPrank => _phase == HostPhase.RunningModalPrank;

        public MainWindow()
        {
            InitializeComponent();

            _promptRotationIndex = _rng.Next(100);
            _interruptionCount = _rng.Next(12);

            SpeechBubble.ChoiceSelected += SpeechBubble_ChoiceSelected;
            SpeechBubble.InputSubmitted += SpeechBubble_InputSubmitted;
            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.ApplyOverlayNoActivateStyle(hwnd, clickThrough: false);
            HwndSource? source = HwndSource.FromHwnd(hwnd);
            NativeMethods.AttachNoActivateHook(source);
            source?.AddHook(MainWindowPowerWndProc);
            _displayPowerNotifyHandle = NativeMethods.RegisterDisplayStateNotification(hwnd);
        }

        private IntPtr MainWindowPowerWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (NativeMethods.TryParseDisplayPowerMessage(msg, wParam, lParam, out bool isDisplayOff))
            {
                if (_isDisplayOff != isDisplayOff)
                {
                    _isDisplayOff = isDisplayOff;
                    ApplySystemInactiveState();
                }
            }

            return IntPtr.Zero;
        }

        private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            Dispatcher.BeginInvoke(() =>
            {
                switch (e.Reason)
                {
                    case SessionSwitchReason.SessionLock:
                    case SessionSwitchReason.ConsoleDisconnect:
                    case SessionSwitchReason.RemoteDisconnect:
                        _isWorkstationLocked = true;
                        ApplySystemInactiveState();
                        break;
                    case SessionSwitchReason.SessionUnlock:
                    case SessionSwitchReason.ConsoleConnect:
                    case SessionSwitchReason.RemoteConnect:
                        _isWorkstationLocked = false;
                        ApplySystemInactiveState();
                        break;
                }
            });
        }

        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (e.Mode == PowerModes.Suspend)
                {
                    _isSystemSuspended = true;
                    ApplySystemInactiveState();
                }
                else if (e.Mode == PowerModes.Resume)
                {
                    _isSystemSuspended = false;
                    ApplySystemInactiveState();
                }
            });
        }

        private void ApplySystemInactiveState()
        {
            bool inactive = IsSystemInactive;
            _sounds.IsSystemInactive = inactive;

            if (inactive)
            {
                _sounds.StopAll();
                _ambientHabitRunner.Cancel(ClippyRig);
                StopAllActiveModules();
                _autoWipePaintCountdown = -1.0;
                _graffitiWindow?.Canvas.ClearAllPaint();
                DismissAndReturnIdleInternal();
            }
            else if (_context != null)
            {
                _busyMonitor.ResetCooldown();
                for (int i = 0; i < _registry.All.Count; i++)
                {
                    _registry.All[i].OnSystemResume(_context);
                }
            }
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _settings = AppSettings.Load();
            ApplyLoadedSettingsToRuntime();

            SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;

            SetMainWindowClickThroughInternal(clickThrough: false);
            PositionInBottomRightCorner();

            _graffitiWindow = new GraffitiOverlayWindow();
            _graffitiWindow.Show();

            _context = new AnnoyanceContext(this, ClippyRig, SpeechBubble, _graffitiWindow, _sounds, _busyMonitor, _settings, _rng);

            BuildDynamicWpfContextMenus();

            _trayManager = new TrayIconManager(_settings, _registry.All);
            _trayManager.TriggerAnnoyanceRequested += (_, moduleId) => Dispatcher.Invoke(() => TriggerModuleByIdInternal(moduleId, BusyKind.GeneralBusy, manual: true));
            _trayManager.TriggerRandomAnnoyanceRequested += (_, _) => Dispatcher.Invoke(TriggerRandomAnnoyanceNow);
            _trayManager.TriggerRandomAmbientHabitRequested += (_, _) => Dispatcher.Invoke(TriggerRandomFidgetNow);
            _trayManager.WipeGraffitiRequested += (_, _) => Dispatcher.Invoke(WipeOverlayImmediately);
            _trayManager.AnnoyanceToggled += (_, tuple) => Dispatcher.Invoke(() => SetModuleEnabled(tuple.ModuleId, tuple.Enabled));
            _trayManager.SetCategoryFeaturesRequested += (_, tuple) => Dispatcher.Invoke(() => SetCategoryModulesEnabled(tuple.Category, tuple.Enabled));
            _trayManager.SetAllFeaturesRequested += (_, enableAll) => Dispatcher.Invoke(() => SetAllModulesEnabled(enableAll));
            _trayManager.FrequencyChanged += (_, seconds) => Dispatcher.Invoke(() => ApplyFrequency(seconds));
            _trayManager.AmbientHabitsToggled += (_, enabled) => Dispatcher.Invoke(() => ApplyAmbientHabitsEnabled(enabled));
            _trayManager.MuteToggled += (_, muted) => Dispatcher.Invoke(() => ApplyMute(muted));
            _trayManager.SnoringSoundToggled += (_, enabled) => Dispatcher.Invoke(() => ApplySnoringSound(enabled));
            _trayManager.PaperBackdropToggled += (_, show) => Dispatcher.Invoke(() => ApplyPaperBackdrop(show));
            _trayManager.LaunchWithWindowsToggled += (_, launch) => Dispatcher.Invoke(() => ApplyLaunchWithWindows(launch));
            _trayManager.AutoUpdateCheckToggled += (_, enabled) => Dispatcher.Invoke(() => ApplyAutoUpdateCheck(enabled));
            _trayManager.ResetPositionRequested += (_, _) => Dispatcher.Invoke(PositionInBottomRightCorner);
            _trayManager.CheckForUpdatesRequested += (_, _) => Dispatcher.Invoke(() => _ = CheckForUpdatesManuallyAsync());
            _trayManager.ExitRequested += (_, _) => Dispatcher.Invoke(Close);

            VersionInfoMenu.Header = $"PaperClip v{UpdateChecker.GetCurrentVersion()}";
            SyncMenusFromSettings();

            _updateCheckTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
            _updateCheckTimer.Tick += async (_, _) =>
            {
                if (_updateCheckTimer != null)
                {
                    _updateCheckTimer.Interval = TimeSpan.FromHours(6);
                }
                await RunUpdateCheckAsync();
            };
            _updateCheckTimer.Start();

            _phase = HostPhase.EntranceBounce;
            _phaseElapsed = 0.0;
            _sounds.PlayEntranceBoing();

            _frameStopwatch.Start();
            _lastFrameTimeSeconds = _frameStopwatch.Elapsed.TotalSeconds;
            CompositionTarget.Rendering += CompositionTarget_Rendering;
        }

        private void BuildDynamicWpfContextMenus()
        {
            TriggerAnnoyanceMenu.Items.Clear();
            EnabledAnnoyancesMenu.Items.Clear();
            _wpfToggleMenusById.Clear();

            Dictionary<AnnoyanceCategory, List<IAnnoyanceModule>> byCategory = new Dictionary<AnnoyanceCategory, List<IAnnoyanceModule>>();
            for (int i = 0; i < _registry.All.Count; i++)
            {
                IAnnoyanceModule mod = _registry.All[i];
                if (!byCategory.TryGetValue(mod.Category, out List<IAnnoyanceModule>? list))
                {
                    list = new List<IAnnoyanceModule>();
                    byCategory[mod.Category] = list;
                }
                list.Add(mod);
            }

            AnnoyanceCategory[] orderedCategories = (AnnoyanceCategory[])Enum.GetValues(typeof(AnnoyanceCategory));

            // 1. Categorized "Trigger Annoyance Now" cascading sub-menus + quick random shortcut
            MenuItem randomTriggerItem = new MenuItem { Header = "Trigger Random Annoyance" };
            randomTriggerItem.Click += (_, _) => TriggerRandomAnnoyanceNow();
            TriggerAnnoyanceMenu.Items.Add(randomTriggerItem);
            TriggerAnnoyanceMenu.Items.Add(new Separator());

            for (int c = 0; c < orderedCategories.Length; c++)
            {
                AnnoyanceCategory cat = orderedCategories[c];
                if (!byCategory.TryGetValue(cat, out List<IAnnoyanceModule>? catModules) || catModules.Count == 0)
                {
                    continue;
                }

                string catHeader = EscapeWpfAccessKey(AnnoyanceCategoryInfo.GetDisplayName(cat));
                MenuItem triggerCatMenu = new MenuItem { Header = catHeader };
                MenuItem enabledCatMenu = new MenuItem { Header = catHeader };

                for (int i = 0; i < catModules.Count; i++)
                {
                    IAnnoyanceModule mod = catModules[i];
                    string moduleId = mod.Id;

                    MenuItem triggerItem = new MenuItem { Header = EscapeWpfAccessKey(mod.MenuTitle) };
                    triggerItem.Click += (_, _) => TriggerModuleByIdInternal(moduleId, BusyKind.GeneralBusy, manual: true);
                    triggerCatMenu.Items.Add(triggerItem);

                    MenuItem toggleItem = new MenuItem { Header = EscapeWpfAccessKey(mod.ToggleTitle), IsCheckable = true };
                    toggleItem.Click += (_, _) => SetModuleEnabled(moduleId, toggleItem.IsChecked);
                    _wpfToggleMenusById[moduleId] = toggleItem;
                    enabledCatMenu.Items.Add(toggleItem);
                }

                enabledCatMenu.Items.Add(new Separator());

                MenuItem enableCat = new MenuItem { Header = "Enable All in Category" };
                enableCat.Click += (_, _) => SetCategoryModulesEnabled(cat, true);
                enabledCatMenu.Items.Add(enableCat);

                MenuItem disableCat = new MenuItem { Header = "Disable All in Category" };
                disableCat.Click += (_, _) => SetCategoryModulesEnabled(cat, false);
                enabledCatMenu.Items.Add(disableCat);

                TriggerAnnoyanceMenu.Items.Add(triggerCatMenu);
                EnabledAnnoyancesMenu.Items.Add(enabledCatMenu);
            }

            EnabledAnnoyancesMenu.Items.Add(new Separator());

            MenuItem enableAll = new MenuItem { Header = "Enable All Annoyances" };
            enableAll.Click += (_, _) => SetAllModulesEnabled(true);
            EnabledAnnoyancesMenu.Items.Add(enableAll);

            MenuItem disableAll = new MenuItem { Header = "Disable All Automatic Annoyances" };
            disableAll.Click += (_, _) => SetAllModulesEnabled(false);
            EnabledAnnoyancesMenu.Items.Add(disableAll);
        }

        private static string EscapeWpfAccessKey(string text) => text.Replace("_", "__");

        private void ApplyLoadedSettingsToRuntime()
        {
            _busyMonitor.CooldownIntervalSeconds = _settings.CooldownIntervalSeconds;
            ClippyRig.ShowPaperBackdrop = _settings.ShowPaperBackdrop;
            _sounds.IsMuted = _settings.IsMuted;
        }

        private void SyncMenusFromSettings()
        {
            foreach (KeyValuePair<string, MenuItem> kvp in _wpfToggleMenusById)
            {
                kvp.Value.IsChecked = _settings.IsAnnoyanceEnabled(kvp.Key);
            }

            FreqFastMenu.IsChecked = Math.Abs(_settings.CooldownIntervalSeconds - 10.0) < 0.1;
            FreqClassicMenu.IsChecked = Math.Abs(_settings.CooldownIntervalSeconds - 25.0) < 0.1;
            FreqChillMenu.IsChecked = Math.Abs(_settings.CooldownIntervalSeconds - 60.0) < 0.1;
            FreqRareMenu.IsChecked = Math.Abs(_settings.CooldownIntervalSeconds - 180.0) < 0.1;

            EnableAmbientHabitsMenu.IsChecked = _settings.EnableAmbientHabits;
            PaperSheetMenu.IsChecked = _settings.ShowPaperBackdrop;
            MuteMenu.IsChecked = _settings.IsMuted;
            SnoringSoundMenu.IsChecked = _settings.EnableSnoringSound;
            LaunchWithWindowsMenu.IsChecked = _settings.LaunchWithWindows;
            AutoUpdateCheckMenu.IsChecked = _settings.CheckForUpdatesAutomatically;

            _trayManager?.SyncFromSettings(_settings);
        }

        private void MainWindow_Closed(object? sender, EventArgs e)
        {
            CompositionTarget.Rendering -= CompositionTarget_Rendering;
            SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;
            SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
            if (_displayPowerNotifyHandle != IntPtr.Zero)
            {
                NativeMethods.UnregisterPowerSettingNotification(_displayPowerNotifyHandle);
                _displayPowerNotifyHandle = IntPtr.Zero;
            }
            StopAllActiveModules();
            _updateCheckTimer?.Stop();
            _graffitiWindow?.Close();
            _trayManager?.Dispose();
            _sounds.Dispose();
        }

        private void StopAllActiveModules()
        {
            if (_context == null) return;
            for (int i = 0; i < _registry.All.Count; i++)
            {
                _registry.All[i].Stop(_context);
            }
            _activeModule = null;
            _promptOwnerModule = null;
        }

        private void PositionInBottomRightCorner()
        {
            Rect workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width - 20.0;
            Top = workArea.Bottom - Height - 8.0;
        }

        internal void EnsureBubbleOnScreenInternal()
        {
            if (Top < 8.0) Top = 8.0;
        }

        internal void SetMainWindowClickThroughInternal(bool clickThrough)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.AllowMainWindowActivation = false;
            NativeMethods.ApplyOverlayNoActivateStyle(hwnd, clickThrough, allowActivate: false);
        }

        internal void SetMainWindowActivatableInternal(bool allowActivate)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.AllowMainWindowActivation = allowActivate;
            NativeMethods.ApplyOverlayNoActivateStyle(hwnd, clickThrough: false, allowActivate: allowActivate);
        }

        internal void MoveMainWindowAtomically(double leftDip, double topDip)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                Left = leftDip;
                Top = topDip;
                return;
            }

            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            double sx = dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0;
            double sy = dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0;
            NativeMethods.MoveWindowPosition(hwnd, (int)Math.Round(leftDip * sx), (int)Math.Round(topDip * sy));
        }

        internal void ResetClippyPropsInternal()
        {
            _ambientHabitRunner.Cancel(ClippyRig);
            ClippyRig.CustomPropDrawer = null;
            ClippyRig.CustomBodyMorphDrawer = null;
            ClippyRig.IsSparkingMalfunction = false;
            ClippyRig.RightEyeForceCloseAmount = 0.0;
            ClippyRig.TerminatorRedEye = false;
            ClippyRig.SetTapPose(1.0, 0.0, 0.0);
            SetMainWindowClickThroughInternal(clickThrough: false);
        }

        internal void StartScreenTapThenInternal(IAnnoyanceModule? owner, Action onTapFinished)
        {
            if (_phase == HostPhase.RunningModalPrank) return;

            if (_activeModule != null && _activeModule != owner && _context != null)
            {
                _activeModule.Stop(_context);
                _activeModule = null;
            }

            ResetClippyPropsInternal();
            ClippyRig.IsSleeping = false;
            ClippyRig.SetBouncePose(0.0, 1.0);
            SpeechBubble.HideBubble();
            _activeUpdatePrompt = false;
            _promptOwnerModule = owner;
            _onTapComplete = onTapFinished;
            _tapStrikeCount = 0;
            _phase = HostPhase.TappingScreen;
            _phaseElapsed = 0.0;
            ClippyRig.Expression = ClippyExpression.ImpatientTap;
        }

        internal void EnterPromptWaitingInternal(IAnnoyanceModule owner, double timeoutSeconds)
        {
            _activeModule = null;
            _promptOwnerModule = owner;
            _promptTimeoutSeconds = timeoutSeconds;
            _phase = HostPhase.ShowingPrompt;
            _phaseElapsed = 0.0;
        }

        internal void EnterModalPrankInternal(IAnnoyanceModule owner)
        {
            _activeModule = owner;
            _promptOwnerModule = null;
            _phase = HostPhase.RunningModalPrank;
            _phaseElapsed = 0.0;
        }

        internal void ShowFollowUpQuipInternal(string text, string buttonLabel, double autoWipePaintSeconds)
        {
            EnsureBubbleOnScreenInternal();
            _activeModule = null;
            _promptOwnerModule = null;
            _sounds.PlayBubblePop();
            SpeechBubble.ShowQuip(text, buttonLabel);
            if (autoWipePaintSeconds > 0.0)
            {
                _autoWipePaintCountdown = autoWipePaintSeconds;
            }
            _phase = HostPhase.ShowingFollowUpQuip;
            _phaseElapsed = 0.0;
            _busyMonitor.ResetCooldown();
        }

        internal void ScheduleAutoWipePaintInternal(double seconds) => _autoWipePaintCountdown = seconds;

        internal void DismissAndReturnIdleInternal()
        {
            SetMainWindowActivatableInternal(false);
            _activeUpdatePrompt = false;
            _activeOfflineReleasesPrompt = false;
            _onTapComplete = null;
            _activeModule = null;
            _promptOwnerModule = null;
            ResetClippyPropsInternal();
            ClippyRig.IsSleeping = false;
            SpeechBubble.HideBubble();
            ClippyRig.SetBouncePose(0.0, 1.0);
            ClippyRig.Expression = ClippyExpression.Neutral;
            _phase = HostPhase.Idle;
            _phaseElapsed = 0.0;
            _busyMonitor.ResetCooldown();
        }

        internal int NextRotationIndexInternal() => _promptRotationIndex++;
        internal void ResetDismissalStreakInternal() => _consecutiveDismissCount = 0;

        internal bool RecordDismissalAndCheckInternsInternal()
        {
            if (!_settings.IsAnnoyanceEnabled("ClippyInterns"))
            {
                return false;
            }

            _consecutiveDismissCount++;
            if (_consecutiveDismissCount >= 3)
            {
                _consecutiveDismissCount = 0;
                TriggerModuleByIdInternal("ClippyInterns", BusyKind.GeneralBusy, manual: false, reason: "DismissalStreak");
                return true;
            }
            return false;
        }

        internal bool TriggerModuleByIdInternal(string moduleId, BusyKind kind, bool manual, string? reason = null)
        {
            if (_context == null || _phase == HostPhase.RunningModalPrank) return false;
            IAnnoyanceModule? module = _registry.FindById(moduleId);
            if (module == null) return false;

            if (manual)
            {
                // Manual trigger starts from a spotless canvas & silence without touching inactive modules!
                if (_activeModule != null)
                {
                    _activeModule.Stop(_context);
                    _activeModule = null;
                }
                _promptOwnerModule = null;
                _sounds.StopAll();
                _autoWipePaintCountdown = -1.0;
                _graffitiWindow?.Canvas.ClearAllPaint();
                ResetClippyPropsInternal();
                ClippyRig.IsSleeping = false;
                ClippyRig.SetBouncePose(0.0, 1.0);
                SpeechBubble.HideBubble();
                if (Visibility != Visibility.Visible)
                {
                    Visibility = Visibility.Visible;
                }
                ClampClippyInsideVisibleMonitors();
            }
            else if (_activeModule != null && _activeModule != module)
            {
                _activeModule.Stop(_context);
                _activeModule = null;
            }

            _ambientHabitRunner.Cancel(ClippyRig);
            _promptOwnerModule = null;
            _activeUpdatePrompt = false;
            bool tookControl = module.Start(_context, new AnnoyanceTriggerArgs(kind, manual, reason));
            if (tookControl)
            {
                _activeModule = module;
                _phase = HostPhase.RunningModule;
                _phaseElapsed = 0.0;
            }
            SyncOverlayZOrderInternal(force: true);
            return true;
        }

        private double _zOrderRecheckTimer;

        private void ClampClippyInsideVisibleMonitors()
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            double sx = dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0;
            double sy = dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0;
            int centerPxX = (int)Math.Round((Left + Width * 0.5) * sx);
            int centerPxY = (int)Math.Round((Top + Height * 0.5) * sy);

            foreach (System.Windows.Forms.Screen scr in System.Windows.Forms.Screen.AllScreens)
            {
                if (scr.Bounds.Contains(centerPxX, centerPxY))
                {
                    return; // Clippy is parked cleanly inside a visible monitor — leave him right where he is!
                }
            }

            PositionInBottomRightCorner();
        }

        internal void SyncOverlayZOrderInternal(bool force = false, bool explicitOverlayAbove = false)
        {
            if (_graffitiWindow == null) return;

            bool bubbleVisible = SpeechBubble.Visibility == Visibility.Visible;
            bool wantsAbove = !bubbleVisible && (explicitOverlayAbove || _graffitiWindow.Canvas.WantsAboveClippy);

            if (force || wantsAbove != _overlayAboveClippy)
            {
                _overlayAboveClippy = wantsAbove;
                _zOrderRecheckTimer = 0.0;
                NativeMethods.EnsureTopmostOrder(
                    new WindowInteropHelper(_graffitiWindow).Handle,
                    new WindowInteropHelper(this).Handle,
                    wantsAbove);
            }
        }

        private void CompositionTarget_Rendering(object? sender, EventArgs e)
        {
            double now = _frameStopwatch.Elapsed.TotalSeconds;
            double dt = now - _lastFrameTimeSeconds;
            _lastFrameTimeSeconds = now;

            if (IsSystemInactive || dt <= 0.0) return;
            if (dt > 0.05) dt = 0.05;

            if (_graffitiWindow != null && _graffitiWindow.Canvas.HasAnyOverlayActivity)
            {
                _graffitiWindow.Canvas.StepOverlayAnimations(dt);

                if (_graffitiWindow.Canvas.HasAnyPaint &&
                    _autoWipePaintCountdown > 0.0 &&
                    _phase != HostPhase.RunningModule &&
                    _phase != HostPhase.WipingPaint)
                {
                    _autoWipePaintCountdown -= dt;
                    if (_autoWipePaintCountdown <= 0.0)
                    {
                        StartSqueegeeWipeSequence();
                    }
                }
            }

            bool hasCursor = NativeMethods.TryGetCursorPosition(out int cursorX, out int cursorY);
            if (hasCursor && _graffitiWindow != null && _graffitiWindow.Canvas.WantsCursorTracking)
            {
                Point cursorOverlayPt = _graffitiWindow.Canvas.PointFromScreen(new Point(cursorX, cursorY));
                _graffitiWindow.Canvas.UpdateRealCursorOverlayPoint(cursorOverlayPt);
            }

            bool busySequenceActive = _phase != HostPhase.Idle || _isDragging;
            bool shouldInterrupt = _busyMonitor.UpdateAndCheckShouldInterrupt(dt, cursorX, cursorY, hasCursor, busySequenceActive, out BusyKind kind);

            // Passive background watchers owned by individual modules (clipboard sequence, 5m Solitaire, 22s AFK nap)
            if (_context != null)
            {
                for (int i = 0; i < _registry.All.Count; i++)
                {
                    _registry.All[i].OnBackgroundTick(dt, _context);
                }
            }

            if (_settings.CheckForUpdatesAutomatically &&
                _availableUpdateVersion != null &&
                _availableUpdateVersion != _lastPromptedUpdateVersion &&
                _phase == HostPhase.Idle &&
                !_isDragging)
            {
                _lastPromptedUpdateVersion = _availableUpdateVersion;
                StartScreenTapThenInternal(null, ShowUpdateAvailableBubble);
            }
            else if (shouldInterrupt && _phase == HostPhase.Idle)
            {
                if (_settings.AnyAutoAnnoyanceEnabled(_registry.AutoRotationIds))
                {
                    TriggerNextEnabledAutoAnnoyance(kind);
                }
                else
                {
                    _busyMonitor.ResetCooldown();
                }
            }

            StepHostStateMachine(dt);

            if (_graffitiWindow != null)
            {
                bool hasOverlay = _graffitiWindow.Canvas.HasAnyOverlayActivity;
                bool periodicSync = false;
                if (hasOverlay)
                {
                    _zOrderRecheckTimer += dt;
                    if (_zOrderRecheckTimer >= 0.35)
                    {
                        _zOrderRecheckTimer = 0.0;
                        periodicSync = true;
                    }
                }
                SyncOverlayZOrderInternal(force: periodicSync);
            }

            if (_phase == HostPhase.Idle && !_isDragging)
            {
                ClippyRig.Expression = _busyMonitor.IsCursorMovingFast ? ClippyExpression.Curious : ClippyExpression.Neutral;
            }

            bool canRunAmbient = _phase == HostPhase.Idle && !_isDragging && !ClippyRig.IsSleeping;
            _ambientHabitRunner.Step(dt, canRunAmbient, _settings.EnableAmbientHabits, ClippyRig);

            ClippyRig.StepSimulation(dt, new Point(cursorX, cursorY), hasCursor);
        }

        private void TriggerNextEnabledAutoAnnoyance(BusyKind kind)
        {
            List<string> enabledPool = new List<string>(_registry.AutoRotationIds.Count);
            for (int i = 0; i < _registry.AutoRotationIds.Count; i++)
            {
                string id = _registry.AutoRotationIds[i];
                if (_settings.IsAnnoyanceEnabled(id))
                {
                    enabledPool.Add(id);
                }
            }

            if (enabledPool.Count == 0) return;

            string chosenId = enabledPool[_interruptionCount % enabledPool.Count];
            _interruptionCount++;
            TriggerModuleByIdInternal(chosenId, kind, manual: false);
        }

        private void StepHostStateMachine(double dt)
        {
            _phaseElapsed += dt;

            switch (_phase)
            {
                case HostPhase.Idle:
                case HostPhase.RunningModalPrank:
                    break;

                case HostPhase.EntranceBounce:
                {
                    const double duration = 0.72;
                    double p = Math.Min(1.0, _phaseElapsed / duration);
                    double decay = Math.Exp(-p * 4.2);
                    ClippyRig.SetBouncePose(-Math.Abs(Math.Sin(p * Math.PI * 2.5)) * 28.0 * decay, 1.0 + Math.Cos(p * Math.PI * 5.0) * 0.14 * decay);
                    if (p >= 1.0)
                    {
                        ClippyRig.SetBouncePose(0.0, 1.0);
                        _phase = HostPhase.Idle;
                        _phaseElapsed = 0.0;
                    }
                    break;
                }

                case HostPhase.TappingScreen:
                {
                    double lean, armExt, strike = 0.0;
                    if (_phaseElapsed < 0.22)
                    {
                        double p = OverlayDrawUtil.SmoothStep(_phaseElapsed / 0.22);
                        lean = 1.0 + 0.17 * p;
                        armExt = p;
                    }
                    else if (_phaseElapsed < 1.04)
                    {
                        lean = 1.17;
                        armExt = 1.0;
                        double[] tapTimes = { 0.28, 0.58, 0.88 };
                        for (int i = 0; i < tapTimes.Length; i++)
                        {
                            double dist = _phaseElapsed - tapTimes[i];
                            if (_tapStrikeCount == i && dist >= 0.0)
                            {
                                _tapStrikeCount = i + 1;
                                ClippyRig.TriggerGlassKnockRipple();
                                _sounds.PlayGlassTap();
                            }
                            if (dist >= -0.05 && dist <= 0.11)
                            {
                                strike = Math.Max(strike, 1.0 - Math.Abs(dist) / 0.11);
                            }
                        }
                    }
                    else if (_phaseElapsed < 1.24)
                    {
                        double p = OverlayDrawUtil.SmoothStep((_phaseElapsed - 1.04) / 0.20);
                        lean = 1.17 - 0.14 * p;
                        armExt = 1.0 - p;
                    }
                    else
                    {
                        ClippyRig.SetTapPose(1.03, 0.0, 0.0);
                        Action? callback = _onTapComplete;
                        _onTapComplete = null;
                        callback?.Invoke();
                        break;
                    }

                    ClippyRig.SetTapPose(lean, armExt, strike);
                    break;
                }

                case HostPhase.RunningModule:
                {
                    if (_activeModule == null || _context == null)
                    {
                        DismissAndReturnIdleInternal();
                        break;
                    }

                    bool stillRunning = _activeModule.Step(dt, _context);
                    if (!stillRunning && _phase == HostPhase.RunningModule)
                    {
                        _activeModule = null;
                        _phase = HostPhase.Idle;
                        _phaseElapsed = 0.0;
                    }
                    break;
                }

                case HostPhase.WipingPaint:
                {
                    const double wipeDuration = 0.72;
                    double p = Math.Min(1.0, _phaseElapsed / wipeDuration);
                    _graffitiWindow?.Canvas.SetSqueegeeWipeProgress(OverlayDrawUtil.SmoothStep(p));
                    if (p >= 1.0)
                    {
                        _graffitiWindow?.Canvas.ClearPaintEffectsOnly();
                        DismissAndReturnIdleInternal();
                    }
                    break;
                }

                case HostPhase.ShowingPrompt:
                {
                    if (_phaseElapsed >= _promptTimeoutSeconds)
                    {
                        DismissAndReturnIdleInternal();
                    }
                    break;
                }

                case HostPhase.ShowingFollowUpQuip:
                {
                    ClippyRig.SetBouncePose(0.0, 1.0);
                    if (_phaseElapsed >= 6.0)
                    {
                        DismissAndReturnIdleInternal();
                    }
                    break;
                }
            }
        }

        private void StartSqueegeeWipeSequence()
        {
            if (_graffitiWindow == null || !_graffitiWindow.Canvas.HasAnyPaint) return;

            _autoWipePaintCountdown = -1.0;
            EnsureBubbleOnScreenInternal();
            ClippyRig.Expression = ClippyExpression.Surprised;
            _sounds.PlayBubblePop();
            SpeechBubble.ShowQuip("Uh oh, footsteps!! Better squeegee the glass before IT sees my artwork!", showButton: false);
            _phase = HostPhase.WipingPaint;
            _phaseElapsed = 0.0;
        }

        private void WipeOverlayImmediately()
        {
            _autoWipePaintCountdown = -1.0;
            _graffitiWindow?.Canvas.ClearAllPaint();
            if (_activeModule != null && _context != null)
            {
                _activeModule.Stop(_context);
                _activeModule = null;
            }
            DismissAndReturnIdleInternal();
        }

        private async Task RunUpdateCheckAsync()
        {
            if (!_settings.CheckForUpdatesAutomatically)
            {
                return;
            }

            UpdateCheckResult result = await UpdateChecker.CheckReleaseAsync();
            if (result.Status == UpdateCheckStatus.UpdateAvailable &&
                result.LatestVersion != null &&
                _settings.CheckForUpdatesAutomatically)
            {
                _availableUpdateVersion = result.LatestVersion;
                _availableUpdateDownloadUrl = result.DownloadUrl;
            }
        }

        private async Task CheckForUpdatesManuallyAsync()
        {
            if (_isManualUpdateCheckInProgress || _phase == HostPhase.RunningModalPrank)
            {
                return;
            }

            _isManualUpdateCheckInProgress = true;
            try
            {
                if (_activeModule != null && _context != null)
                {
                    _activeModule.Stop(_context);
                    _activeModule = null;
                }

                _promptOwnerModule = null;
                _activeUpdatePrompt = false;
                _activeOfflineReleasesPrompt = false;
                _ambientHabitRunner.Cancel(ClippyRig);
                _sounds.StopAll();
                ResetClippyPropsInternal();
                ClippyRig.IsSleeping = false;
                ClippyRig.SetBouncePose(0.0, 1.0);
                if (Visibility != Visibility.Visible)
                {
                    Visibility = Visibility.Visible;
                }
                ClampClippyInsideVisibleMonitors();
                EnsureBubbleOnScreenInternal();

                ClippyRig.Expression = ClippyExpression.Curious;
                _sounds.PlayBubblePop();
                SpeechBubble.ShowQuip(
                    "Checking GitHub to see if there's a newer version of PaperClip...",
                    showButton: false);
                _phase = HostPhase.ShowingPrompt;
                _promptTimeoutSeconds = 12.0;
                _phaseElapsed = 0.0;

                UpdateCheckResult result = await UpdateChecker.CheckReleaseAsync();

                if (_phase == HostPhase.RunningModalPrank)
                {
                    return;
                }

                if (result.Status == UpdateCheckStatus.UpdateAvailable && result.LatestVersion != null)
                {
                    _availableUpdateVersion = result.LatestVersion;
                    _availableUpdateDownloadUrl = result.DownloadUrl;
                    _lastPromptedUpdateVersion = result.LatestVersion;
                    ShowUpdateAvailableBubble();
                }
                else if (result.Status == UpdateCheckStatus.UpToDate)
                {
                    _availableUpdateVersion = null;
                    ClippyRig.Expression = ClippyExpression.EagerHelpful;
                    ShowFollowUpQuipInternal(
                        $"You're already up to date! (Running PaperClip v{result.CurrentVersion})",
                        "Awesome",
                        -1.0);
                }
                else
                {
                    EnsureBubbleOnScreenInternal();
                    _activeOfflineReleasesPrompt = true;
                    ClippyRig.Expression = ClippyExpression.Skeptical;
                    _sounds.PlayBubblePop();
                    SpeechBubble.ShowPrompt(
                        "Hmm, I couldn't reach GitHub right now to check the latest version!",
                        "Would you like to open the GitHub Releases page in your browser instead?",
                        "Yes, open GitHub Releases",
                        "No thanks",
                        "Cancel",
                        showCancelButton: false);
                    _promptTimeoutSeconds = 20.0;
                    _phase = HostPhase.ShowingPrompt;
                    _phaseElapsed = 0.0;
                }
            }
            finally
            {
                _isManualUpdateCheckInProgress = false;
            }
        }

        private void ShowUpdateAvailableBubble()
        {
            EnsureBubbleOnScreenInternal();
            _activeUpdatePrompt = true;
            _activeOfflineReleasesPrompt = false;
            Version current = UpdateChecker.GetCurrentVersion();
            Version latest = _availableUpdateVersion ?? current;

            ClippyRig.Expression = ClippyExpression.EagerHelpful;
            _sounds.PlayBubblePop();
            SpeechBubble.ShowPrompt(
                $"Ooh, shiny new update!! PaperClip v{latest} is available (you're running v{current}) — packed with fresh annoyances!",
                "Would you like to download the latest installer now?",
                "Yes, download the latest version",
                "Not right now, maybe later",
                "Cancel",
                showCancelButton: true);
            _promptTimeoutSeconds = 22.0;
            _phase = HostPhase.ShowingPrompt;
            _phaseElapsed = 0.0;
        }

        private void SpeechBubble_ChoiceSelected(object? sender, BubbleResponseChoice choice)
        {
            ClippyRig.SetTapPose(1.0, 0.0, 0.0);

            if (_activeUpdatePrompt)
            {
                _activeUpdatePrompt = false;
                if (choice == BubbleResponseChoice.AcceptHelp)
                {
                    UpdateChecker.OpenDownloadInBrowser(_availableUpdateDownloadUrl);
                    ClippyRig.Expression = ClippyExpression.EagerHelpful;
                    ShowFollowUpQuipInternal(
                        "Downloading the latest PaperClipSetup.exe in your browser now! Just run it whenever you're ready to upgrade!",
                        "Awesome",
                        -1.0);
                    return;
                }
                DismissAndReturnIdleInternal();
                return;
            }

            if (_activeOfflineReleasesPrompt)
            {
                _activeOfflineReleasesPrompt = false;
                if (choice == BubbleResponseChoice.AcceptHelp)
                {
                    UpdateChecker.OpenDownloadInBrowser(UpdateChecker.ReleasesPageUrl);
                }
                DismissAndReturnIdleInternal();
                return;
            }

            if (_context != null)
            {
                IAnnoyanceModule? handler = _promptOwnerModule ?? _activeModule;
                if (handler != null && handler.OnBubbleChoice(choice, _context))
                {
                    return;
                }
            }

            DismissAndReturnIdleInternal();
        }

        private void SpeechBubble_InputSubmitted(object? sender, string userInput)
        {
            if (_context != null && _promptOwnerModule != null && _promptOwnerModule.OnBubbleInputSubmitted(userInput, _context))
            {
                _activeModule = _promptOwnerModule;
                _promptOwnerModule = null;
                _phase = HostPhase.RunningModule;
                _phaseElapsed = 0.0;
                return;
            }

            DismissAndReturnIdleInternal();
        }

        private void ClippyRig_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_activeModule != null && _context != null)
            {
                if (_activeModule.OnClippyLeftClick(_context))
                {
                    e.Handled = true;
                    return;
                }

                if (!_activeModule.AllowDragWhileActive)
                {
                    return;
                }
            }

            if (e.ClickCount == 2)
            {
                _isDragging = false;
                ClippyRig.ReleaseMouseCapture();
                if (_settings.AnyAutoAnnoyanceEnabled(_registry.AutoRotationIds))
                {
                    TriggerNextEnabledAutoAnnoyance(BusyKind.GeneralBusy);
                }
                else
                {
                    TriggerModuleByIdInternal("ClassicBusyTips", BusyKind.GeneralBusy, manual: true);
                }
                e.Handled = true;
                return;
            }

            if (NativeMethods.TryGetCursorPosition(out int cx, out int cy))
            {
                _ambientHabitRunner.Cancel(ClippyRig);
                _isDragging = true;
                _dragStartCursorX = cx;
                _dragStartCursorY = cy;
                _dragStartWindowLeft = Left;
                _dragStartWindowTop = Top;
                ClippyRig.Expression = ClippyExpression.Surprised;
                ClippyRig.CaptureMouse();
                e.Handled = true;
            }
        }

        private void ClippyRig_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging || e.LeftButton != MouseButtonState.Pressed) return;

            if (NativeMethods.TryGetCursorPosition(out int cx, out int cy))
            {
                DpiScale dpi = VisualTreeHelper.GetDpi(this);
                double scaleX = dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0;
                double scaleY = dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0;

                double newLeft = _dragStartWindowLeft + (cx - _dragStartCursorX) / scaleX;
                double newTop = _dragStartWindowTop + (cy - _dragStartCursorY) / scaleY;
                Vector frameDelta = new Vector(newLeft - Left, newTop - Top);
                Left = newLeft;
                Top = newTop;
                ClippyRig.ApplyDragImpulse(frameDelta);
            }
        }

        private void ClippyRig_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                ClippyRig.ReleaseMouseCapture();
                if (_phase == HostPhase.Idle) ClippyRig.Expression = ClippyExpression.Neutral;
                SyncOverlayZOrderInternal(force: true);
                e.Handled = true;
            }
        }

        private void SetModuleEnabled(string moduleId, bool enabled)
        {
            _settings.SetAnnoyanceEnabled(moduleId, enabled);
            if (!enabled && _activeModule != null && string.Equals(_activeModule.Id, moduleId, StringComparison.OrdinalIgnoreCase) && _context != null)
            {
                _activeModule.Stop(_context);
                DismissAndReturnIdleInternal();
            }
            _settings.Save();
            SyncMenusFromSettings();
        }

        private void SetCategoryModulesEnabled(AnnoyanceCategory category, bool enabled)
        {
            for (int i = 0; i < _registry.All.Count; i++)
            {
                IAnnoyanceModule mod = _registry.All[i];
                if (mod.Category == category)
                {
                    _settings.SetAnnoyanceEnabled(mod.Id, enabled);
                }
            }

            if (!enabled && _activeModule != null && _activeModule.Category == category && _context != null)
            {
                _activeModule.Stop(_context);
                DismissAndReturnIdleInternal();
            }

            _settings.Save();
            SyncMenusFromSettings();
        }

        private void SetAllModulesEnabled(bool enabled)
        {
            _settings.SetAllAnnoyancesEnabled(_registry.AllIds, enabled);
            if (!enabled && _activeModule != null && _context != null)
            {
                _activeModule.Stop(_context);
                DismissAndReturnIdleInternal();
            }
            _settings.Save();
            SyncMenusFromSettings();
        }

        private void TriggerRandomAnnoyanceNow()
        {
            if (_registry.All.Count == 0 || _phase == HostPhase.RunningModalPrank)
            {
                return;
            }

            string chosenId = _registry.All[_rng.Next(_registry.All.Count)].Id;
            if (_activeModule != null && string.Equals(chosenId, _activeModule.Id, StringComparison.OrdinalIgnoreCase) && _registry.All.Count > 1)
            {
                int idx = (_rng.Next(_registry.All.Count - 1) + 1) % _registry.All.Count;
                chosenId = _registry.All[idx].Id;
            }

            TriggerModuleByIdInternal(chosenId, BusyKind.GeneralBusy, manual: true);
        }

        private void TriggerRandomFidgetMenuItem_Click(object sender, RoutedEventArgs e) => TriggerRandomFidgetNow();

        private void TriggerRandomFidgetNow()
        {
            if (_phase == HostPhase.RunningModalPrank)
            {
                return;
            }

            if (_phase != HostPhase.Idle)
            {
                StopAllActiveModules();
                DismissAndReturnIdleInternal();
            }

            _ambientHabitRunner.TriggerRandomNow(ClippyRig);
        }

        private void EnableAmbientHabitsMenu_Click(object sender, RoutedEventArgs e) => ApplyAmbientHabitsEnabled(EnableAmbientHabitsMenu.IsChecked);

        private void ApplyAmbientHabitsEnabled(bool enabled)
        {
            _settings.EnableAmbientHabits = enabled;
            if (!enabled)
            {
                _ambientHabitRunner.Cancel(ClippyRig);
            }
            _settings.Save();
            SyncMenusFromSettings();
        }

        private void WipeGraffitiMenuItem_Click(object sender, RoutedEventArgs e) => WipeOverlayImmediately();
        private void FreqFastMenu_Click(object sender, RoutedEventArgs e) => ApplyFrequency(10.0);
        private void FreqClassicMenu_Click(object sender, RoutedEventArgs e) => ApplyFrequency(25.0);
        private void FreqChillMenu_Click(object sender, RoutedEventArgs e) => ApplyFrequency(60.0);
        private void FreqRareMenu_Click(object sender, RoutedEventArgs e) => ApplyFrequency(180.0);

        private void ApplyFrequency(double seconds)
        {
            _settings.CooldownIntervalSeconds = seconds;
            _busyMonitor.CooldownIntervalSeconds = seconds;
            _busyMonitor.ResetCooldown();
            _settings.Save();
            SyncMenusFromSettings();
        }

        private void PaperSheetMenu_Click(object sender, RoutedEventArgs e) => ApplyPaperBackdrop(PaperSheetMenu.IsChecked);

        private void ApplyPaperBackdrop(bool show)
        {
            _settings.ShowPaperBackdrop = show;
            ClippyRig.ShowPaperBackdrop = show;
            _settings.Save();
            SyncMenusFromSettings();
        }

        private void MuteMenu_Click(object sender, RoutedEventArgs e) => ApplyMute(MuteMenu.IsChecked);

        private void ApplyMute(bool muted)
        {
            _settings.IsMuted = muted;
            _sounds.IsMuted = muted;
            _settings.Save();
            SyncMenusFromSettings();
        }

        private void SnoringSoundMenu_Click(object sender, RoutedEventArgs e) => ApplySnoringSound(SnoringSoundMenu.IsChecked);

        private void ApplySnoringSound(bool enabled)
        {
            _settings.EnableSnoringSound = enabled;
            if (!enabled && ClippyRig.IsSleeping)
            {
                _sounds.StopAll();
            }
            _settings.Save();
            SyncMenusFromSettings();
        }

        private void LaunchWithWindowsMenu_Click(object sender, RoutedEventArgs e) => ApplyLaunchWithWindows(LaunchWithWindowsMenu.IsChecked);

        private void ApplyLaunchWithWindows(bool launch)
        {
            _settings.ApplyLaunchWithWindows(launch);
            SyncMenusFromSettings();
        }

        private void AutoUpdateCheckMenu_Click(object sender, RoutedEventArgs e) => ApplyAutoUpdateCheck(AutoUpdateCheckMenu.IsChecked);

        private void ApplyAutoUpdateCheck(bool enabled)
        {
            _settings.CheckForUpdatesAutomatically = enabled;
            if (!enabled)
            {
                _availableUpdateVersion = null;
            }
            _settings.Save();
            SyncMenusFromSettings();
            if (enabled)
            {
                _ = RunUpdateCheckAsync();
            }
        }

        private void ResetPositionMenuItem_Click(object sender, RoutedEventArgs e) => PositionInBottomRightCorner();
        private void CheckForUpdatesMenuItem_Click(object sender, RoutedEventArgs e) => _ = CheckForUpdatesManuallyAsync();
        private void ExitMenuItem_Click(object sender, RoutedEventArgs e) => Close();
    }
}
