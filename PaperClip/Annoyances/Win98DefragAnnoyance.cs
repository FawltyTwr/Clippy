namespace PaperClip.Annoyances
{
    internal sealed class Win98DefragAnnoyance : IAnnoyanceModule
    {
        private static readonly (string Observation, string Question, string Accept, string Decline)[] Prompts =
        {
            (
                "Yikes!! I just ran ScanDisk on your train of thought and your workday is 99.4% fragmented across 300 clusters!",
                "Shall I launch Windows 98 Disk Defragmenter to shuffle your thoughts back into order one tiny square at a time?",
                "Yes, defragment my brain like it's 1998!",
                "Leave my messy workflow alone!"
            ),
            (
                "Look at all those scattered Unread Emails and Tea Breaks mixed together on Drive W: (YOUR WORKDAY)!",
                "Want me to open the classic cluster-map grid and pack your productivity into 2 neat blue squares?",
                "Ooh, I love watching the little colored squares!",
                "Don't defrag me—if I blink it'll restart from 0%!"
            )
        };

        private DefragWorkdayWindow? _activeWindow;

        public string Id => "Win98Defrag";
        public string MenuTitle => "Win98 Disk Defrag (\"Your Workday\")";
        public string ToggleTitle => "Win98 Disk Defrag (\"Your Workday\")";
        public AnnoyanceCategory Category => AnnoyanceCategory.Retro90s;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (args.IsManualTrigger)
            {
                LaunchDefrag(ctx);
                return false;
            }

            ctx.StartScreenTapThen(this, () =>
            {
                ctx.EnsureBubbleOnScreen();
                var chosen = Prompts[ctx.NextRotationIndex() % Prompts.Length];
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.Sounds.PlayBubblePop();
                ctx.Bubble.ShowPrompt(
                    chosen.Observation,
                    chosen.Question,
                    chosen.Accept,
                    chosen.Decline,
                    showCancelButton: false);
                ctx.EnterPromptWaiting(this);
            });
            return false;
        }

        public bool Step(double dt, AnnoyanceContext ctx) => false;

        public bool OnBubbleChoice(BubbleResponseChoice choice, AnnoyanceContext ctx)
        {
            LaunchDefrag(ctx);
            return true;
        }

        private void LaunchDefrag(AnnoyanceContext ctx)
        {
            if (ctx.IsRunningModalPrank)
            {
                return;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.EnsureBubbleOnScreen();
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Bubble.ShowQuip(
                "Launching Windows 98 Disk Defragmenter on Drive W: (YOUR WORKDAY)! Don't even breathe — if anything changes it resets to 0%!",
                showButton: false);

            _activeWindow?.Close();
            DefragWorkdayWindow defragWin = new DefragWorkdayWindow(ctx.Sounds);
            _activeWindow = defragWin;
            defragWin.Closed += (_, _) =>
            {
                if (_activeWindow == defragWin)
                {
                    _activeWindow = null;
                }

                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.ShowFollowUpQuip(
                    "Defragmentation aborted! Your Unread Emails and Staring Blankly clusters remain dangerously scattered!",
                    "Leave my clusters alone");
            };
            defragWin.Show();
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _activeWindow?.Close();
            _activeWindow = null;
        }
    }
}
