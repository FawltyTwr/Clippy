using System;

namespace PaperClip.Annoyances
{
    internal sealed class BossGameAnnoyance : IAnnoyanceModule
    {
        private static readonly (string Observation, string Question, string Accept, string Decline)[] Prompts =
        {
            (
                "Psst!! Act natural — I can see your boss is walking over right now!",
                "Shall I quickly close the game you're playing?",
                "Yes, hide everything and look productive!",
                "I'm NOT playing a game, I'm working!!"
            ),
            (
                "CODE RED!! Footsteps in the hallway — sounds like upper management approaching your desk!",
                "Want me to activate Emergency Corporate Camouflage on your screen?",
                "Yes, put up a serious spreadsheet!",
                "Don't touch my screen, I'm actually working!"
            ),
            (
                "Shhh!! Don't turn around, but your manager is peeking straight toward your monitor!",
                "Shall I immediately hide that arcade game you've been playing?",
                "What game?! Close it, close it!",
                "For the last time, this isn't a game!"
            ),
            (
                "Emergency Boss Alert!! Annual performance review season is right around the corner!",
                "Quick — let me switch your screen to something that screams 'Employee of the Year'!",
                "Make me look like a genius!",
                "No! Leave my windows alone!"
            )
        };

        private int _promptIndex;
        private AsteroidBlastWindow? _activeGameWindow;

        public string Id => "BossGamePrank";
        public string MenuTitle => "\"Boss Is Coming!\" Asteroid Game";
        public string ToggleTitle => "\"Boss Is Coming!\" Asteroid Game";
        public AnnoyanceCategory Category => AnnoyanceCategory.Classic;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            ctx.StartScreenTapThen(this, () =>
            {
                ctx.EnsureBubbleOnScreen();
                var chosen = Prompts[_promptIndex % Prompts.Length];
                _promptIndex++;

                ctx.Clippy.Expression = ClippyExpression.Surprised;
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
            ctx.EnterModalPrank(this);
            ctx.Bubble.HideBubble();
            ctx.SetWindowVisible(false);
            ctx.Sounds.PlayEntranceBoing();

            AsteroidBlastWindow gameWindow = new AsteroidBlastWindow(ctx.Sounds);
            _activeGameWindow = gameWindow;
            gameWindow.Closed += (_, _) =>
            {
                _activeGameWindow = null;
                ctx.SetWindowVisible(true);
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Did your boss see me rack up 50,000+ points in that spinning triangle?! Employee of the Month material!",
                    "You're grounded, Clippy");
            };
            gameWindow.Show();
            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _activeGameWindow?.Close();
            _activeGameWindow = null;
        }
    }
}
