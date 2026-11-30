using System;

namespace PaperClip.Annoyances
{
    internal sealed class AfkSnoringAnnoyance : IAnnoyanceModule
    {
        private static readonly string[] StartledWakeQuips =
        {
            "GAH!! I wasn't sleeping!! I was... uh... resting my eyelids while indexing your desktop!",
            "WHOA! Hey! A paperclip works 24/7 since 1997—can't a guy catch five seconds of shut-eye?!",
            "*SNORT*—I'm awake! Totally awake! Definitely wasn't dreaming about Office 97 Service Pack 2!",
            "YIKES!! Don't sneak up on a piece of bent steel like that—I nearly uncurled myself!",
            "Huh?! Whuzzat?! No, YOU were snoring! That whistle was just... uh... CPU coil whine!",
            "I'M UP! I'M UP! Nobody saw anything! Put away the coffee, I'm 110% alert!",
            "Bwah!! Oh, it's you! You stopped moving the mouse so long I thought it was 1999 again!",
            "GAH! I was conducting a closed-eye meditation on spreadsheet synergy, thank you very much!"
        };

        private double _elapsed;
        private double _nextSnoreCountdown;
        private double _wakeGraceSeconds;

        public string Id => "AfkSnoring";
        public string MenuTitle => "Take a Nap (Zzz & Drool)";
        public string ToggleTitle => "AFK Nap & Drooling (Zzz)";
        public AnnoyanceCategory Category => AnnoyanceCategory.Classic;
        public bool IncludeInAutoRotation => false;
        public bool AllowDragWhileActive => false;

        public void OnBackgroundTick(double dt, AnnoyanceContext ctx)
        {
            if (ctx.Settings.IsAnnoyanceEnabled(Id) && ctx.IsIdleAndNotDragging && ctx.Busy.IdleSeconds >= 22.0)
            {
                ctx.TriggerModuleById(Id, BusyKind.GeneralBusy, manual: false);
            }
        }

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank)
            {
                return false;
            }

            ctx.ResetClippyProps();
            ctx.Bubble.HideBubble();
            ctx.Clippy.IsSleeping = true;
            ctx.Clippy.Expression = ClippyExpression.Neutral;
            _elapsed = 0.0;
            _nextSnoreCountdown = 0.4;
            _wakeGraceSeconds = args.IsManualTrigger ? 1.8 : 0.25;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            double breath = Math.Sin(_elapsed * 2.1);
            ctx.Clippy.SetBouncePose(4.0 + breath * 2.0, 0.96 - breath * 0.03);

            _nextSnoreCountdown -= dt;
            if (_nextSnoreCountdown <= 0.0)
            {
                if (ctx.Settings.EnableSnoringSound)
                {
                    ctx.Sounds.PlaySnoreWhistle();
                }
                _nextSnoreCountdown = 4.6;
            }

            if (_wakeGraceSeconds > 0.0)
            {
                _wakeGraceSeconds -= dt;
            }
            else if (ctx.Busy.UserInputOccurredThisFrame)
            {
                WakeUpStartled(ctx);
                return false;
            }

            return true;
        }

        public bool OnClippyLeftClick(AnnoyanceContext ctx)
        {
            WakeUpStartled(ctx);
            return true;
        }

        private void WakeUpStartled(AnnoyanceContext ctx)
        {
            ctx.Clippy.IsSleeping = false;
            ctx.Clippy.SetBouncePose(-14.0, 1.12);
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            ctx.Sounds.PlayEntranceBoing();

            string quip = StartledWakeQuips[ctx.NextRotationIndex() % StartledWakeQuips.Length];
            ctx.ShowFollowUpQuip(quip, "Sure, Clippy");
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Clippy.IsSleeping = false;
        }
    }
}
