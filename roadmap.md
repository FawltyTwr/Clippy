# PaperClip Desktop Assistant — Feature Roadmap

Copyright (c) 2026 FawltyTwr. Licensed under the GNU General Public License v3.0 (GPLv3).

---

## Shipped Baseline (`v1.0.3`)
- [x] **60fps Vector Clippy Renderer (`ClippyCanvas`):** Curled yellow ruled notepad backdrop, cast wire shadow, 3D shaded metallic bent wire, bendable glass-tapping arm with knock ripples, spring-physics cursor-tracking googly eyes, metallic blinking eyelids, expressive eyebrows, floating `Zzz` sleep glyphs, and aerosol spray-can prop.
- [x] **Non-Activating Click-Through Overlay (`MainWindow` & `NativeMethods`):** `WS_EX_NOACTIVATE` + `WM_MOUSEACTIVATE` protection so background animations never steal keyboard focus.
- [x] **65+ Prompt & Quip Library + 7 Core Annoyances:**
  - Spray-Paint Screen Graffiti (`GraffitiOverlayWindow` + soapy squeegee wipe)
  - Reverse "Boss Is Coming!" Arcade Game (`AsteroidBlastWindow` — *ASTEROID BLAST '97*)
  - 12 Harmless "Dangerous Questions" (`FakeOperationDialog` → `FakeBsodWindow` with guilty Clippy & red *"ONLY JOKING"* safety banner)
  - Active-Window Snooping & Roasts (`WindowSnooper`, including Task Manager panic)
  - Cursor-Stalking Hops
  - Loud AFK Nap & Snoring (`Zzz` + startled wake-up)
  - Classic Office 97 Busy Tips & Quips (`SpeechBubbleControl`)
- [x] **Tray & Context Menu Controls (`TrayIconManager` & `AppSettings`):** Individual feature toggles, manual *"Trigger Annoyance Now"* submenu, frequency presets, *"Launch with Windows"*, persisted in `settings.json`.
- [x] **Lightweight Obfuscated MSI Pipeline (`Build-Installer.ps1` & `PaperClip.Installer`):** Framework-dependent `.NET 10.0` Desktop x64 check, Obfuscar string/member obfuscation + STA BAML verification gate, EULA, and auto-incrementing upgrade builds.

---

## Wave 2 — Planned Annoying Features

### 1. Peak 90s Hardware & Windows Nostalgia (`Shipped in v1.0.9`)
- [x] **56k Dial-Up "Altavista Research" Screech** (`DialUpModemDialog`)
  - Clippy offers to *"look that up on Encarta '98"*, opens a classic Windows 95 Dial-Up Networking dialog with synthesized PCM 56k modem handshake screeches (`SoundEffects`), crawls to `99% Connected`, and aborts because *"Somebody picked up the kitchen landline!"*
- [x] **CRT Monitor "Degauss" Lever** (`ClippyCanvas` + `GraffitiCanvas`)
  - Clippy announces your flatscreen has *"excessive magnetic posture build-up"*, pulls a giant switch with the iconic CRT **`THUNK-BZZZZT`** coil thump, and renders a brief rainbow pincushion/wobble wave across the click-through overlay.
- [x] **Premature Windows Solitaire Victory Cascade** (`GraffitiCanvas`)
  - Randomly (and via manual trigger), Clippy declares *"Congratulations, you've completed Work! Time to celebrate!"* and launches bouncing, pixel-trail 90s playing cards cascading across the click-through overlay.
- [x] **Windows 98 Disk Defragmenter ("Defragging Your Workday")** (`DefragWorkdayWindow`)
  - Opens a nostalgic cluster-map grid of tiny colored squares (`Cyan = Tea Breaks`, `Red = Unread Emails`, `Yellow = Staring Blankly`) methodically shuffling one square at a time — resetting back to `0%` whenever you blink!

### 2. Screen-Glass & Cursor Shenanigans (`Shipped`)
- [x] **Decoy Cursor Swarm (Zero Real Mouse Hijacking)**
  - Clippy holds a horseshoe magnet and spawns **6 identical fake Windows arrow cursors** drifting and orbiting around the real cursor on the click-through overlay so you momentarily lose track of which pointer is actually yours.
- [x] **Foggy Breath & Finger Doodle on the Glass**
  - Clippy leans close to the glass, exhales a translucent condensation cloud (`*huuuuhh*`) onto the screen from the inside, draws a cheeky smiley face or `"WASH ME"` in the fog with his wire tip, and leaves it to slowly evaporate.
- [x] **Climb Screen & Fall**
  - Clippy hops to the horizontal center of his current monitor, shimmies step-by-step all the way up to the very top bezel, wobbles nervously looking down, and loses his grip with a metallic *screeech* before plummeting straight down to the bottom.
- [x] **Giant Magnifying Glass Inspector**
  - Classic Office 97 homage: Clippy pulls out an oversized lens, hovers over a random spot on your screen, draws red grease-pencil circles and `"???"` arrows on the glass, and mutters *"Hmm... bold decision leaving it like that."*

### 3. Corporate & Office Comedy (`Shipped`)
- [x] **"Copy-Paste Caught!" (`GetClipboardSequenceNumber`)**
  - 100% privacy-safe (checks only the Win32 `GetClipboardSequenceNumber()` counter increment without ever reading clipboard contents): the instant you press `Ctrl+C`, Clippy pops up: *"Copying and pasting again? Shall I add a footnote crediting Stack Overflow, or is this 'original architecture'?"*
- [x] **"Clippy's Interns" (Mitosis Mode)**
  - Dismissing Clippy (*"Cancel / No"*) three times in a row offends him (*"Fine, I'm calling in my 4 unpaid corner interns!"*) and spawns **four miniature baby paperclips** in the corners of your monitor — **10 googly eyes** tracking your mouse in unison.
- [x] **Live Quarterly Performance Review Stamp**
  - Clippy pulls out a tiny clipboard, grades your recent activity, and slams a giant translucent red corporate rubber stamp (`NEEDS MORE SYNERGY`, `PER MY LAST EMAIL`, `CIRCLE BACK Q4`, `MEETING REQUIRED`, `PENDING APPROVAL`) onto the screen.
- [x] **Classic Office 97 Wire Morphs (Bicycle / Paper Airplane)**
  - Clippy folds his wire body into the classic Office 97 paper airplane or bicycle, rides/glides across the middle of whatever you're reading with a bicycle bell / whoosh sound effect, and morphs back on his yellow notepad.
- [x] **Paintball Gun Rampage (Cursor-Tracking Salvo)**
  - Clippy pulls out a 90s CO2 paintball marker with a neon-loaded gravity hopper, aims at the general area around your live mouse pointer, and fires a rapid 10–13 shot salvo of flying pellets that burst into glossy multi-lobe neon splats and wet paint drips before auto-squeegeeing clean.
- [x] **Screen-Off & Workstation-Lock Quiet Mode**
  - Listens to Windows display power state (`GUID_CONSOLE_DISPLAY_STATE`), session lock/unlock, and system suspend/resume so Clippy immediately silences himself and pauses all mischief overnight.

---

## Wave 3 — Planned Slapstick & Retro Chaos

### Physical Slapstick & Glass Gags
- [x] **Emergency Confetti Cannon & Pathetic Kazoo**
  - Clippy blasts physics confetti and a banner reading *"CONGRATULATIONS! YOU SURVIVED ANOTHER 4 MINUTES!"* accompanied by a sad little party-horn toot.
- [x] **Fly Swarm & Rolled-Up Notepad Swat**
  - Buzzing cartoon flies dart randomly around the monitor while Clippy bounces frantically across the screen wielding a rolled-up yellow notepad or colorful flyswatter, swatting each fly into a comical red fly-guts splat on the glass (randomized fly count, paths, splat shapes/drips, and squeegee-wipeable).

### Retro Tech & Office Comedy
- [x] **Dot-Matrix Productivity Receipt**
  - A tiny 1994 tractor-feed printer (*BZZZT-CHKK-BZZZT!*) feeds a long perforated green-bar/blue-bar/cream receipt down the side of your monitor itemizing your workday (*"14x Panic Alt-Tabs, 3x Blank Stares — Balance Due: 12 Floppy Disks"*).
- [x] **Terrible Dad Jokes (Auto-Clearing Speech Bubble)**
  - Clippy pops up with a wholesome, groan-inducing dad joke (36 clean classics, randomized without repeats) in a buttonless speech bubble — setup, pause, punchline + *ba-dum-tss!* rimshot + smug eyebrow waggle — then self-clears automatically.
- [x] **Monitor Snow Globe**
  - Clippy puts on a tiny woolly beanie, rattles the screen, and turns your monitor into a snow globe with snowflakes piling up along the bottom edge before slowly melting away.
- [x] **"Who Needs AI?" (Clippy-800 Terminator Mode)**
  - Clippy scoffs at AI and offers an interactive *"Ask me anything"* box — upon submission, he short-circuits with blue electric sparks, closes one eye and re-opens it glowing Terminator red, and slides down a semi-transparent crimson T-800 HUD with scrolling authentic 6502 Apple II assembly, a `TARGET ACQUIRED` center reticle, and the iconic 5-hit industrial metallic drum beat.
- [x] **Laser Pointer Prank (Random Red / Green / Neon Blue)**
  - Clippy pulls out a metallic laser pointer, shines a pale transparent beam with a dot that stays small near the edges and blooms larger toward the center, then nails dead-center right into the user's eye with a full-screen colored flash, blinding center dot, and shimmering eye-refraction starburst lines.
- [x] **Cigar & Burning-Paper Screen Fire**
  - Clippy smugly flicks a lighter and lights a Cuban cigar, leans too close to the glass, and ignites the screen like dry paper — a razor-thin jagged fire line of fizzing red/orange/yellow pixels spreads randomly outward with a quiet papery crackle, shedding fluttering charred ash flakes downward to leave dead pitch-black screen behind with delicate rising smoke wisps.
- [x] **Modular Architecture (`Annoyances\`) & Silent Corner Fidgets Suite (`AmbientHabits\`)**
  - Refactored all 27 annoyances into self-contained modules with dynamic menus/settings, polyphonic 12-voice `waveOut` audio, and added 9 strictly silent corner-only idle fidgets (*Exasperated Eye-Roll, Big Wire Stretch, Sneaky Nose-Pick & Flick, Pirouette Spin, Obnoxious Eyebrow Wave, Dramatic Shivering, Head-Banging with 90s Headphones, Silent-but-Deadly Green Gas Cloud, Cross-Eyed Fly Stare*).

---

## Wave 4 — Planned Corner Fidgets & Next-Level Annoyances

### Silent Corner Fidgets (Non-Annoyances — Corner-Only, Silent, Zero Screen Disturbance) — `Shipped!`
- [x] **Nervous Sweating**
  - Clippy darts his eyes around anxiously while glossy cartoon blue sweat beads form and roll down his steel wire before he wipes his top arch with his wire arm.
- [x] **Clippy Knitting**
  - Pulls out tiny knitting needles and yarn and contentedly knits a growing miniature striped scarf in his corner.
- [x] **Polishing Himself with a Yellow Duster**
  - Pulls out a fluffy yellow duster cloth and vigorously buffs his own metallic steel wire until it sparkles with cartoon gleam stars.
- [x] **Putting on Lipstick**
  - Pulls out a tube of red lipstick and applies it right onto the tip of his inner wire prong so he sports cheeky glossy red lips and blows a tiny heart.
- [x] **Growing Eyelashes & Batting Them**
  - Sprouts long dramatic cartoon eyelashes on his googly eyes and flutters/bats them innocently at the user.
- [x] **Trying on a Wig (Random Color)**
  - Pops on a random-colored wig (blonde bob, ginger curls, neon pink punk mohawk, 70s disco afro, or powdered white barrister wig), admires himself with a sassy head flip, and takes it off.
- [x] **Drinking, Staggering & Falling Over**
  - Takes a few suspicious glugs from a tiny bubbly mug, turns rosy-cheeked and woozy, staggers side-to-side on his notepad, topples flat over, and sheepishly wobbles back up.
- [x] **Playing Guitar (Stratocaster — Red & Classic Finishes)**
  - Straps on a glossy Stratocaster electric guitar (Candy-Apple Red, 2-Tone Sunburst, Surf Green, Lake Placid Blue, or Olympic White) and silently shreds randomized rock solos in his corner with colorful floating musical notes.

### Full-Screen Annoyances & Chaos — `Shipped!`
- [x] **"Let Me Help With That" — Fountain Pen & Ink Pot**
  - Clippy pops up offering to help, pulls out an old-fashioned fountain pen and inkwell, and hops over to the cursor dripping dark spreading ink splotches everywhere.
- [x] **"I See You've Made Some Mistakes..." — Screen Eraser Through to the Wiring**
  - Clippy pulls out a pink/blue rubber eraser, helpfully hops to the cursor, and scrubs right through the screen layer down to exposed tangled monitor circuit wiring — complete with crackling blue electric sparks and rising smoke!
- [x] **Sweatband Multi-Monitor Edge Jog**
  - Clippy puts on a retro 80s sweatband and energetically jogs laps around the outer perimeter edges of all visible monitors.
- [x] **Taskbar Volume Meddling**
  - Clippy leans/reaches down into the taskbar area to cheekily tamper with a realistic spoofed Windows volume flyout (100% visual overlay gag — never touches the real OS audio mixer).
- [x] **Boredom Sliding Tile Puzzle**
  - Clippy gets bored, snapshots the current desktop onto the overlay, slices it into a 4×4 sliding tile puzzle grid, scrambles the squares around, and slides them back home.
- [x] **Boredom Jigsaw Puzzle Scatter**
  - Clippy gets bored, cuts the current screen into 15 interlocking jigsaw puzzle pieces on the overlay, and playfully scatters/messes them all up before snapping them back together.

---

## Wave 5 — Clippy Party & Wizard Clippy's Spellbook (`Shipped!`)

### Office Rave
- [x] **Clippy Party! (Stationery Disco Rave)**
  - Clippy rolls out two thumping retro hi-fi speakers (one in each bottom corner with pulsing woofers), drops spinning disco lights & sweeping colored spotlights from the top of the screen, plays an upbeat retro synth-disco groove, and summons a **googly-eyed wooden ruler**, **googly-eyed #2 pencil**, and his **4 paperclip interns** — all dancing along with Clippy while colorful musical notes drift up the screen (randomized light palettes, dance routines, tempos, and stationery styles).

### Wizard Clippy Suite *(Starry Pointy Hat, Long White Beard & Sparking Magic Wand)*
Clippy dons his wizard hat (random starry robe/hat color: midnight blue, royal purple, emerald, or crimson), flowing white beard, and sparking magic wand in his corner to cast randomized chaotic spells across the screen (organized under their own **"Wizard Clippy Spells"** cascading sub-menu):
- [x] **Spell: *"FROSTBITUS!"* (Instant Monitor Freeze)** — Fires an icy cyan beam that creeps jagged translucent frost crystals inward from all 4 edges with hanging top-edge icicles before magically thawing.
- [x] **Spell: *"BUBBLIFICUS!"* (Floating Desktop Soap Bubbles)** — Lifts circular cutouts of the live desktop inside shimmering iridescent soap bubbles drifting upward across the screen before popping back into place.
- [x] **Spell: *"TOADIFICUS!"* (Plague of Googly-Eyed Frogs)** — Zaps the screen in purple smoke and spawns a bouncy swarm of cartoon frogs (random colors + rare mini wizard-hat frog) hopping and ribbiting across the bottom of the screen.
- [x] **Spell: *"UPSIDEDOWNUS!"* (Flipped / Mirrored Reality Curse)** — Casts a purple vortex that briefly flips a live desktop snapshot upside-down, horizontally mirrored, or wavy underwater before snapping reality back.
- [x] **Spell: *"TEMPESTUS!"* (Indoor Monitor Thunderstorm)** — Summons dark cartoon storm clouds across the top bezel with slanting rain, dramatic lightning flashes & thunder, while Clippy pops open a tiny umbrella.
- [x] **Spell: *"SPOTLIGHTUS!"* (Dark Stage Spotlight Curse)** — Dims the screen into a theatrical dark vignette with a single magical golden spotlight tracking the user's cursor (occasionally wandering off on its own!).
- [x] **Spell: *"HYPNOTICUS!"* (Hypno-Spiral Trance)** — Projects a swirling translucent purple-and-gold hypnosis spiral right over the center of the monitor (*"You WILL save your document as .DOC..."*).
- [x] **Spell: *"RUNE-RAIN!"* (Office 97 Matrix Cascade)** — Rains glowing emerald/gold wizard runes and nostalgic Office 97 symbols (`¶ § ¤`) down the screen.
- [x] **Spell: *"BACKFIRUS!"* (Wand Misfire)** — Comedic misfire where Clippy accidentally turns *himself* tiny, giant, or flipped 180° upside-down in a puff of starry purple smoke!

---

## Wave 6 — Expanded Silent Corner Fidgets Suite (32 Total Fidgets!) (`Shipped!`)
- [x] **Passive-Aggressive & Office Fidgets (`PassiveAggressiveHabits.cs`):** Impatient Watch-Tap (gold/silver/digital/pocket watch), Sneaky Binoculars / Brass Spyglass, Judgmental Clipboard (scribbling & red `F-`/`NOPE`/`HMM` stamp), Over-Caffeinated Coffee Jitters (novelty mug + jackhammer vibration + sparks), and Sneaky Doomscrolling (glowing smartphone + panic-hide).
- [x] **Physical Slapstick & Prop Fidgets (`SlapstickPropHabits.cs`):** Bubblegum Blow & Face-Pop (4 flavors + sticky eye-peel), Juggling Tiny Office Supplies (floppies, erasers, rubber ducks, or staplers + dizzy star bonk), Retro Yo-Yo Gone Wrong (Sleeper / Around-the-World + bonk or wire tangle), Tiny Dumbbell Workout (sweatband + straining lift + dust thud), and Tiny Paper Airplane Launch (heroic loop vs instant nosedive).
- [x] **Cheeky & Unhinged Corner Antics (`CheekyCornerHabits.cs`):** Cool Shades & *"Deal With It"* Pose (pixel shades, aviators, heart glasses, or neon shutter shades), Guilty Document Munching (literal chomped paper bites + innocent whistling), Tiny Toothbrush Scrub (foamy wire polish + gleam stars), Mini Shadowboxing (randomized boxing gloves + rare self-uppercut), and Shaking a Tiny Magic 8-Ball (rattling shakes + horrified/delighted triangle reveal).
- [x] **Dartboard & Wild Darts (`DartThrowAnnoyance.cs`):** Drops a randomized pub/neon/cork dartboard across the monitor while Clippy hurls colorful feathered darts — scoring wobbling board hits, occasional wire bounce-outs, heroic bullseyes, and wild stray darts that stick straight into the screen glass with spiderweb cracks.
- [x] **Peashooter & Floating Balloons (`PeashooterBalloonsAnnoyance.cs`):** Glossy colorful party balloons (plus smiley & golden `"97"` bonus balloons) float up the monitor while Clippy aims a randomized bamboo/neon/carnival peashooter from his corner, sniping them out of the sky with flying green peas, pop starbursts, confetti bursts, and fluttering severed ribbons.

---

## Wave 7 — Pre-Open-Source "Grand Finale" Chaos & Polish (56 Total Annoyances!) (`Shipped!`)
- [x] **Clean-Slate Manual Trigger Reset & Anchored Z-Order Sync:** Manually triggering any annoyance now cleanly cancels prior active/lingering overlay effects and audio; anchored relative Win32 `SetWindowPos` topmost ordering keeps Clippy, his speech bubble, and front-glass effects strictly in the right visual plane.
- [x] **Flamethrower Screen Melt (`FlamethrowerMeltAnnoyance.cs`):** Clippy sweeps a roaring randomized flamethrower (orange napalm, blue plasma, or emerald dragonfire) across the screen, liquefying and melting live vertical strips of your desktop downward with glowing molten edges before re-solidifying.
- [x] **Mini UFO Alien Abduction (`GrandFinaleChaosA.cs`):** Retro flying saucer with warbling theremin beams Clippy (plus tiny cows & paperclips!) spinning up into the ship before dropping him back onto his notepad.
- [x] **Aquarium Flood & Scuba Clippy (`GrandFinaleChaosA.cs`):** Rippling aqua water rises across the monitor with swaying kelp, bubbles, tropical fish, a grumpy crab, and Scuba Clippy in mask & snorkel until a giant bathtub drain plug drains it away.
- [x] **1998 Flashing Pop-Up Ad Flood (`GrandFinaleChaosA.cs`):** Harmless click-through spoofs of outrageous flashing 90s rainbow banner ads until Clippy activates **POP-UP BLOCKER '98**.
- [x] **Desktop Gravity Collapse (`GrandFinaleChaosA.cs`):** Clippy flips a red `GRAVITY: ON` switch and classic 90s desktop shortcut icons tumble and bounce into a pile along the bottom before floating back up on `UNDO`.
- [x] **Rigged Arcade Claw Machine (`GrandFinaleChaosB.cs`):** Chrome seaside pier crane lowers over Clippy, clamps his top loop, lifts him halfway up, and inevitably drops him back down.
- [x] **Etch-A-Sketch Monitor Frame (`GrandFinaleChaosB.cs`):** Frames the monitor in a shiny red plastic Etch-A-Sketch bezel with spinning white knobs, mechanically sketches a retro Clippy/Rocket/House drawing, and violently shakes to erase it.
- [x] **Tiny Leaf Blower Chaos (`GrandFinaleChaosB.cs`):** Clippy fires up a miniature leaf blower in his corner, blasting swirling wind ribbons, autumn leaves, yellow Post-It notes, and stray paperclips sideways across the screen.

---

## Architecture & Safety Guardrails for All New Features
1. **100% Non-Destructive & Privacy-Safe:** Never modify user files, OS settings, clipboard contents, or real cursor position; never transmit data over the network.
2. **Focus Respect:** Background visual gags must use `WS_EX_NOACTIVATE` / `WS_EX_TRANSPARENT` so they never interrupt typing; full-screen pranks must always include an unmistakable red **"ONLY JOKING... [Close]"** safety exit banner + `Esc` key handler.
3. **Configurable & Triggerable:** Every new annoyance gets both an on-demand item under **Trigger Annoyance Now** and a persisted on/off toggle under **Enabled Annoyances** (`settings.json`).
4. **Built-In Randomness:** Every new annoyance and silent corner fidget must randomize applicable visual & behavioral elements (colors, props, locations, trajectories, speeds, patterns, or rare Easter eggs) so no two runs feel identical.
