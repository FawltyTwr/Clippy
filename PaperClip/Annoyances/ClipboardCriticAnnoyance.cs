namespace PaperClip.Annoyances
{
    internal sealed class ClipboardCriticAnnoyance : IAnnoyanceModule
    {
        private static readonly (string Observation, string Question, string Accept, string Decline)[] Prompts =
        {
            (
                "AHA!! Caught you hitting Ctrl+C!! Let me guess — 'borrowing' that straight off Stack Overflow?",
                "Shall I automatically cite the original 2011 forum author in APA format?",
                "Yes, give proper credit to 'CodeNinja99'",
                "It's called 'reusing proven architecture'!"
            ),
            (
                "Ooh, fresh copy-paste detected!! (Don't worry, I can't read your clipboard — I just judge the vibe!)",
                "Want me to convert whatever you just copied into 36pt Rainbow WordArt?",
                "YES, make it sparkle!",
                "Keep your wire hands off my clipboard!"
            ),
            (
                "*Gasp!* Another Ctrl+C?! Remember when we used to type things by hand in 1997? Kids these days!",
                "Would you like me to paste it in Comic Sans for maximum corporate impact?",
                "Comic Sans everything!",
                "Mind your own business, Clippy!"
            ),
            (
                "Clipboard activity spotted!! Copying from one tab and pasting into another — peak productivity!",
                "Should I send a celebratory memo to HR about your elite copy-paste synergy?",
                "Yes, put me up for a promotion!",
                "Shhh! Don't blow my cover!"
            )
        };

        private bool _initialized;
        private uint _lastSequenceNumber;
        private double _cooldownSeconds;

        public string Id => "ClipboardCritic";
        public string MenuTitle => "Copy-Paste Caught! (Clipboard Critic)";
        public string ToggleTitle => "Copy-Paste Caught! (Clipboard Critic)";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public void OnBackgroundTick(double dt, AnnoyanceContext ctx)
        {
            if (!_initialized)
            {
                _initialized = true;
                _lastSequenceNumber = NativeMethods.GetClipboardSequenceNumber();
                return;
            }

            if (_cooldownSeconds > 0.0)
            {
                _cooldownSeconds -= dt;
            }

            uint currentSeq = NativeMethods.GetClipboardSequenceNumber();
            if (currentSeq != _lastSequenceNumber)
            {
                _lastSequenceNumber = currentSeq;
                if (ctx.Settings.IsAnnoyanceEnabled(Id) && _cooldownSeconds <= 0.0 && ctx.IsIdleAndNotDragging)
                {
                    _cooldownSeconds = 90.0;
                    ctx.TriggerModuleById(Id, BusyKind.GeneralBusy, manual: false);
                }
            }
        }

        public void OnSystemResume(AnnoyanceContext ctx)
        {
            _lastSequenceNumber = NativeMethods.GetClipboardSequenceNumber();
        }

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            ctx.StartScreenTapThen(this, () =>
            {
                ctx.EnsureBubbleOnScreen();
                var chosen = Prompts[ctx.NextRotationIndex() % Prompts.Length];
                ctx.Clippy.Expression = ClippyExpression.Surprised;
                ctx.Sounds.PlayBubblePop();
                ctx.Bubble.ShowPrompt(
                    chosen.Observation,
                    chosen.Question,
                    chosen.Accept,
                    chosen.Decline,
                    "Cancel",
                    showCancelButton: true);
                ctx.EnterPromptWaiting(this);
            });
            return false;
        }

        public bool Step(double dt, AnnoyanceContext ctx) => false;

        public bool OnBubbleChoice(BubbleResponseChoice choice, AnnoyanceContext ctx)
        {
            if (choice == BubbleResponseChoice.AcceptHelp)
            {
                ctx.ResetDismissalStreak();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Consider it done! Your clipboard is now certified 100% Enterprise-Grade Office 97 Compliant (in spirit)!",
                    "Thanks, Clippy");
                return true;
            }

            if (ctx.RecordDismissalAndCheckInterns())
            {
                return true;
            }

            ctx.Clippy.Expression = ClippyExpression.Skeptical;
            ctx.ShowFollowUpQuip(
                "Fine, fine! Keep your precious Ctrl+C secrets! I'll just sit here silently judging your Ctrl+V technique.",
                "OK");
            return true;
        }

        public void Stop(AnnoyanceContext ctx) { }
    }
}
