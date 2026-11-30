using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class CursorStalkingAnnoyance : IAnnoyanceModule
    {
        private static readonly string[] CursorStalkQuips =
        {
            "Hooop! Just hopping over to get a closer look! Are you SURE you want to click THAT?",
            "Don't mind me — your cursor looked lonely way over here! Bold clicking technique, by the way.",
            "Hmm... inspecting your cursor's neighborhood up close. Needs at least 40% more WordArt!",
            "Peek-a-boo! In 1997 we would have double-clicked that twice just to show Windows who's boss.",
            "Whoa, nice spot on the screen! Mind if I park my yellow legal pad right next door for a sec?",
            "Interesting hover choice! Nine out of ten paperclips wouldn't dare click there without saving first.",
            "Boing!! Personal space? Never heard of it—I was forged in Office 97!",
            "Just doing a routine pixel safety inspection right next to your mouse pointer. Looks shiny!",
            "Aha! So THIS is the part of the monitor where all the action happens! Cozy!",
            "Careful with that pointer—you almost poked me right in the left googly eye!"
        };

        private double _startLeft;
        private double _startTop;
        private double _targetLeft;
        private double _targetTop;
        private double _elapsed;

        public string Id => "CursorStalking";
        public string MenuTitle => "Hop Over & Judge My Cursor";
        public string ToggleTitle => "Cursor-Stalking Hops";
        public AnnoyanceCategory Category => AnnoyanceCategory.Classic;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank)
            {
                return false;
            }

            if (!NativeMethods.TryGetCursorPosition(out int cx, out int cy))
            {
                return false;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();

            DpiScale dpi = ctx.GetDpi();
            double cursorX = cx / (dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0);
            double cursorY = cy / (dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0);

            Rect workArea = SystemParameters.WorkArea;
            double desiredLeft = cursorX + 36.0;
            if (desiredLeft + ctx.WindowWidth > workArea.Right - 10.0)
            {
                desiredLeft = cursorX - ctx.WindowWidth - 20.0;
            }
            desiredLeft = Math.Max(workArea.Left + 8.0, Math.Min(workArea.Right - ctx.WindowWidth - 8.0, desiredLeft));

            double desiredTop = cursorY - 340.0;
            desiredTop = Math.Max(workArea.Top + 8.0, Math.Min(workArea.Bottom - ctx.WindowHeight - 8.0, desiredTop));

            _startLeft = ctx.WindowLeft;
            _startTop = ctx.WindowTop;
            _targetLeft = desiredLeft;
            _targetTop = desiredTop;
            _elapsed = 0.0;

            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Sounds.PlayHopWhoosh();
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            const double hopDuration = 0.52;
            _elapsed += dt;
            double p = Math.Min(1.0, _elapsed / hopDuration);
            double smooth = OverlayDrawUtil.SmoothStep(p);

            double newLeft = _startLeft + (_targetLeft - _startLeft) * smooth;
            double arcLift = Math.Sin(Math.PI * p) * 95.0;
            double newTop = _startTop + (_targetTop - _startTop) * smooth - arcLift;

            Vector delta = new Vector(newLeft - ctx.WindowLeft, newTop - ctx.WindowTop);
            ctx.WindowLeft = newLeft;
            ctx.WindowTop = newTop;
            ctx.Clippy.ApplyDragImpulse(delta * 0.45);
            ctx.Clippy.SetBouncePose(0.0, 1.0 + 0.14 * Math.Sin(Math.PI * p));

            if (p >= 1.0)
            {
                ctx.Clippy.SetBouncePose(0.0, 1.0);
                ctx.Clippy.TriggerGlassKnockRipple();
                ctx.Sounds.PlayGlassTap();
                ctx.Clippy.Expression = ClippyExpression.Skeptical;

                string quip = CursorStalkQuips[ctx.NextRotationIndex() % CursorStalkQuips.Length];
                ctx.ShowFollowUpQuip(quip, "Shoo!");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx) { }
    }
}
