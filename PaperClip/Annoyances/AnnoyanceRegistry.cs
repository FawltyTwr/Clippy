using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// Single source of truth for all Clippy annoyance modules.
    /// To add a brand-new annoyance in the future, create one class implementing <see cref="IAnnoyanceModule"/>
    /// and add one line to <see cref="CreateAllModules"/> — menus, tray items, settings, and auto-rotation update automatically!
    /// </summary>
    internal sealed class AnnoyanceRegistry
    {
        private readonly List<IAnnoyanceModule> _modules;
        private readonly Dictionary<string, IAnnoyanceModule> _byId;
        private readonly List<string> _autoRotationIds;

        public AnnoyanceRegistry()
        {
            _modules = CreateAllModules();
            _byId = _modules.ToDictionary(m => m.Id, StringComparer.OrdinalIgnoreCase);
            _autoRotationIds = _modules.Where(m => m.IncludeInAutoRotation).Select(m => m.Id).ToList();
        }

        public IReadOnlyList<IAnnoyanceModule> All => _modules;
        public IReadOnlyList<string> AutoRotationIds => _autoRotationIds;
        public IEnumerable<string> AllIds => _modules.Select(m => m.Id);

        public IAnnoyanceModule? FindById(string id)
            => _byId.TryGetValue(id, out IAnnoyanceModule? module) ? module : null;

        private static List<IAnnoyanceModule> CreateAllModules()
        {
            return new List<IAnnoyanceModule>
            {
                // 1. Classic Office 97 Core
                new GraffitiSprayAnnoyance(),
                new BossGameAnnoyance(),
                new DangerousBsodAnnoyance(),
                new WindowSnoopingAnnoyance(),
                new CursorStalkingAnnoyance(),
                new AfkSnoringAnnoyance(),
                new ClassicBusyTipsAnnoyance(),
                new DadJokeAnnoyance(),

                // 2. Retro 90s Hardware & Windows Nostalgia
                new DialUpModemAnnoyance(),
                new CrtDegaussAnnoyance(),
                new SolitaireCascadeAnnoyance(),
                new Win98DefragAnnoyance(),
                new FireworksAnnoyance(),
                new ShatterScreenAnnoyance(),
                new DotMatrixReceiptAnnoyance(),
                new RetroPopupAdsAnnoyance(),
                new EtchASketchAnnoyance(),

                // 3. Screen-Glass & Cursor Shenanigans
                new DecoyCursorSwarmAnnoyance(),
                new FoggyBreathDoodleAnnoyance(),
                new ClimbScreenFallAnnoyance(),
                new MagnifierInspectAnnoyance(),
                new LaserPointerAnnoyance(),
                new FountainPenInkAnnoyance(),
                new ScreenEraserWiringAnnoyance(),
                new SlidingTilePuzzleAnnoyance(),
                new JigsawPuzzleScatterAnnoyance(),
                new FlySwarmSwatAnnoyance(),
                new DartThrowAnnoyance(),
                new FlamethrowerMeltAnnoyance(),
                new AquariumFloodAnnoyance(),
                new DesktopGravityAnnoyance(),

                // 4. Corporate & Chaos
                new ClipboardCriticAnnoyance(),
                new ClippyInternsAnnoyance(),
                new PerformanceStampAnnoyance(),
                new WireMorphsAnnoyance(),
                new PaintballGunAnnoyance(),
                new PeashooterBalloonsAnnoyance(),
                new ConfettiCannonAnnoyance(),
                new SnowGlobeAnnoyance(),
                new TerminatorAiAnnoyance(),
                new CigarScreenFireAnnoyance(),
                new SweatbandEdgeJogAnnoyance(),
                new TaskbarVolumeMeddlingAnnoyance(),
                new ClippyPartyAnnoyance(),
                new UfoAbductionAnnoyance(),
                new ArcadeClawMachineAnnoyance(),
                new LeafBlowerChaosAnnoyance(),

                // 5. Wizard Clippy Spells (Starry Hat, Flowing White Beard & Sparking Wand!)
                new WizardFrostbitusAnnoyance(),
                new WizardBubblificusAnnoyance(),
                new WizardToadificusAnnoyance(),
                new WizardUpsidedownusAnnoyance(),
                new WizardTempestusAnnoyance(),
                new WizardSpotlightusAnnoyance(),
                new WizardHypnoticusAnnoyance(),
                new WizardRuneRainAnnoyance(),
                new WizardBackfirusAnnoyance()
            };
        }
    }
}
