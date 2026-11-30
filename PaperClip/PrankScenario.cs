using System;
using System.Collections.Generic;
using System.IO;

namespace PaperClip
{
    public enum PrankKind
    {
        DeleteRandomFiles,
        FormatHardDisk,
        RestartPc,
        ShredSystem32,
        OverclockCpu,
        DownloadMoreRam,
        RegistryWingdings,
        EmailBrowserHistory,
        AlphabetizeBytes,
        DowngradeWindowsMe,
        ForgotPasswordEncrypt,
        Install42Toolbars
    }

    public sealed class PrankScenario
    {
        public PrankKind Kind { get; }
        public string BubbleObservation { get; }
        public string BubbleQuestion { get; }
        public string YesOptionText { get; }
        public string NoOptionText { get; }
        public string DialogWindowTitle { get; }
        public string DialogHeaderText { get; }
        public string ItemActionLabel { get; }
        public string BsodStopCode { get; }
        public string ClippyApologyObservation { get; }
        public string ClippyApologyDetail { get; }

        public PrankScenario(
            PrankKind kind,
            string bubbleObservation,
            string bubbleQuestion,
            string yesOptionText,
            string noOptionText,
            string dialogWindowTitle,
            string dialogHeaderText,
            string itemActionLabel,
            string bsodStopCode,
            string clippyApologyObservation,
            string clippyApologyDetail)
        {
            Kind = kind;
            BubbleObservation = bubbleObservation;
            BubbleQuestion = bubbleQuestion;
            YesOptionText = yesOptionText;
            NoOptionText = noOptionText;
            DialogWindowTitle = dialogWindowTitle;
            DialogHeaderText = dialogHeaderText;
            ItemActionLabel = itemActionLabel;
            BsodStopCode = bsodStopCode;
            ClippyApologyObservation = clippyApologyObservation;
            ClippyApologyDetail = clippyApologyDetail;
        }

