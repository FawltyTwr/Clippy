using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal enum AnnoyanceCategory
    {
        Classic = 0,
        Retro90s = 1,
        ScreenGlass = 2,
        CorporateAndChaos = 3,
        WizardSpells = 4
    }

    internal static class AnnoyanceCategoryInfo
    {
        public static string GetDisplayName(AnnoyanceCategory category) => category switch
        {
            AnnoyanceCategory.Classic => "Classic Office 97",
            AnnoyanceCategory.Retro90s => "Retro 90s Hardware & Tech",
            AnnoyanceCategory.ScreenGlass => "Screen-Glass & Cursor Chaos",
            AnnoyanceCategory.CorporateAndChaos => "Office Pranks & Chaos",
            AnnoyanceCategory.WizardSpells => "Wizard Clippy Spells",
            _ => category.ToString()
        };
    }

    internal readonly struct AnnoyanceTriggerArgs
    {
        public BusyKind BusyKind { get; }
        public bool IsManualTrigger { get; }
        public string? Reason { get; }

        public AnnoyanceTriggerArgs(BusyKind busyKind, bool isManualTrigger, string? reason = null)
        {
            BusyKind = busyKind;
            IsManualTrigger = isManualTrigger;
            Reason = reason;
        }
    }

    /// <summary>
    /// A click-through visual effect hosted on <see cref="GraffitiCanvas"/>.
    /// </summary>
    public interface IOverlayEffect
    {
        string EffectId { get; }
        bool IsActive { get; }
        bool CountsAsPaint { get; }
        bool WantsCursorTracking { get; }
        bool RenderAboveClippy => false;
        int ZOrder { get; }

        bool Step(double dt, double width, double height);
        void Render(DrawingContext dc, double width, double height);
        void Clear();

        void UpdateCursorPoint(Point overlayPos) { }
        void SetSqueegeeWipeFraction(double fraction) { }
    }

    /// <summary>
    /// Self-contained annoyance module encapsulating metadata, state machine, overlay visuals,
    /// custom Clippy props, and synthesized audio.
    /// </summary>
    internal interface IAnnoyanceModule
    {
        string Id { get; }
        string MenuTitle { get; }
        string ToggleTitle { get; }
        AnnoyanceCategory Category { get; }
        bool IncludeInAutoRotation { get; }
        bool AllowDragWhileActive { get; }

        /// <summary>
        /// Starts the annoyance. Return true if the module now owns Clippy's active animation phase;
        /// return false if it was a fire-and-forget effect or handled itself via a screen-tap prompt.
        /// </summary>
        bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args);

        /// <summary>
        /// Advances the module while active. Return true to remain active, false when finished.
        /// </summary>
        bool Step(double dt, AnnoyanceContext ctx);

        /// <summary>
        /// Called when interrupted, wiped clean, or when the system goes locked/screen-off.
        /// </summary>
        void Stop(AnnoyanceContext ctx);

        /// <summary>
        /// Optional handler when the user clicks a speech-bubble choice while this module owns the prompt.
        /// </summary>
        bool OnBubbleChoice(BubbleResponseChoice choice, AnnoyanceContext ctx) => false;

        /// <summary>
        /// Optional handler when the user submits text inside the speech-bubble input box.
        /// </summary>
        bool OnBubbleInputSubmitted(string input, AnnoyanceContext ctx) => false;

        /// <summary>
        /// Optional handler when the user left-clicks Clippy while this module is active (e.g. waking from nap).
        /// </summary>
        bool OnClippyLeftClick(AnnoyanceContext ctx) => false;

        /// <summary>
        /// Optional passive background tick called on every frame while the system is awake (e.g. clipboard watcher, AFK timer).
        /// </summary>
        void OnBackgroundTick(double dt, AnnoyanceContext ctx) { }

        /// <summary>
        /// Optional hook invoked when the workstation unlocks or monitor wakes up.
        /// </summary>
        void OnSystemResume(AnnoyanceContext ctx) { }
    }

    internal static class OverlayDrawUtil
    {
        public static Pen CreatePen(Color color, double thickness)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            Pen pen = new Pen(brush, thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            return pen;
        }

        public static SolidColorBrush CreateBrush(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        public static double SmoothStep(double x)
        {
            double t = Math.Max(0.0, Math.Min(1.0, x));
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
