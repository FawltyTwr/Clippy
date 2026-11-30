using System;

namespace PaperClip.Annoyances
{
    internal sealed class DangerousBsodAnnoyance : IAnnoyanceModule
    {
        private int _rotationIndex = -1;
        private PrankScenario? _activeScenario;
        private FakeOperationDialog? _activeProgressDialog;
        private FakeBsodWindow? _activeBsodWindow;

        public string Id => "DangerousBsodPranks";
        public string MenuTitle => "Dangerous Question (Fake BSOD)";
        public string ToggleTitle => "Dangerous Questions & Fake BSOD";
        public AnnoyanceCategory Category => AnnoyanceCategory.Classic;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            ctx.StartScreenTapThen(this, () =>
            {
                if (_rotationIndex < 0)
                {
                    _rotationIndex = ctx.Rng.Next(PrankScenario.All.Length);
                }

                PrankScenario scenario = PrankScenario.All[_rotationIndex % PrankScenario.All.Length];
                _rotationIndex++;
                _activeScenario = scenario;

                ctx.EnsureBubbleOnScreen();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.Sounds.PlayBubblePop();
                ctx.Bubble.ShowPrompt(
                    scenario.BubbleObservation,
                    scenario.BubbleQuestion,
                    scenario.YesOptionText,
                    scenario.NoOptionText,
                    showCancelButton: false);
                ctx.EnterPromptWaiting(this);
            });
            return false;
        }

        public bool Step(double dt, AnnoyanceContext ctx) => false;

        public bool OnBubbleChoice(BubbleResponseChoice choice, AnnoyanceContext ctx)
        {
            if (_activeScenario == null ||
                (choice != BubbleResponseChoice.AcceptHelp && choice != BubbleResponseChoice.DeclineHelp))
            {
                return false;
            }

            ctx.ResetDismissalStreak();
            PrankScenario scenario = _activeScenario;
            _activeScenario = null;
            bool userClickedNo = choice == BubbleResponseChoice.DeclineHelp;

            ctx.EnterModalPrank(this);
            ctx.Clippy.Expression = userClickedNo ? ClippyExpression.Skeptical : ClippyExpression.EagerHelpful;
            ctx.Sounds.PlayBubblePop();

            string liveCommentary = userClickedNo
                ? "Did you click 'No'?! My paperclip ears definitely heard 'YES, DO IT RIGHT NOW!' Starting immediately..."
                : "Ooh, I thought you'd never ask! Firing up the PaperClip '97 Turbo Engine — watch how fast those files go!";
            ctx.Bubble.ShowQuip(liveCommentary, showButton: false);

            FakeOperationDialog progressDialog = new FakeOperationDialog(scenario, userClickedNo);
            _activeProgressDialog = progressDialog;
            progressDialog.Closed += (_, _) =>
            {
                _activeProgressDialog = null;
                if (!progressDialog.ProceedToBsod)
                {
                    ctx.DismissAndReturnIdle();
                    return;
                }

                LaunchFakeBsodOverlay(scenario, ctx);
            };
            progressDialog.Show();
            return true;
        }

        private void LaunchFakeBsodOverlay(PrankScenario scenario, AnnoyanceContext ctx)
        {
            ctx.Bubble.HideBubble();
            ctx.SetWindowVisible(false);
            ctx.Sounds.PlayBsodCrash();

            FakeBsodWindow bsodWindow = new FakeBsodWindow(scenario, ctx.Clippy.ShowPaperBackdrop);
            _activeBsodWindow = bsodWindow;
            bsodWindow.Closed += (_, _) =>
            {
                _activeBsodWindow = null;
                ctx.SetWindowVisible(true);
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.ShowFollowUpQuip(
                    "Whew... desktop restored! Let's keep that little 'incident' strictly between us, okay?",
                    "Deal");
            };
            bsodWindow.Show();
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _activeScenario = null;
            _activeProgressDialog?.Close();
            _activeProgressDialog = null;
            _activeBsodWindow?.Close();
            _activeBsodWindow = null;
        }
    }
}