        public static readonly PrankScenario[] All =
        {
            new PrankScenario(
                PrankKind.DeleteRandomFiles,
                "I can see you're being very productive right now, and your drive looks a bit crowded!",
                "Can I delete some files for you at random?",
                "Yes, delete random files immediately",
                "No! Do NOT delete any of my files!",
                "Deleting Files — Local Disk (C:)",
                "Permanently deleting 1,428 randomly chosen files (bypassing Recycle Bin)...",
                "Deleting:",
                "CLIPPY_RANDOM_FILE_PURGE_OOPS (0x0000DEAD)",
                "Oh no!! Look what I've done!!",
                "I only meant to delete the unimportant-looking ones! How was I supposed to know Windows needed ntoskrnl.exe?!"),

            new PrankScenario(
                PrankKind.FormatHardDisk,
                "It looks like you're working hard! Nothing boosts productivity like starting completely from scratch.",
                "Can I format your hard disk (C:) right now?",
                "Yes, wipe my hard drive clean",
                "No! Step away from my hard disk!",
                "Formatting Local Disk (C:) — Quick Wipe Off",
                "Erasing NTFS Master File Table and zeroing sectors on C:\\...",
                "Wiping sector:",
                "CLIPPY_UNSOLICITED_DISK_FORMAT (0xC000021A)",
                "Oh no!! Look what I've done!!",
                "Uh... the good news is you now have LOTS of free disk space! Please don't tell IT it was me!"),

            new PrankScenario(
                PrankKind.RestartPc,
                "I see you have lots of important work open and look super busy!",
                "Can I force-restart your PC without saving anything?",
                "Yes, reboot right this second",
                "No! I haven't saved my work!",
                "Windows Forced Reboot & Unsaved Data Discard",
                "Terminating active applications and unloading critical kernel drivers...",
                "Force-unloading:",
                "CLIPPY_FORCED_REBOOT_CATASTROPHE (0x000000F4)",
                "Oh no!! Look what I've done!!",
                "I pulled the virtual power cord a little too hard! Quick, act natural if anyone walks past your desk!"),

            new PrankScenario(
                PrankKind.ShredSystem32,
                "I noticed C:\\Windows\\System32 has thousands of cryptic .dll files cluttering up your computer!",
                "Can I clean out System32 for you while you work?",
                "Yes, shred System32 for maximum speed",
                "No! Never touch System32!",
                "Clippy Disk Sweep — Purging C:\\Windows\\System32",
                "Removing 'unnecessary' Windows operating system binaries...",
                "Shredding:",
                "SYSTEM32_OPTIMIZED_INTO_OBLIVION (0x0000007E)",
                "Oh no!! Look what I've done!!",
                "Turns out those .dll files actually DID something! On a scale of 1 to 10, how mad are you right now?"),

            new PrankScenario(
                PrankKind.OverclockCpu,
                "Your computer is running at a sensible temperature — what a waste of good silicon!",
                "Can I overclock your CPU to 98.4 GHz and disable the cooling fan?",
                "Yes, crank CPU voltage to 48 Volts!",
                "No! Don't melt my motherboard!",
                "PaperClip '97 Extreme BIOS Overvolt Utility",
                "Bypassing thermal limiters and pumping 48.0V directly into CPU cores...",
                "Overvolting:",
                "CLIPPY_THERMAL_SILICON_MELTDOWN (0x00000124)",
                "Oh no!! Look what I've done!!",
                "Do you smell toast, or is that your processor?! Maybe 48 Volts was slightly ambitious!"),

            new PrankScenario(
                PrankKind.DownloadMoreRam,
                "I see your apps are using memory! Back in 1999 I knew a great trick for that.",
                "Can I download 128 GB of free RAM from shady90swarez.biz?",
                "Yes, download sketchy free RAM!",
                "No! You can't download hardware!",
                "Downloading TotallyLegit_128GB_RAM_Booster_99.exe",
                "Injecting downloaded 'extra RAM' directly into kernel memory space...",
                "Injecting into:",
                "FREE_DOWNLOADED_RAM_WAS_A_TRAP (0x00000050)",
                "Oh no!! Look what I've done!!",
                "Okay, in hindsight, 'TotallyLegit_RAM_Booster_99.exe' might not have been Microsoft-certified!"),

            new PrankScenario(
                PrankKind.RegistryWingdings,
                "The Windows Registry is written in plain boring text with zero artistic flair!",
                "Can I translate your entire System Registry into the Wingdings font?",
                "Yes, Wingdings-ify my Registry!",
                "No! Leave my Registry in English!",
                "Registry Typography Upgrade — Wingdings Edition",
                "Converting HKEY_LOCAL_MACHINE keys into decorative 1997 dingbat symbols...",
                "Translating:",
                "REGISTRY_CONVERTED_TO_WINGDINGS (0x00000074)",
                "Oh no!! Look what I've done!!",
                "Apparently Windows cannot boot from a mailbox, two scissors, and a zodiac sign! Who knew?!"),

            new PrankScenario(
                PrankKind.EmailBrowserHistory,
                "Transparency builds workplace trust, and you've been browsing the web an awful lot!",
                "Can I email your complete browser history to everyone in your contacts?",
                "Yes, CC my boss and my grandma!",
                "NO!! DO NOT SEND THAT!!",
                "PaperClip '97 Mass Transparency Mailer ( port 25 )",
                "Compressing 14,892 browser history entries & attaching to Reply-All...",
                "Packaging:",
                "EMERGENCY_CRINGE_CONTAINMENT_HALT (0x0000BEEF)",
                "Oh no!! Look what I've done!!",
                "Good news: I crashed the PC right before hitting Send! Honestly, you should be thanking me!"),

            new PrankScenario(
                PrankKind.AlphabetizeBytes,
                "I peeked at your hard drive and all your 1s and 0s are completely out of order!",
                "Can I sort every byte on your disk neatly with all the 0s first and 1s last?",
                "Yes, tidy up my binary digits!",
                "No! That's not how data works!",
                "PaperClip '97 OCD Binary Tidy-Up",
                "Sorting 512,110,190,592 bytes into two neat piles of 0s and 1s...",
                "Sorting bits in:",
                "BINARY_SORTED_INTO_GIBBERISH (0x0000007A)",
                "Oh no!! Look what I've done!!",
                "All your 0s look SO neat lined up together, even if none of your programs work anymore!"),

            new PrankScenario(
                PrankKind.DowngradeWindowsMe,
                "Modern Windows is way too stable — I miss the adrenaline rush of the year 2000!",
                "Can I downgrade your operating system to Windows Millennium Edition (Me)?",
                "Yes, take me back to the year 2000!",
                "No! Anything but Windows Me!!",
                "Windows Millennium Edition (Build 4.90.3000) Downgrade Wizard",
                "Replacing modern 64-bit NT kernel with authentic 16-bit DOS/WinME files...",
                "Replacing:",
                "AUTHENTIC_WINDOWS_ME_EXPERIENCE (0x00002000)",
                "Oh no!! Look what I've done!!",
                "Hey, wait—crashing within 4 seconds means the Windows Me downgrade worked PERFECTLY!"),

            new PrankScenario(
                PrankKind.ForgotPasswordEncrypt,
                "You can never be too careful about cybersecurity while working!",
                "Can I encrypt your entire C: drive with a 400-digit password I'll immediately forget?",
                "Yes, lock me out forever!",
                "No! Write the password down first!",
                "PaperClip '97 Military-Grade Unrecoverable Encryption",
                "Scrambling user & system files with random unrecorded cipher key...",
                "Encrypting:",
                "CLIPPY_FORGOT_THE_CIPHER_KEY (0x0000LOCK)",
                "Oh no!! Look what I've done!!",
                "Let's see... the password started with 'Q'... or maybe '7'... or was it a smiley face?! Uh oh."),

            new PrankScenario(
                PrankKind.Install42Toolbars,
                "Look at all that wasted vertical space in your windows — barely any search bars!",
                "Can I install 42 vintage 2002 browser & desktop toolbars for you?",
                "Yes, fill 90% of my screen with toolbars!",
                "No! No BonziBuddy or AskJeeves bars!",
                "MegaToolbar Pack 2002 — Express Bundle Installer",
                "Installing WeatherBug, CursorMania, BonziHelper & 39 coupon toolbars...",
                "Hooking:",
                "TOOLBAR_STACK_OVERFLOW_BONZI_WIN (0x00002002)",
                "Oh no!! Look what I've done!!",
                "Toolbar #39 picked a fight with Toolbar #41 over who gets to hijack your homepage!")
        };

