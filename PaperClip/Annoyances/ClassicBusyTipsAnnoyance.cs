namespace PaperClip.Annoyances
{
    internal sealed class ClassicBusyTipsAnnoyance : IAnnoyanceModule
    {
        private readonly struct BusyPromptTemplate
        {
            public string Observation { get; }
            public string Question { get; }
            public string AcceptOption { get; }
            public string DeclineOption { get; }

            public BusyPromptTemplate(string observation, string question, string acceptOption, string declineOption)
            {
                Observation = observation;
                Question = question;
                AcceptOption = acceptOption;
                DeclineOption = declineOption;
            }
        }

        private static readonly BusyPromptTemplate[] GeneralBusyPrompts =
        {
            new BusyPromptTemplate(
                "Ahem! *Tap tap!* I can see you're busy right now.",
                "Can I be of any assistance?",
                "Yes, please derail my train of thought",
                "Just let me work without help"),
            new BusyPromptTemplate(
                "Excuse me! It looks like you're trying to get actual work done.",
                "Can I be of any assistance?",
                "Get unsolicited 1997 productivity advice",
                "Keep working while I stare at your cursor"),
            new BusyPromptTemplate(
                "Pardon the tap on the glass, but you look extraordinarily busy!",
                "Would you like some assistance?",
                "Sure, tell me something unhelpful",
                "No thanks, I'm in the zone"),
            new BusyPromptTemplate(
                "It looks like you're pretending to look busy so nobody hands you another task!",
                "Would you like help looking even busier?",
                "Yes, teach me advanced busy-acting",
                "I AM actually busy!"),
            new BusyPromptTemplate(
                "I noticed you haven't saved your work to a 1.44 MB 3.5-inch floppy disk all morning!",
                "Shall we prepare 4,200 floppy disks for a quick backup?",
                "Insert Disk #1 of 4,200",
                "Welcome to the 21st century, Clippy"),
            new BusyPromptTemplate(
                "It looks like you're staring intensely at the screen hoping the problem fixes itself!",
                "Can I squint at it right alongside you?",
                "Yes, two pairs of eyes are better than one",
                "I'm thinking deeply, shhh!"),
            new BusyPromptTemplate(
                "Excuse me! My googly-eye sensors detect your caffeine levels are dropping below 20%.",
                "Would you like an official Clippy permission slip to go make a cuppa?",
                "Yes, authorize emergency tea/coffee break",
                "Powering through on sheer willpower"),
            new BusyPromptTemplate(
                "I couldn't help noticing zero usage of 1997 Clip Art (specifically the little yellow bean-man with a briefcase).",
                "Can I spruce up your afternoon with corporate Clip Art energy?",
                "Bring on the 90s Clip Art nostalgia!",
                "My screen has enough cartoons on it already"),
            new BusyPromptTemplate(
                "Quick check-in! Have you tried turning your problem off and turning it back on again?",
                "Need any other cutting-edge 1997 IT troubleshooting?",
                "Give me more vintage IT wisdom",
                "Already tried that three times"),
            new BusyPromptTemplate(
                "It looks like you're writing a resignation letter—er, wait, no, just normal work!",
                "Would you like help adding dramatic flair anyway?",
                "Yes, make everything sound dramatic",
                "Keep it strictly professional"),
            new BusyPromptTemplate(
                "Did you miss me since Office 2007? Be honest—modern software feels lonely without a talking paperclip!",
                "Want a quick pep talk while you work?",
                "Sure, hit me with a Clippy pep talk",
                "I missed silence, actually"),
            new BusyPromptTemplate(
                "Alert! You've gone nearly a whole minute without praising your friendly neighborhood office supply!",
                "Can I offer you a completely random distraction?",
                "Distract me for five seconds",
                "Eyes to yourself, wire-boy"),
            new BusyPromptTemplate(
                "It looks like you're building an empire over there! Remember me when you're famous!",
                "Shall I draft your Nobel Prize acceptance speech in Comic Sans?",
                "Yes, 28pt bold Comic Sans!",
                "Let me finish Tuesday first"),
            new BusyPromptTemplate(
                "Excuse me! Are your shoulders hunched up near your ears right now? Unclench that jaw!",
                "See? Even an annoying paperclip cares about ergonomics!",
                "Okay fair, I WAS slouching",
                "Don't posture-shame me, Clippy!")
        };

        private static readonly BusyPromptTemplate[] TypingBusyPrompts =
        {
            new BusyPromptTemplate(
                "*Clink clink!* I can hear those keys clacking — I see you're very busy typing!",
                "Can I be of any assistance?",
                "Help me write a formal 1997 memo",
                "Just let me type in peace"),
            new BusyPromptTemplate(
                "It looks like you're typing furiously! You clearly look busy.",
                "Can I be of any assistance?",
                "Yes, critique my typing speed",
                "Ignore the talking paperclip"),
            new BusyPromptTemplate(
                "Whoa, slow down on that keyboard! Those keys have families, and you're scaring the spacebar!",
                "Want me to type the rest using purely buzzwords?",
                "Yes, synergize my paragraphs",
                "I'm on a roll, don't stop me!"),
            new BusyPromptTemplate(
                "I counted at least six Backspaces in that last sentence! Second-guessing ourselves, are we?",
                "Would you like me to replace everything with 'Dear Sir, I regret to inform you...'?",
                "Yes, go full Victorian formal",
                "Stop counting my Backspaces!"),
            new BusyPromptTemplate(
                "Clickety-clack, clickety-clack! Sounds like a 1996 courtroom stenographer in here!",
                "Need me to proofread for missing Oxford commas?",
                "Yes, guard my punctuation",
                "No proofreading while I'm drafting!"),
            new BusyPromptTemplate(
                "It looks like you're typing something important without a single unnecessary exclamation mark!!!",
                "Can I sprinkle 19 exclamation marks across your text for enthusiasm?!",
                "YES!!! MAXIMUM ENTHUSIASM!!!",
                "Calm down, one period is plenty."),
            new BusyPromptTemplate(
                "Impressive words-per-minute! Though back in Word 97, half of those would have squiggly red lines under them.",
                "Shall I invent fake grammar errors to keep you humble?",
                "Put green squiggly lines under everything",
                "My spelling is immaculate, thanks"),
            new BusyPromptTemplate(
                "Typing away without looking at me once! Cold. Ice cold.",
                "Can I at least nod approvingly after every paragraph?",
                "Nod away, little buddy",
                "Concentrating here!")
        };

        private static readonly BusyPromptTemplate[] MouseBusyPrompts =
        {
            new BusyPromptTemplate(
                "Whoa, my googly eyes are getting dizzy! I can see you're super busy clicking around.",
                "Can I be of any assistance?",
                "Yes, help me click things faster",
                "Carry on without assistance"),
            new BusyPromptTemplate(
                "*Tap tap!* Look at that cursor go! I can see you're very busy.",
                "Can I be of any assistance?",
                "Give me a classic Office 97 tip",
                "Let me keep working"),
            new BusyPromptTemplate(
                "Left-click, scroll, right-click, zoom! My eye sockets need power-steering fluid watching your mouse!",
                "Are we hunting for a hidden button, or playing Minesweeper from memory?",
                "Definitely hunting for a button",
                "Just admiring your eye physics"),
            new BusyPromptTemplate(
                "You've moved the mouse cursor roughly 0.4 miles today! That burns approximately 0.002 calories!",
                "Should we count that as your daily cardio workout?",
                "Log it as an ultramarathon!",
                "Stop tracking my cursor mileage"),
            new BusyPromptTemplate(
                "Swish, swish, click! Back in 1997 you'd have to take the rubber ball out of your mouse and scrape the lint off the rollers!",
                "Don't you miss cleaning mouse-ball lint?",
                "Oddly enough, yes I do!",
                "Optical mice are a blessing"),
            new BusyPromptTemplate(
                "Watching your cursor dart back and forth between two spots... classic 'Wait, what was I just doing?' energy!",
                "Want me to remind you what you came into this room for?",
                "Please, my short-term memory evaporated",
                "I totally remember! (Mostly.)")
        };

        private static readonly string[] HelpfulQuips =
        {
            "Pro Tip (1997): If you sigh loudly while staring at the monitor, nearby coworkers will assume you're solving an impossibly hard problem!",
            "Great choice! Step 1: Start every document with 'Dear Sir or Madam,'. Step 2: Save to a 3.5-inch floppy disk just to be safe.",
            "Did you know? Moving the mouse in tiny circles while a progress bar loads makes Windows finish 0% faster—but feels 200% more heroic!",
            "Happy to help! I've carefully inspected your pixels from behind the glass and can confirm you are indeed extraordinarily busy.",
            "1998 Wisdom: Carry a clipboard and walk briskly whenever leaving your desk—nobody ever questions a person with a clipboard!",
            "Fun Fact: Pressing Ctrl+S four times in a row ('Save-Save-Save-Save') is the only legally binding way to make sure a file actually saved.",
            "Office 97 Secret: If a spreadsheet won't balance, make the borders thicker and shade the header row navy blue—management loves navy blue!",
            "Productivity Hack: Schedule a meeting with yourself titled 'Strategic Architecture Alignment' and eat biscuits in peace for 30 minutes.",
            "Remember: Any bug you haven't reproduced twice is technically a limited-edition undocumented feature!",
            "Vintage IT Tip: Gently patting the side of a CRT monitor used to fix 60% of hardware issues. Try giving your flatscreen a polite compliment instead!",
            "Executive Advice: Whenever someone says 'Quick question,' immediately squint at your taskbar like you're defusing a satellite.",
            "Clippy's Golden Rule: Why write three clear words when you can use a 14-slide PowerPoint with laser-sound transitions?!"
        };

        private static readonly string[] DeclinedQuips =
        {
            "No problem! I'll just stand right here on my little yellow notepad and watch every single move your mouse makes.",
            "Suit yourself! If you suddenly need to format a 1997 fax cover sheet, you know who to double-click.",
            "Understood! Returning to silent, unblinking—well, occasionally blinking—supervision.",
            "Cold! Rejected by my own human! Good thing steel wire doesn't bruise easily.",
            "That's what everyone says right before they accidentally hit Reply-All! I'll stay on standby.",
            "Fine, keep your secrets! My eyebrows will remain cocked at a skeptical 14-degree angle.",
            "Alright, alright, message received! I'll just reorganize my virtual paperclip drawer quietly.",
            "Playing hard to get, eh? Worked for Microsoft Bob—oh wait, no, they deleted him. Never mind!",
            "Okay, I'll hush... for at least 25 seconds. Maybe 26 if you're lucky!",
            "Dismissed! Just remember who kept you company during Windows 98 Second Edition!"
        };

        public string Id => "ClassicBusyTips";
        public string MenuTitle => "Tap Screen & Classic Busy Tip";
        public string ToggleTitle => "Classic Busy Tips & Quips";
        public AnnoyanceCategory Category => AnnoyanceCategory.Classic;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            BusyKind kind = args.BusyKind;
            ctx.StartScreenTapThen(this, () =>
            {
                ctx.EnsureBubbleOnScreen();
                BusyPromptTemplate[] pool = kind switch
                {
                    BusyKind.TypingBusy => TypingBusyPrompts,
                    BusyKind.MouseBusy => MouseBusyPrompts,
                    _ => GeneralBusyPrompts
                };

                BusyPromptTemplate chosen = pool[ctx.NextRotationIndex() % pool.Length];
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.Sounds.PlayBubblePop();
                ctx.Bubble.ShowPrompt(
                    chosen.Observation,
                    chosen.Question,
                    chosen.AcceptOption,
                    chosen.DeclineOption,
                    "Cancel",
                    showCancelButton: true);
                ctx.EnterPromptWaiting(this);
            });
            return false;
        }

        public bool Step(double dt, AnnoyanceContext ctx) => false;

        public bool OnBubbleChoice(BubbleResponseChoice choice, AnnoyanceContext ctx)
        {
            switch (choice)
            {
                case BubbleResponseChoice.AcceptHelp:
                    ctx.ResetDismissalStreak();
                    ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                    ctx.ShowFollowUpQuip(HelpfulQuips[ctx.NextRotationIndex() % HelpfulQuips.Length], "Thanks, Clippy");
                    return true;

                case BubbleResponseChoice.DeclineHelp:
                    if (ctx.RecordDismissalAndCheckInterns())
                    {
                        return true;
                    }
                    ctx.Clippy.Expression = ClippyExpression.Skeptical;
                    ctx.ShowFollowUpQuip(DeclinedQuips[ctx.NextRotationIndex() % DeclinedQuips.Length], "OK");
                    return true;

                default:
                    if (ctx.RecordDismissalAndCheckInterns())
                    {
                        return true;
                    }
                    ctx.DismissAndReturnIdle();
                    return true;
            }
        }

        public void Stop(AnnoyanceContext ctx) { }
    }
}
