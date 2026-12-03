# PaperClip Desktop Assistant 📎

A nostalgic, wildly over-engineered, 100% harmless animated paperclip desktop companion for Windows 10 & Windows 11 — featuring **56 randomized full-screen annoyances**, **32 strictly silent corner fidgets**, **60fps vector art**, **synthesized retro PCM sound effects**, and **full-color vector emojis** in classic Office 97 speech bubbles.

> **Disclaimer:** PaperClip is an independent parody / novelty entertainment project and is **not** affiliated with, endorsed by, or associated with Microsoft Corporation.

| Full-Screen Chaos (*Cigar Screen-Fire*) | Silent Corner Fidget (*Stratocaster Solo*) |
| :---: | :---: |
| <img src="docs/Clippy2.gif" alt="Clippy lighting a cigar and setting the desktop screen on fire" height="240" /> | <img src="docs/Clippy1.gif" alt="Clippy shredding a Surf Green Stratocaster electric guitar on his yellow notepad" height="240" /> |

---

## Download & Install

1. Download the latest **`PaperClipSetup.exe`** from [**GitHub Releases**](https://github.com/FawltyTwr/Clippy/releases/latest).
2. Run **`PaperClipSetup.exe`** — the setup wizard automatically detects whether the [Microsoft .NET 10.0 Windows Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) is installed and downloads & installs it seamlessly if missing.
3. Right-click Clippy (or the system tray icon) to trigger chaos on demand, toggle individual annoyances/categories, adjust frequency, toggle **Play Snoring Sound**, or wipe overlays clean anytime.

> **Note on Windows SmartScreen:** Because PaperClip is an independent, non-commercial open-source hobby project without a paid commercial code-signing certificate yet, Windows SmartScreen may display *"Windows protected your PC"* on first launch. Click **More info → Run anyway** (or verify the release provenance below / build directly from source).

---

## Highlights

- **56 Modular Full-Screen Annoyances** grouped into 5 cascading menus (every single one randomized in colors, timing, props, and behavior!):
  - **Classic Office 97:** Spray-Paint Screen Graffiti, *ASTEROID BLAST '97* Boss Game, 12 Harmless Fake BSODs (*with unmistakable red "ONLY JOKING" exit banner & `Esc` key*), Active-Window Roasts, Cursor-Stalking Hops, AFK Drooling Nap (with optional Snoring Sound), 36 Terrible Dad Jokes, Classic Busy Tips.
  - **Retro 90s Hardware & Tech:** 56k Dial-Up Modem Screech, CRT Monitor Degauss, Windows 95 Solitaire Victory Cascade, Windows 98 Disk Defragmenter, Dot-Matrix Productivity Receipt, 1998 Flashing Pop-Up Ad Flood, Etch-A-Sketch Monitor Frame, Fireworks, Shattered Glass.
  - **Screen-Glass & Cursor Chaos:** Flamethrower Screen Melt, Aquarium Flood & Scuba Clippy, Desktop Gravity Collapse, Dartboard & Wild Darts, Foggy Breath Doodle, Laser Pointer Eye-Flash, Fountain Pen Ink Splotches, Screen Eraser to Exposed Wiring, Sliding Tile & Jigsaw Desktop Puzzles, Fly Swarm Swat, Decoy Cursor Swarm, Climb Screen & Fall, Magnifying Glass Inspector.
  - **Office Pranks & Chaos:** Clippy Party (Stationery Disco Rave!), Mini UFO Alien Abduction, Rigged Arcade Claw Machine, Tiny Leaf Blower Chaos, Peashooter & Floating Balloons, Paintball Gun Rampage, Cigar Burning-Paper Screen Fire, Clippy-800 Terminator HUD, Monitor Snow Globe, Sweatband Multi-Monitor Edge Jog, Spoofed Taskbar Volume Flyout, Clippy's 4 Corner Interns, Wire Morphs, Confetti Cannon, Performance Stamp, Copy-Paste Critic.
  - **Wizard Clippy's Spellbook (9 Spells):** *FROSTBITUS!*, *BUBBLIFICUS!*, *TOADIFICUS!*, *UPSIDEDOWNUS!*, *TEMPESTUS!* (volumetric cumulonimbus storm clouds + forked lightning), *SPOTLIGHTUS!*, *HYPNOTICUS!*, *RUNE-RAIN!*, and *BACKFIRUS!*
- **32 Strictly Silent Corner Fidgets:** From playing a randomized Stratocaster guitar, blowing bubblegum that pops on his face, juggling tiny floppy disks, and doomscrolling a glowing smartphone to wearing pixel *"Deal With It"* shades, chewing on `TAXES.DOC`, and shaking a Magic 8-Ball.
- **Full-Color Vector Emojis in WPF:** Custom zero-dependency OpenType `COLR`/`CPAL` renderer using Windows' built-in `Segoe UI Emoji` font.
- **Focus-Friendly & Overnight-Quiet:** Background overlays use `WS_EX_NOACTIVATE` + `WS_EX_TRANSPARENT` so they never steal typing focus, and Clippy automatically pauses and silences himself on workstation lock, monitor power-off, or system sleep.

---

## Privacy & Safety Guarantee

- **100% Non-Destructive:** PaperClip **never** deletes, encrypts, or modifies your files.
- **Zero OS Tampering:** Never changes real Windows settings, volume mixer levels, real mouse cursor position, or wallpaper.
- **Privacy-Safe:** Preferences are stored locally in `%LocalAppData%\PaperClip\settings.json`. PaperClip never reads your clipboard contents (the *"Copy-Paste Caught!"* gag checks only Win32 `GetClipboardSequenceNumber()` integer increments), never records keystrokes, and transmits **zero** telemetry. The only outbound network request is a version check against the public GitHub Releases API (`api.github.com/repos/FawltyTwr/Clippy/releases/latest`), which can be toggled off anytime via **Check for Updates Automatically** in the right-click or system tray menu.

---

## Building From Source

### Prerequisites
- Windows 10/11 (x64)
- [.NET 10.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- PowerShell 7 (`pwsh`) for installer packaging via WiX Toolset v5

### Build & Run
```powershell
dotnet build PaperClip\PaperClip.csproj -c Debug
dotnet run --project PaperClip\PaperClip.csproj
```

### Publish a New Release via GitHub Actions
```powershell
# Auto-bumps version, verifies Release build, commits, tags vX.Y.Z, and pushes to GitHub
.\Publish-Release.ps1 -Message "Your release notes"
```

---

## Build Transparency & Verification

Every `PaperClipSetup.exe` release is compiled transparently from tagged commits in this public repository via [GitHub Actions](.github/workflows/release-msi.yml), accompanied by a **`PaperClipSetup.exe.sha256`** checksum and cryptographic SLSA build provenance attestation:

```powershell
# Verify SHA-256 hash in PowerShell
Get-FileHash .\PaperClipSetup.exe -Algorithm SHA256

# Verify cryptographic GitHub Actions build provenance (via GitHub CLI)
gh attestation verify .\PaperClipSetup.exe --repo FawltyTwr/Clippy
```

---

## License

Licensed under the **GNU General Public License v3.0 (GPLv3)** — see the `LICENSE` file for full terms. Provided strictly **"AS IS"** without warranty of any kind.