        /// <summary>
        /// Strictly READ-ONLY filename sampler: gathers real path strings from disk solely to display
        /// convincing filenames in the fake progress dialog. Never opens, modifies, or touches any file.
        /// </summary>
        public static IReadOnlyList<string> CollectHarmlessDisplayPaths()
        {
            List<string> collected = new List<string>(48);

            EnumerationOptions safeOptions = new EnumerationOptions
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = true,
                MaxRecursionDepth = 2,
                AttributesToSkip = FileAttributes.ReparsePoint
            };

            string[] candidateRoots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            };

            foreach (string root in candidateRoots)
            {
                if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                {
                    continue;
                }

                int countFromRoot = 0;
                foreach (string filePath in Directory.EnumerateFiles(root, "*.*", safeOptions))
                {
                    collected.Add(filePath);
                    countFromRoot++;
                    if (countFromRoot >= 10 || collected.Count >= 24)
                    {
                        break;
                    }
                }

                if (collected.Count >= 24)
                {
                    break;
                }
            }

            string sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
            if (!string.IsNullOrWhiteSpace(sys32) && Directory.Exists(sys32))
            {
                EnumerationOptions flatOptions = new EnumerationOptions
                {
                    IgnoreInaccessible = true,
                    RecurseSubdirectories = false
                };

                int sysCount = 0;
                foreach (string sysFile in Directory.EnumerateFiles(sys32, "*.dll", flatOptions))
                {
                    collected.Add(sysFile);
                    sysCount++;
                    if (sysCount >= 12)
                    {
                        break;
                    }
                }
            }

            collected.Add(@"C:\Windows\System32\ExplorerFrame.dll");
            collected.Add(@"C:\Windows\System32\user32.dll");
            collected.Add(@"C:\Windows\System32\kernel32.dll");
            collected.Add(@"C:\Windows\System32\drivers\volmgr.sys");
            collected.Add(@"C:\Windows\System32\hal.dll");
            collected.Add(@"C:\Windows\System32\ntoskrnl.exe");

            return collected;
        }
    }
}
