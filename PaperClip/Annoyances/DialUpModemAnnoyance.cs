namespace PaperClip.Annoyances
{
    internal sealed class DialUpModemAnnoyance : IAnnoyanceModule
    {
        private static readonly (string Observation, string Question, string Accept, string Decline)[] Prompts =
        {
            (
                "Hmm, that looks tricky! I have a 56k USRobotics Sportster modem and an Encarta '98 CD-ROM right behind this notepad!",
                "Shall I dial into AltaVista at 28,800 bps and look up the answer for you?",
                "Yes, fire up the 56k Information Superhighway!",
                "Don't touch the phone line, I'm expecting a call!"
            ),
            (
                "Hold everything! I think someone posted the answer on a 1998 GeoCities WebRing!",
                "Want me to dial CompuServe right now and download the 14 KB animated GIF diagram?",
                "Dial it! Nobody's using the landline!",
                "Please no modem screeches while I'm working!"
            ),
            (
                "Why guess when we can Ask Jeeves?! Let me plug my RJ-11 telephone cord straight into your taskbar!",
                "Shall I initiate a full V.90 56k carrier handshake?",
                "Punch it, Jeeves!",
                "Step away from the telephone jack, Clippy!"
            )
        };

        private int _variantIndex;
        private DialUpModemDialog? _activeDialog;

        public string Id => "DialUpModem";
        public string MenuTitle => "56k Dial-Up \"AltaVista Research\"";
        public string ToggleTitle => "56k Dial-Up \"AltaVista Research\"";
        public AnnoyanceCategory Category => AnnoyanceCategory.Retro90s;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (args.IsManualTrigger)
            {
                LaunchDialog(ctx);
                return false;
            }

            ctx.StartScreenTapThen(this, () =>
            {
                ctx.EnsureBubbleOnScreen();
                var chosen = Prompts[_variantIndex % Prompts.Length];
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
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
            LaunchDialog(ctx);
            return true;
        }

        private void LaunchDialog(AnnoyanceContext ctx)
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
                "Dialing AltaVista on my 56k Sportster modem right now! Whatever you do, tell everyone in the house NOT to pick up the kitchen phone!",
                showButton: false);

            _activeDialog?.Close();
            DialUpModemDialog dialog = new DialUpModemDialog(ctx.Sounds, _variantIndex);
            _variantIndex++;
            _activeDialog = dialog;
            dialog.Closed += (_, _) =>
            {
                if (_activeDialog == dialog)
                {
                    _activeDialog = null;
                }

                ctx.Clippy.Expression = ClippyExpression.Surprised;
                ctx.ShowFollowUpQuip(
                    "NOOO!! 99% connected and somebody picked up the kitchen extension! My 14 KB Encarta diagram is RUINED!",
                    "Classic 1998!");
            };
            dialog.Show();
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _activeDialog?.Close();
            _activeDialog = null;
        }
    }
}
