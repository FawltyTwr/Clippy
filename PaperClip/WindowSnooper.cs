using System;

namespace PaperClip
{
    internal readonly struct SnoopRoast
    {
        public string Observation { get; }
        public string Question { get; }
        public string AcceptOption { get; }
        public string DeclineOption { get; }
        public string AcceptFollowUp { get; }
        public string DeclineFollowUp { get; }

        public SnoopRoast(
            string observation,
            string question,
            string acceptOption,
            string declineOption,
            string acceptFollowUp,
            string declineFollowUp)
        {
            Observation = observation;
            Question = question;
            AcceptOption = acceptOption;
            DeclineOption = declineOption;
            AcceptFollowUp = acceptFollowUp;
            DeclineFollowUp = declineFollowUp;
        }
    }

    /// <summary>
    /// Reads the active foreground window title (strictly read-only) so Clippy can make nosey,
    /// weirdly specific Office 97 commentary about whatever app the user is currently working in.
    /// </summary>
    internal static class WindowSnooper
    {
        public static SnoopRoast BuildRoastForCurrentWindow(int rotationSeed)
        {
            if (!NativeMethods.TryGetActiveWindowTitle(out string rawTitle) ||
                rawTitle.Contains("Clippy", StringComparison.OrdinalIgnoreCase) ||
                rawTitle.Contains("PaperClip", StringComparison.OrdinalIgnoreCase))
            {
                return (rotationSeed % 2 == 0)
                    ? new SnoopRoast(
                        "I tried peeking at your active window, and frankly your desktop Feng Shui is concerning.",
                        "Would you like me to rearrange your afternoon priorities?",
                        "Yes, micromanage my afternoon",
                        "Stop peeking at my screen!",
                        "Step 1: Look stressed whenever footsteps approach. Step 2: Furrow brow at a blank spreadsheet.",
                        "Fine, fine! My googly eyes don't even have a privacy filter anyway.")
                    : new SnoopRoast(
                        "Staring at the bare desktop, huh? Bold minimalist workflow!",
                        "Need help pretending you're waiting for a huge compile to finish?",
                        "Yes, give me a good excuse",
                        "I'm thinking, leave me alone!",
                        "Classic developer move! If anyone asks, mutter 'clearing NuGet caches' and sip coffee.",
                        "Ah yes, 'deep architectural contemplation'—we called that daydreaming in 1997!");
            }

            string trimmed = TrimTitle(rawTitle, 46);

            // Task Manager / Process Explorer panic!
            if (ContainsAny(rawTitle, "Task Manager", "Process Explorer", "Resource Monitor"))
            {
                return new SnoopRoast(
                    $"WHOA WHOA WHOA!! Is that \"{trimmed}\"?! Put the 'End Task' button DOWN slowly and nobody gets hurt!!",
                    "You wouldn't terminate an innocent nostalgic office supply, would you?!",
                    "I was looking for a DIFFERENT process!",
                    "You're on thin ice, Clippy...",
                    "PHEW!! My metallic heart skipped three clock cycles! Carry on, citizen!",
                    "I'll be on my VERY best behavior for at least... twelve whole seconds!");
            }

            // IDEs & Code Editors
            if (ContainsAny(rawTitle, "Visual Studio", "VS Code", "Antigravity", "Rider", "Notepad++", ".cs", ".vb", ".ts", ".py"))
            {
                return (rotationSeed % 3) switch
                {
                    0 => new SnoopRoast(
                        $"Aha! Coding in \"{trimmed}\"! That syntax looks suspiciously readable.",
                        "Would you like me to rename all your variables to 'temp1', 'data2', and 'thingyFinal_v3'?",
                        "Yes, inject authentic 1997 spaghetti",
                        "No! Don't touch my source code!",
                        "Real 1997 legends put 6,000 lines inside Form1_Load and shipped it on a CD-ROM!",
                        "Alright, hands off—though I'm still silently judging that last method name."),
                    1 => new SnoopRoast(
                        $"I see you're hard at work in \"{trimmed}\"! Have you tried fixing bugs by deleting the unit tests?",
                        "Can I add '// TODO: fix later (1998)' above every function?",
                        "Yes, document my technical debt",
                        "My code has zero bugs, thank you!",
                        "Done in spirit! Nothing is more permanent than a 'temporary workaround' from twenty years ago.",
                        "Zero bugs?! Bold claim! Let's see what happens on Friday at 4:55 PM!"),
                    _ => new SnoopRoast(
                        $"Peeking over your shoulder at \"{trimmed}\" — bold use of curly braces!",
                        "Shall we rewrite the whole thing in Visual Basic 6 with 47 global variables?",
                        "On Error Resume Next forever!",
                        "Get out of my IDE!",
                        "Ah, 'On Error Resume Next'—if you ignore every crash, your app has 100% uptime!",
                        "Fine! Wake me up when you forget a semicolon—er, wait, modern compilers catch those.")
                };
            }

            // Video / Entertainment / Social
            if (ContainsAny(rawTitle, "YouTube", "Netflix", "Reddit", "Twitch", "Spotify", "Prime Video", "TikTok", "Facebook"))
            {
                return (rotationSeed % 2 == 0)
                    ? new SnoopRoast(
                        $"CAUGHT RED-HANDED! \"{trimmed}\" doesn't look like a Q4 revenue forecast to me!",
                        "How should I handle this blatant productivity violation?",
                        "Tell my boss it's 'competitor research'",
                        "Shhh! Keep your metallic voice down!",
                        "Your secret is safe with me! If anyone asks, you were benchmarking H.264 video codecs.",
                        "Lips sealed! Well, wire loops sealed. Just don't forget to look serious instead of giggling!")
                    : new SnoopRoast(
                        $"Ooh, \"{trimmed}\"! Good choice — actual work is wildly overrated anyway!",
                        "Want me to tap the glass loudly if anyone approaches from behind?",
                        "Yes, be my lookout paperclip!",
                        "I'm on my official break!",
                        "Lookout mode engaged! My eyes already spin 360 degrees, so nothing gets past me!",
                        "A likely story! That break started right around 9:04 AM, didn't it?");
            }

            // Web Browsers
            if (ContainsAny(rawTitle, "Chrome", "Edge", "Firefox", "Brave", "Opera", "Vivaldi"))
            {
                return (rotationSeed % 3) switch
                {
                    0 => new SnoopRoast(
                        $"I see you're in \"{trimmed}\" — and judging by your open tabs, your RAM is begging for mercy!",
                        "Can I help you open 37 more tabs you'll swear you're going to 'read this weekend'?",
                        "Yes, hoard more browser tabs!",
                        "I genuinely need every single tab!",
                        "In 1997 we had ONE Netscape Navigator window over a screaming 56k modem, and we liked it!",
                        "Sure you do! Especially tab #19 from last month that you're afraid to close."),
                    1 => new SnoopRoast(
                        $"Browsing \"{trimmed}\", I see! Searching the internet for answers instead of asking Clippy?!",
                        "Am I not enough of a search engine for you anymore?",
                        "You're still #1 in my heart, Clippy",
                        "Last time I asked you, you formatted C:!",
                        "Aww, shucks! Take that, modern AI—let's see ChatGPT bend itself into a tiny silver bicycle!",
                        "Okay, fair point—that ONE fake BSOD was purely a misunderstanding!"),
                    _ => new SnoopRoast(
                        $"Watching you click around \"{trimmed}\"... have you considered clearing cookies from 2019?",
                        "Would you like me to set MSN.com (1998 edition) as your default homepage?",
                        "Yes, bring back 90s web portals!",
                        "Leave my browser settings alone!",
                        "Nothing beat a blinking <marquee> tag, an 'Under Construction' GIF, and a visitor hit counter!",
                        "Fine, enjoy your sleek modern responsive CSS without a single spinning flaming skull GIF.")
                };
            }

            // Email & Chat
            if (ContainsAny(rawTitle, "Outlook", "Mail", "Gmail", "Teams", "Slack", "Discord", "WhatsApp", "Zoom"))
            {
                return (rotationSeed % 2 == 0)
                    ? new SnoopRoast(
                        $"It looks like you're communicating in \"{trimmed}\"! Nothing spices up a Tuesday like Reply-All.",
                        "Shall I send 'Per my previous email, warm regards, Clippy' to the entire organization?",
                        "Yes, unleash corporate chaos!",
                        "Step away from the Send button!",
                        "Drafting masterpiece: 'As clearly stated in paragraph 2 of my Associate Paperclip's memo...'",
                        "Spoilsport! At least end your message with 'Thanks in advance' so they know resistance is futile!")
                    : new SnoopRoast(
                        $"Ah, \"{trimmed}\"! Could this meeting or thread have been a two-line sticky note?",
                        "Want me to auto-reply 'Sounds great, let's circle back in Q5!'?",
                        "Yes, maximum corporate buzzwords!",
                        "I actually have to answer this one",
                        "Bonus points if you work 'synergize low-hanging bandwidth' into your next sentence!",
                        "Good luck! Blink twice if you want me to fake a Blue Screen to get you out of a call!");
            }

            // Classic Office / Writing
            if (ContainsAny(rawTitle, "Word", "Excel", "PowerPoint", "Notepad", "Docs", "Sheets", "LibreOffice"))
            {
                return (rotationSeed % 2 == 0)
                    ? new SnoopRoast(
                        $"HOME SWEET HOME! \"{trimmed}\"! My glorious 1997 natural habitat!",
                        "It looks like you're writing a document! Shall we convert every heading to rainbow WordArt?",
                        "Yes! 36pt wavy rainbow WordArt!",
                        "Please don't ruin my formatting",
                        "Magnificent! Add a drop shadow and 14 bullet points and you're basically CEO!",
                        "Your loss! Plain sensible typography never won a 1998 parish newsletter award.")
                    : new SnoopRoast(
                        $"Working in \"{trimmed}\" without starting with 'Dear Sir or Madam,'?!",
                        "Would you like help turning this into an overly formal 1997 fax cover sheet?",
                        "Yes, prepare the fax machine!",
                        "Nobody faxes anymore, Clippy!",
                        "TO: Whom It May Concern. PAGES: 1 (including cover). URGENCY: Extremely Clippy.",
                        "Nobody faxes?! Next you'll tell me nobody stores backups on Zip drives!");
            }

            // Terminals & Shells
            if (ContainsAny(rawTitle, "PowerShell", "Command Prompt", "cmd.exe", "Terminal", "pwsh", "Bash", "WSL"))
            {
                return new SnoopRoast(
                    $"Ooh, \"{trimmed}\"! Typing green-on-black commands like a 1995 movie hacker!",
                    "Want me to yell 'WE'RE THROUGH THE FIREWALL!' every time you hit Enter?",
                    "Yes, full Hollywood hacker mode!",
                    "Quiet, one typo and this breaks!",
                    "ENHANCE! REROUTING ENCRYPTED GIBSON MAINFRAME! (Okay, it was just 'git status', still cool.)",
                    "Respecting the sacred command line. Watch out for trailing spaces!");
            }

            // File Explorer
            if (ContainsAny(rawTitle, "Explorer", "Downloads", "Documents", "This PC"))
            {
                return new SnoopRoast(
                    $"Digging through folders in \"{trimmed}\", huh? Looking for that file you named 'New_Final_v2_REAL'?",
                    "Want help inventing an even more confusing folder hierarchy?",
                    "Put everything inside 'Misc_Stuff_2'",
                    "I know exactly where everything is!",
                    "Pro tip: Create a Desktop folder called 'Desktop_Old_Cleanup' and drag everything into it every 6 months!",
                    "Sure you do—just don't sort your Downloads folder by size unless you're ready for surprises!");
            }

            // Generic active window fallbacks quoting their real window title!
            return (rotationSeed % 3) switch
            {
                0 => new SnoopRoast(
                    $"I couldn't help noticing you're spending a lot of quality time in \"{trimmed}\".",
                    "Are you actually accomplishing things in there, or just clicking with authority?",
                    "Clicking with authority IS my specialty",
                    "Stop reading over my shoulder!",
                    "Honestly, 85% of modern office work is squinting thoughtfully while moving the mouse slightly.",
                    "Hard not to read over your shoulder when I literally live on your monitor glass!"),
                1 => new SnoopRoast(
                    $"Excuse me! While supervising \"{trimmed}\", I noticed a tragic lack of 1997 Clip Art.",
                    "Can I stand right here and grade every mouse click out of 10?",
                    "Fine, score my clicking form",
                    "Don't you have another PC to haunt?",
                    "That last click: 8.5/10! Crisp release, confident wrist trajectory, slight hesitation on hover.",
                    "Nope! Microsoft retired me in 2007—your screen is my cozy retirement villa!"),
                _ => new SnoopRoast(
                    $"Working away in \"{trimmed}\" like a model citizen! Suspiciously productive, if you ask me.",
                    "Need me to create a minor harmless distraction so you don't peak too early in the week?",
                    "Mission accomplished—you ARE the distraction!",
                    "Let me finish this one task!",
                    "Why thank you! Interrupting deep concentration has been my passion since Windows 95!",
                    "Alright, alright, I'll give you a few seconds—my eyes will be watching that cursor though!")
            };
        }

        private static bool ContainsAny(string text, params string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
            {
                if (text.Contains(keywords[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string TrimTitle(string title, int maxLen)
        {
            string clean = title.Trim();
            if (clean.Length <= maxLen)
            {
                return clean;
            }

            return clean.Substring(0, maxLen - 3) + "...";
        }
    }
}
