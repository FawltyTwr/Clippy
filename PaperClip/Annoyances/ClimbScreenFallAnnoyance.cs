using System;
using System.Windows;

namespace PaperClip.Annoyances
{
    internal sealed class ClimbScreenFallAnnoyance : IAnnoyanceModule
    {
        private double _elapsed;
        private double _startLeft;
        private double _startTop;
        private double _perchLeft;
        private double _perchTop;
        private double _floorTop;
        private double _fallVelY;
        private int _climbStepCount;
        private bool _screechFired;

        public string Id => "WindowLedgeSlip";
        public string MenuTitle => "Climb Screen & Fall";
        public string ToggleTitle => "Climb Screen & Fall";
        public AnnoyanceCategory Category => AnnoyanceCategory.ScreenGlass;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank)
            {
                return false;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            _startLeft = ctx.WindowLeft;
            _startTop = ctx.WindowTop;
            // Randomize horizontal climb position across the monitor (12%..84%) instead of always dead-center!
            double usableW = Math.Max(40.0, ctx.Overlay.Width - ctx.WindowWidth - 24.0);
            _perchLeft = ctx.Overlay.Left + 12.0 + usableW * (0.12 + ctx.Rng.NextDouble() * 0.72);
            _floorTop = ctx.Overlay.Top + ctx.Overlay.Height - ctx.WindowHeight - 8.0;
            _perchTop = ctx.Overlay.Top - 262.0;

            _elapsed = 0.0;
            _screechFired = false;
            _fallVelY = 0.0;
            _climbStepCount = 0;

            ctx.Sounds.PlayHopWhoosh();
            ctx.Clippy.Expression = ClippyExpression.Curious;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_elapsed < 0.55)
            {
                double p = _elapsed / 0.55;
                double smooth = OverlayDrawUtil.SmoothStep(p);
                ctx.WindowLeft = _startLeft + (_perchLeft - _startLeft) * smooth;
                ctx.WindowTop = _startTop + (_floorTop - _startTop) * smooth - Math.Sin(Math.PI * p) * 65.0;
                ctx.Clippy.SetBouncePose(0.0, 1.0 + 0.10 * Math.Sin(Math.PI * p));
                return true;
            }

            if (_elapsed < 2.35)
            {
                double climbP = (_elapsed - 0.55) / 1.80;
                int stepIndex = (int)(climbP * 9.0);
                if (stepIndex > _climbStepCount)
                {
                    _climbStepCount = stepIndex;
                    ctx.Sounds.PlayGlassTap();
                }

                double stepBounce = Math.Abs(Math.Sin(climbP * Math.PI * 9.0));
                double smoothClimb = OverlayDrawUtil.SmoothStep(climbP);
                ctx.WindowLeft = _perchLeft + Math.Sin(climbP * Math.PI * 9.0) * 14.0;
                ctx.WindowTop = _floorTop + (_perchTop - _floorTop) * smoothClimb - stepBounce * 10.0;
                ctx.Clippy.SetBouncePose(0.0, 1.0 + stepBounce * 0.11);
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                return true;
            }

            if (_elapsed < 3.35)
            {
                double wobbleStart = Math.Max(0.0, (_elapsed - 2.65) / 0.70);
                double sway = Math.Sin(_elapsed * 30.0) * 16.0 * wobbleStart;
                ctx.WindowLeft = _perchLeft + sway * 0.65;
                ctx.WindowTop = _perchTop;
                ctx.Clippy.ApplyDragImpulse(new Vector(sway * 0.55, 0.0));
                ctx.Clippy.Expression = wobbleStart > 0.08 ? ClippyExpression.Surprised : ClippyExpression.Curious;
                return true;
            }

            if (!_screechFired)
            {
                _screechFired = true;
                ctx.Sounds.PlayMetallicSlipScreech();
                ctx.Clippy.Expression = ClippyExpression.Surprised;
            }

            _fallVelY += 2450.0 * dt;
            ctx.WindowTop += _fallVelY * dt;
            ctx.WindowLeft = _perchLeft + Math.Sin(_elapsed * 32.0) * 8.0;
            ctx.Clippy.ApplyDragImpulse(new Vector(Math.Sin(_elapsed * 36.0) * 20.0, 0.0));

            if (ctx.WindowTop >= _floorTop)
            {
                ctx.WindowLeft = _perchLeft;
                ctx.WindowTop = _floorTop;
                ctx.Clippy.TriggerGlassKnockRipple();
                ctx.Sounds.PlayGlassTap();
                ctx.Clippy.SetBouncePose(14.0, 0.78);
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.ShowFollowUpQuip(
                    "OW!! Note to self: climbing all the way to the top of your monitor was a terrible idea — ZERO steel-wire traction up there!",
                    "Serves you right!");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx) { }
    }
}
