using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// Clean runtime facade passed to every <see cref="IAnnoyanceModule"/> so modules stay
    /// decoupled from <see cref="MainWindow"/> internals.
    /// </summary>
    internal sealed class AnnoyanceContext
    {
        private readonly MainWindow _host;

        public AnnoyanceContext(
            MainWindow host,
            ClippyCanvas clippy,
            SpeechBubbleControl bubble,
            GraffitiOverlayWindow overlay,
            SoundEffects sounds,
            BusyMonitor busy,
            AppSettings settings,
            Random rng)
        {
            _host = host;
            Clippy = clippy;
            Bubble = bubble;
            Overlay = overlay;
            Sounds = sounds;
            Busy = busy;
            Settings = settings;
            Rng = rng;
        }

        public ClippyCanvas Clippy { get; }
        public SpeechBubbleControl Bubble { get; }
        public GraffitiOverlayWindow Overlay { get; }
        public SoundEffects Sounds { get; }
        public BusyMonitor Busy { get; }
        public AppSettings Settings { get; }
        public Random Rng { get; }

        public double WindowLeft
        {
            get => _host.Left;
            set => _host.Left = value;
        }

        public double WindowTop
        {
            get => _host.Top;
            set => _host.Top = value;
        }

        public double WindowWidth => _host.Width;
        public double WindowHeight => _host.Height;

        public bool IsIdleAndNotDragging => _host.IsIdleAndNotDragging;
        public bool IsRunningModalPrank => _host.IsRunningModalPrank;

        public IntPtr MainWindowHandle => new WindowInteropHelper(_host).Handle;
        public DpiScale GetDpi() => VisualTreeHelper.GetDpi(_host);

        public void MoveWindowAtomically(double leftDip, double topDip) => _host.MoveMainWindowAtomically(leftDip, topDip);
        public void SetClickThrough(bool clickThrough) => _host.SetMainWindowClickThroughInternal(clickThrough);
        public void SetActivatable(bool allowActivate) => _host.SetMainWindowActivatableInternal(allowActivate);
        public void SetWindowVisible(bool visible) => _host.Visibility = visible ? Visibility.Visible : Visibility.Hidden;
        public void EnsureBubbleOnScreen() => _host.EnsureBubbleOnScreenInternal();

        public void PrepareOverlayOnCurrentMonitor(bool overlayAboveClippy = false)
        {
            Overlay.MoveToMonitorContaining(_host);
            _host.SyncOverlayZOrderInternal(force: true, explicitOverlayAbove: overlayAboveClippy);
        }

        public void ResetClippyProps() => _host.ResetClippyPropsInternal();

        public void StartScreenTapThen(IAnnoyanceModule owner, Action onTapFinished)
            => _host.StartScreenTapThenInternal(owner, onTapFinished);

        public void EnterPromptWaiting(IAnnoyanceModule owner, double timeoutSeconds = 22.0)
            => _host.EnterPromptWaitingInternal(owner, timeoutSeconds);

        public void EnterModalPrank(IAnnoyanceModule owner)
            => _host.EnterModalPrankInternal(owner);

        public void ShowFollowUpQuip(string text, string buttonLabel = "OK", double autoWipePaintSeconds = -1.0)
            => _host.ShowFollowUpQuipInternal(text, buttonLabel, autoWipePaintSeconds);

        public void ScheduleAutoWipePaint(double seconds)
            => _host.ScheduleAutoWipePaintInternal(seconds);

        public void DismissAndReturnIdle()
            => _host.DismissAndReturnIdleInternal();

        public int NextRotationIndex() => _host.NextRotationIndexInternal();

        public void ResetDismissalStreak() => _host.ResetDismissalStreakInternal();

        /// <summary>
        /// Increments the consecutive dismissal streak; if it reaches 3 and Clippy's Interns
        /// are enabled, triggers the Interns module and returns true.
        /// </summary>
        public bool RecordDismissalAndCheckInterns() => _host.RecordDismissalAndCheckInternsInternal();

        public bool TriggerModuleById(string moduleId, BusyKind kind = BusyKind.GeneralBusy, bool manual = false, string? reason = null)
            => _host.TriggerModuleByIdInternal(moduleId, kind, manual, reason);
    }
}
