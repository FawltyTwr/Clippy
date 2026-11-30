using System;
using System.Windows;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// Clippy pops up unannounced to deliver a completely wholesome, groan-inducing Dad Joke in a
    /// buttonless speech bubble (setup -> punchline + rimshot!) that self-clears automatically.
    /// </summary>
    internal sealed class DadJokeAnnoyance : IAnnoyanceModule
    {
        private static readonly (string Setup, string Punchline)[] CleanDadJokes =
        {
            ("Why don't scientists trust atoms?", "Because they make up everything!"),
            ("I'm reading a book on anti-gravity right now...", "It's impossible to put down!"),
            ("Why did the scarecrow win an award?", "Because he was outstanding in his field!"),
            ("What do you call a fake noodle?", "An impasta!"),
            ("Why did the bicycle fall over?", "Because it was two-tired!"),
            ("What do you call cheese that isn't yours?", "Nacho cheese!"),
            ("Why couldn't the leopard play hide and seek?", "Because he was always spotted!"),
            ("What do you call a bear with no teeth?", "A gummy bear!"),
            ("Why did the golfer bring two pairs of trousers?", "In case he got a hole in one!"),
            ("How do you organize a space party?", "You planet!"),
            ("Why don't eggs tell jokes?", "They'd crack each other up!"),
            ("What did the ocean say to the beach?", "Nothing — it just waved!"),
            ("Why did the math book look so sad?", "Because it had too many problems!"),
            ("What do you call a sleeping dinosaur?", "A dino-snore!"),
            ("Why are elevator jokes so classic and good?", "They work on many levels!"),
            ("What do you call a factory that makes okay products?", "A satisfactory!"),
            ("Why did the invisible man turn down the job offer?", "He couldn't see himself doing it!"),
            ("What do you call a boomerang that doesn't come back?", "A stick!"),
            ("Why don't skeletons fight each other?", "They don't have the guts!"),
            ("What did one wall say to the other wall?", "I'll meet you at the corner!"),
            ("How does a penguin build its house?", "Igloos it together!"),
            ("What did the zero say to the eight?", "Nice belt!"),
            ("Why did the coffee file a police report?", "It got mugged!"),
            ("What do you call a fish wearing a bowtie?", "Sofishticated!"),
            ("Why did the tomato blush?", "Because it saw the salad dressing!"),
            ("What do you call a belt made of watches?", "A waist of time!"),
            ("Why can't your nose be 12 inches long?", "Because then it would be a foot!"),
            ("What do you call a deer with no eyes?", "No eye-deer!"),
            ("Why did the computer catch a cold?", "It left its Windows open!"),
            ("What's orange and sounds like a parrot?", "A carrot!"),
            ("Why don't oysters donate to charity?", "Because they are shellfish!"),
            ("What do you call a pile of cats?", "A meow-ntain!"),
            ("Why did the pencil get sent to the principal?", "It was acting a bit sketchy!"),
            ("What do you call a snowman with a six-pack?", "An abdominal snowman!"),
            ("Why did the paperclip fail its driving test?", "It kept bending the rules!"),
            ("What did the janitor say when he jumped out of the closet?", "Supplies!!")
        };

        private int _lastJokeIndex = -1;
        private string _setup = string.Empty;
        private string _punchline = string.Empty;
        private double _elapsed;
        private bool _punchlineShown;

        public string Id => "DadJoke";
        public string MenuTitle => "Terrible Dad Joke";
        public string ToggleTitle => "Terrible Dad Jokes";
        public AnnoyanceCategory Category => AnnoyanceCategory.Classic;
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
            ctx.EnsureBubbleOnScreen();

            int idx = ctx.Rng.Next(CleanDadJokes.Length);
            if (idx == _lastJokeIndex && CleanDadJokes.Length > 1)
            {
                idx = (idx + 1 + ctx.Rng.Next(CleanDadJokes.Length - 1)) % CleanDadJokes.Length;
            }
            _lastJokeIndex = idx;

            var joke = CleanDadJokes[idx];
            _setup = joke.Setup;
            _punchline = joke.Punchline;
            _elapsed = 0.0;
            _punchlineShown = false;

            ctx.Clippy.Expression = ClippyExpression.Curious;
            ctx.Sounds.PlayBubblePop();
            // No dismiss button — self-clears cleanly after delivering setup + punchline!
            ctx.Bubble.ShowQuip(_setup, showButton: false);
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;

            if (!_punchlineShown && _elapsed >= 2.55)
            {
                _punchlineShown = true;
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.Sounds.PlayRimshotBaDumTss();
                ctx.Bubble.ShowQuip($"{_setup}\n\n{_punchline}", showButton: false);
                ctx.Clippy.SetBouncePose(-12.0, 1.12);
            }

            if (_punchlineShown)
            {
                double post = _elapsed - 2.55;
                // Smug little eyebrow-waggle celebrating his terrible joke!
                if (post < 1.8)
                {
                    double w = Math.Sin(post * 14.0);
                    ctx.Clippy.OverrideLeftBrowLift = -5.5 + w * 4.0;
                    ctx.Clippy.OverrideRightBrowLift = -5.5 + w * 4.0;
                    ctx.Clippy.AmbientTiltOffsetDeg = Math.Sin(post * 7.0) * 5.5;
                    ctx.Clippy.SetBouncePose(-Math.Abs(Math.Sin(post * 6.0)) * 6.0 * Math.Exp(-post * 1.4), 1.0);
                }
                else
                {
                    ctx.Clippy.ClearAmbientOverrides();
                    ctx.Clippy.SetBouncePose(0.0, 1.0);
                }

                // Self-clear cleanly after ~5.6 seconds of letting the groan sink in
                if (post >= 5.6)
                {
                    ctx.DismissAndReturnIdle();
                    return false;
                }
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Clippy.ClearAmbientOverrides();
        }
    }
}
