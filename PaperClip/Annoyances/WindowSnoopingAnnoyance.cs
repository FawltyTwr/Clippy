namespace PaperClip.Annoyances
{
    internal sealed class WindowSnoopingAnnoyance : IAnnoyanceModule
    {
        private SnoopRoast? _activeRoast;

        public string Id => "WindowSnooping";
        public string MenuTitle => "Roast My Active Window";
        public string ToggleTitle => "Active-Window Snooping & Roasts";
        public AnnoyanceCategory Category => AnnoyanceCategory.Classic;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            ctx.StartScreenTapThen(this, () =>
            {
                ctx.EnsureBubbleOnScreen();
                SnoopRoast roast = WindowSnooper.BuildRoastForCurrentWindow(ctx.NextRotationIndex());
                _activeRoast = roast;

                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.Sounds.PlayBubblePop();
                ctx.Bubble.ShowPrompt(
                    roast.Observation,
                    roast.Question,
                    roast.AcceptOption,
                    roast.DeclineOption,
                    "Cancel",
                    showCancelButton: true);
                ctx.EnterPromptWaiting(this);
            });
            return false;
        }

        public bool Step(double dt, AnnoyanceContext ctx) => false;

        public bool OnBubbleChoice(BubbleResponseChoice choice, AnnoyanceContext ctx)
        {
            if (!_activeRoast.HasValue)
            {
                return false;
            }

            SnoopRoast roast = _activeRoast.Value;
            _activeRoast = null;

            if (choice == BubbleResponseChoice.AcceptHelp)
            {
                ctx.ResetDismissalStreak();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(roast.AcceptFollowUp, "Got it");
                return true;
            }

            if (choice == BubbleResponseChoice.DeclineHelp)
            {
                if (ctx.RecordDismissalAndCheckInterns())
                {
                    return true;
                }
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.ShowFollowUpQuip(roast.DeclineFollowUp, "Hmph");
                return true;
            }

            if (ctx.RecordDismissalAndCheckInterns())
            {
                return true;
            }
            ctx.DismissAndReturnIdle();
            return true;
        }

        public void Stop(AnnoyanceContext ctx) => _activeRoast = null;
    }
}
