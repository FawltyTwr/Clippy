using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PaperClip.Annoyances
{
    // =========================================================================
    // SPELL 4: "UPSIDEDOWNUS!" — Flipped / Mirrored / Underwater Reality Curse
    // =========================================================================
    internal sealed class UpsidedownusOverlayEffect : IOverlayEffect
    {
        private const double TotalDuration = 5.6;
        private BitmapSource? _snapshot;
        private int _curseMode; // 0 = 180° Upside-Down, 1 = Horizontal Mirror, 2 = Wavy Underwater Warp
        private double _elapsed;
        private bool _isActive;

        public string EffectId => "WizardUpsidedownus";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 88;
        public string CurseLabel => _curseMode == 0 ? "upside-down" : (_curseMode == 1 ? "mirror-reversed" : "wobbly underwater");

        public void Begin(BitmapSource snapshot, Random rng)
        {
            _snapshot = snapshot;
            _curseMode = rng.Next(3);
            _elapsed = 0.0;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;
            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive || _snapshot == null) return;

            double enter = OverlayDrawUtil.SmoothStep(_elapsed / 0.72);
            double exit = _elapsed > TotalDuration - 0.80 ? 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 0.80)) / 0.80) : 1.0;
            double factor = enter * exit;
            if (factor <= 0.01) return;

            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(235 * factor), 20, 12, 34)), null, new Rect(0, 0, width, height));

            if (_curseMode == 0)
            {
                // Smooth 180-degree spin upside-down!
                double angle = 180.0 * factor;
                double scale = 1.0 - Math.Sin(factor * Math.PI) * 0.16;
                TransformGroup tg = new TransformGroup();
                tg.Children.Add(new ScaleTransform(scale, scale, width * 0.5, height * 0.5));
                tg.Children.Add(new RotateTransform(angle, width * 0.5, height * 0.5));
                dc.PushTransform(tg);
                dc.DrawImage(_snapshot, new Rect(0, 0, width, height));
                dc.Pop();
            }
            else if (_curseMode == 1)
            {
                // Horizontal mirror flip!
                double sx = 1.0 - 2.0 * factor;
                if (Math.Abs(sx) < 0.04) sx = sx < 0 ? -0.04 : 0.04;
                dc.PushTransform(new ScaleTransform(sx, 1.0, width * 0.5, height * 0.5));
                dc.DrawImage(_snapshot, new Rect(0, 0, width, height));
                dc.Pop();
            }
            else
            {
                // Wobbly underwater arcane ripple (sliced into horizontal shimmering bands!)
                const int bands = 18;
                double bandH = height / bands;
                for (int b = 0; b < bands; b++)
                {
                    double y = b * bandH;
                    double shiftX = Math.Sin(_elapsed * 5.2 + b * 0.55) * 26.0 * factor;
                    RectangleGeometry clip = new RectangleGeometry(new Rect(0, y, width, bandH + 1.0));
                    clip.Freeze();
                    dc.PushClip(clip);
                    dc.PushTransform(new TranslateTransform(shiftX, 0.0));
                    dc.DrawImage(_snapshot, new Rect(0, 0, width, height));
                    dc.Pop();
                    dc.Pop();
                }
                dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(52 * factor), 64, 188, 255)), null, new Rect(0, 0, width, height));
            }

            // Magical violet border aura while reality is warped
            dc.DrawRectangle(null, OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(175 * factor), 186, 86, 255), 8.0), new Rect(4, 4, Math.Max(10, width - 8), Math.Max(10, height - 8)));
        }

        public void Clear()
        {
            _snapshot = null;
            _isActive = false;
        }
    }

    internal sealed class WizardUpsidedownusAnnoyance : WizardSpellAnnoyanceBase
    {
        private UpsidedownusOverlayEffect? _effect;

        public override string Id => "WizardUpsidedownus";
        public override string MenuTitle => "Spell: \"UPSIDEDOWNUS!\" (Reality Flip)";
        protected override bool OverlayAboveClippy => false;
        protected override string Incantation => "UPSIDEDOWNUS REALITUS!! 🌀🪄";
        protected override string FollowUpQuip => $"Hehehe! Caught you tilting your head when your desktop went {_effect?.CurseLabel ?? "upside-down"}! Reality restored!";

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            BitmapSource? snap = SlidingPuzzleOverlayEffect.CaptureOverlayMonitorSnapshot(ctx);
            if (snap == null) return;
            _effect = new UpsidedownusOverlayEffect();
            _effect.Begin(snap, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
            => _effect != null && _effect.IsActive;

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("WizardUpsidedownus");
            _effect = null;
        }
    }

    // =========================================================================
    // SPELL 5: "TEMPESTUS!" — Indoor Monitor Thunderstorm & Tiny Umbrella
    // =========================================================================
    internal sealed class TempestusOverlayEffect : IOverlayEffect
    {
        private sealed class RainDrop
        {
            public double X, Y, Len, Speed;
            public bool IsForeground;
        }

        private sealed class CloudPuff
        {
            public double BaseX, Y, Rx, Ry, Parallax, BobPhase, BobAmp;
            public int Layer; // 0 = high anvil, 1 = billowing cumulus, 2 = dark rain-base, 3 = misty scud
            public int BrushVariant;
        }

        private const double TotalDuration = 7.6;
        private readonly List<RainDrop> _drops = new List<RainDrop>(180);
        private readonly List<CloudPuff> _puffs = new List<CloudPuff>(84);
        private readonly Random _rng = new Random();
        private readonly Action _onThunder;

        private RadialGradientBrush[] _layer0Brushes = Array.Empty<RadialGradientBrush>();
        private RadialGradientBrush[] _layer1Brushes = Array.Empty<RadialGradientBrush>();
        private RadialGradientBrush[] _layer2Brushes = Array.Empty<RadialGradientBrush>();
        private RadialGradientBrush[] _layer3Brushes = Array.Empty<RadialGradientBrush>();
        private LinearGradientBrush? _rainCurtainBrush;
        private SolidColorBrush _ambientTintBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(52, 18, 24, 42));
        private Pen _farRainPen = OverlayDrawUtil.CreatePen(Color.FromArgb(72, 155, 192, 228), 1.0);
        private Pen _nearRainPen = OverlayDrawUtil.CreatePen(Color.FromArgb(152, 192, 224, 252), 1.65);

        private double _windSlant = -120.0;
        private double _cloudDriftSpeed = -26.0;
        private double _cloudScroll;
        private double _elapsed;
        private double _nextLightningTime;
        private double _lightningFlash;
        private double _boltOriginX;
        private Point[] _boltPoints = Array.Empty<Point>();
        private readonly List<(Point A, Point B)> _forkBranches = new List<(Point A, Point B)>(4);
        private bool _isActive;

        public TempestusOverlayEffect(Action onThunder) => _onThunder = onThunder;

        public string EffectId => "WizardTempestus";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 104;

        public void Begin(double width, double height, Random rng)
        {
            _drops.Clear();
            _puffs.Clear();
            _forkBranches.Clear();

            double windDir = rng.Next(2) == 0 ? -1.0 : 1.0;
            _windSlant = windDir * (75.0 + rng.NextDouble() * 145.0);
            _cloudDriftSpeed = windDir * (16.0 + rng.NextDouble() * 24.0);
            _cloudScroll = 0.0;

            BuildStormPalette(rng);
            BuildCloudLayers(width, rng);

            for (int i = 0; i < 168; i++)
            {
                bool fg = i >= 68;
                _drops.Add(new RainDrop
                {
                    X = rng.NextDouble() * width,
                    Y = 45.0 + rng.NextDouble() * Math.Max(120.0, height - 45.0),
                    Len = fg ? (15.0 + rng.NextDouble() * 17.0) : (9.0 + rng.NextDouble() * 10.0),
                    Speed = fg ? (660.0 + rng.NextDouble() * 340.0) : (430.0 + rng.NextDouble() * 210.0),
                    IsForeground = fg
                });
            }

            _elapsed = 0.0;
            _nextLightningTime = 0.95 + rng.NextDouble() * 0.7;
            _lightningFlash = 0.0;
            _boltOriginX = width * 0.5;
            _isActive = true;
        }

        private void BuildStormPalette(Random rng)
        {
            // 3 randomized moody storm atmospheres: Slate Thunderhead, Indigo Supercell, Coastal Squall
            int theme = rng.Next(3);
            Color tint, anvilCore, anvilMid, cumulusHi, cumulusMid, cumulusEdge, baseCore, baseMid, scudCore, rainFar, rainNear;

            if (theme == 0)
            {
                // Deep Slate Thunderhead
                tint = Color.FromArgb(54, 16, 22, 36);
                anvilCore = Color.FromArgb(242, 34, 40, 54);
                anvilMid = Color.FromArgb(215, 48, 56, 72);
                cumulusHi = Color.FromArgb(232, 112, 124, 144);
                cumulusMid = Color.FromArgb(228, 68, 78, 96);
                cumulusEdge = Color.FromArgb(145, 46, 54, 68);
                baseCore = Color.FromArgb(240, 32, 37, 48);
                baseMid = Color.FromArgb(196, 48, 55, 70);
                scudCore = Color.FromArgb(92, 128, 142, 162);
                rainFar = Color.FromArgb(68, 152, 186, 220);
                rainNear = Color.FromArgb(150, 194, 226, 252);
            }
            else if (theme == 1)
            {
                // Bruised Indigo Supercell
                tint = Color.FromArgb(58, 22, 18, 44);
                anvilCore = Color.FromArgb(244, 34, 30, 56);
                anvilMid = Color.FromArgb(215, 52, 46, 78);
                cumulusHi = Color.FromArgb(230, 120, 118, 152);
                cumulusMid = Color.FromArgb(226, 72, 68, 102);
                cumulusEdge = Color.FromArgb(148, 46, 42, 70);
                baseCore = Color.FromArgb(242, 30, 28, 48);
                baseMid = Color.FromArgb(196, 48, 44, 72);
                scudCore = Color.FromArgb(90, 134, 132, 168);
                rainFar = Color.FromArgb(68, 164, 184, 228);
                rainNear = Color.FromArgb(154, 206, 222, 255);
            }
            else
            {
                // Coastal Squall
                tint = Color.FromArgb(50, 14, 28, 36);
                anvilCore = Color.FromArgb(240, 30, 44, 52);
                anvilMid = Color.FromArgb(212, 46, 64, 74);
                cumulusHi = Color.FromArgb(228, 114, 134, 144);
                cumulusMid = Color.FromArgb(224, 66, 86, 98);
                cumulusEdge = Color.FromArgb(144, 44, 60, 70);
                baseCore = Color.FromArgb(238, 28, 40, 48);
                baseMid = Color.FromArgb(192, 46, 62, 72);
                scudCore = Color.FromArgb(94, 132, 152, 162);
                rainFar = Color.FromArgb(66, 150, 194, 212);
                rainNear = Color.FromArgb(148, 188, 232, 246);
            }

            _ambientTintBrush = OverlayDrawUtil.CreateBrush(tint);
            _farRainPen = OverlayDrawUtil.CreatePen(rainFar, 1.0);
            _nearRainPen = OverlayDrawUtil.CreatePen(rainNear, 1.65);

            _layer0Brushes = new[]
            {
                CreateCloudPuffBrush(anvilMid, anvilCore, new Point(0.46, 0.28), 0.72),
                CreateCloudPuffBrush(ShiftBrightness(anvilMid, 10), ShiftBrightness(anvilCore, -5), new Point(0.54, 0.25), 0.75)
            };

            _layer1Brushes = new[]
            {
                CreateBillowBrush(cumulusHi, cumulusMid, cumulusEdge, new Point(0.42, 0.26)),
                CreateBillowBrush(ShiftBrightness(cumulusHi, 14), ShiftBrightness(cumulusMid, 8), cumulusEdge, new Point(0.56, 0.24)),
                CreateBillowBrush(ShiftBrightness(cumulusHi, -12), ShiftBrightness(cumulusMid, -8), ShiftBrightness(cumulusEdge, -6), new Point(0.48, 0.30))
            };

            _layer2Brushes = new[]
            {
                CreateCloudPuffBrush(baseMid, baseCore, new Point(0.48, 0.34), 0.68),
                CreateCloudPuffBrush(ShiftBrightness(baseMid, -8), ShiftBrightness(baseCore, -6), new Point(0.52, 0.38), 0.70)
            };

            _layer3Brushes = new[]
            {
                CreateCloudPuffBrush(scudCore, Color.FromArgb(46, scudCore.R, scudCore.G, scudCore.B), new Point(0.5, 0.42), 0.56),
                CreateCloudPuffBrush(ShiftBrightness(scudCore, -16), Color.FromArgb(40, scudCore.R, scudCore.G, scudCore.B), new Point(0.45, 0.46), 0.60)
            };

            LinearGradientBrush curtain = new LinearGradientBrush
            {
                StartPoint = new Point(0.5, 0.0),
                EndPoint = new Point(0.5, 1.0),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(118, baseCore.R, baseCore.G, baseCore.B), 0.0),
                    new GradientStop(Color.FromArgb(56, baseMid.R, baseMid.G, baseMid.B), 0.42),
                    new GradientStop(Color.FromArgb(0, baseMid.R, baseMid.G, baseMid.B), 1.0)
                }
            };
            curtain.Freeze();
            _rainCurtainBrush = curtain;
        }

        private void BuildCloudLayers(double width, Random rng)
        {
            double span = width + 460.0;

            // Layer 0: Broad distant dark thunderhead anvil canopy anchoring top of monitor
            int anvilCount = 14 + rng.Next(4);
            for (int i = 0; i < anvilCount; i++)
            {
                double x = (span * i) / anvilCount - 230.0 + (rng.NextDouble() - 0.5) * 90.0;
                double rx = 145.0 + rng.NextDouble() * 110.0;
                double ry = 58.0 + rng.NextDouble() * 34.0;
                _puffs.Add(new CloudPuff
                {
                    BaseX = x,
                    Y = -12.0 + rng.NextDouble() * 34.0,
                    Rx = rx,
                    Ry = ry,
                    Parallax = 0.30,
                    BobPhase = rng.NextDouble() * Math.PI * 2.0,
                    BobAmp = 2.0 + rng.NextDouble() * 2.5,
                    Layer = 0,
                    BrushVariant = i % 2
                });
            }

            // Layer 1: Organic billowing cumulonimbus clusters (each cluster = crown + shoulders)
            int clusters = 10 + rng.Next(4);
            for (int c = 0; c < clusters; c++)
            {
                double cx = (span * c) / clusters - 210.0 + (rng.NextDouble() - 0.5) * 85.0;
                double cy = 22.0 + rng.NextDouble() * 36.0;
                double mainRx = 82.0 + rng.NextDouble() * 58.0;
                double mainRy = 46.0 + rng.NextDouble() * 28.0;
                int v = rng.Next(3);

                // Central billow lobe
                _puffs.Add(new CloudPuff
                {
                    BaseX = cx,
                    Y = cy,
                    Rx = mainRx,
                    Ry = mainRy,
                    Parallax = 0.58,
                    BobPhase = rng.NextDouble() * Math.PI * 2.0,
                    BobAmp = 3.0 + rng.NextDouble() * 3.5,
                    Layer = 1,
                    BrushVariant = v
                });

                // 2 overlapping organic side lobes per cluster to break up circularity
                for (int s = -1; s <= 1; s += 2)
                {
                    _puffs.Add(new CloudPuff
                    {
                        BaseX = cx + s * mainRx * (0.45 + rng.NextDouble() * 0.25),
                        Y = cy + 8.0 + rng.NextDouble() * 18.0,
                        Rx = mainRx * (0.62 + rng.NextDouble() * 0.26),
                        Ry = mainRy * (0.60 + rng.NextDouble() * 0.26),
                        Parallax = 0.58 + (s > 0 ? 0.04 : -0.03),
                        BobPhase = rng.NextDouble() * Math.PI * 2.0,
                        BobAmp = 2.5 + rng.NextDouble() * 3.0,
                        Layer = 1,
                        BrushVariant = (v + (s > 0 ? 1 : 2)) % 3
                    });
                }
            }

            // Layer 2: Heavy low-hanging flat-bottomed dark rain-base clouds
            int baseCount = 16 + rng.Next(5);
            for (int i = 0; i < baseCount; i++)
            {
                double x = (span * i) / baseCount - 230.0 + (rng.NextDouble() - 0.5) * 95.0;
                double rx = 115.0 + rng.NextDouble() * 95.0;
                double ry = 34.0 + rng.NextDouble() * 22.0;
                _puffs.Add(new CloudPuff
                {
                    BaseX = x,
                    Y = 50.0 + rng.NextDouble() * 38.0,
                    Rx = rx,
                    Ry = ry,
                    Parallax = 0.90,
                    BobPhase = rng.NextDouble() * Math.PI * 2.0,
                    BobAmp = 2.5 + rng.NextDouble() * 3.0,
                    Layer = 2,
                    BrushVariant = i % 2
                });
            }

            // Layer 3: Fast-drifting wispy scud / rain-mist fringes below the cloud deck
            int scudCount = 13 + rng.Next(4);
            for (int i = 0; i < scudCount; i++)
            {
                double x = (span * i) / scudCount - 230.0 + (rng.NextDouble() - 0.5) * 110.0;
                _puffs.Add(new CloudPuff
                {
                    BaseX = x,
                    Y = 76.0 + rng.NextDouble() * 44.0,
                    Rx = 85.0 + rng.NextDouble() * 80.0,
                    Ry = 20.0 + rng.NextDouble() * 16.0,
                    Parallax = 1.32,
                    BobPhase = rng.NextDouble() * Math.PI * 2.0,
                    BobAmp = 3.5 + rng.NextDouble() * 3.5,
                    Layer = 3,
                    BrushVariant = i % 2
                });
            }
        }

        private static RadialGradientBrush CreateCloudPuffBrush(Color inner, Color mid, Point origin, double midStop)
        {
            RadialGradientBrush b = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = origin,
                RadiusX = 0.5,
                RadiusY = 0.5,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(inner, 0.0),
                    new GradientStop(mid, midStop),
                    new GradientStop(Color.FromArgb(0, mid.R, mid.G, mid.B), 1.0)
                }
            };
            b.Freeze();
            return b;
        }

        private static RadialGradientBrush CreateBillowBrush(Color highlight, Color mid, Color edge, Point origin)
        {
            RadialGradientBrush b = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.52),
                GradientOrigin = origin,
                RadiusX = 0.5,
                RadiusY = 0.5,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(highlight, 0.0),
                    new GradientStop(mid, 0.48),
                    new GradientStop(edge, 0.78),
                    new GradientStop(Color.FromArgb(0, edge.R, edge.G, edge.B), 1.0)
                }
            };
            b.Freeze();
            return b;
        }

        private static Color ShiftBrightness(Color c, int delta)
        {
            byte Clamp(int v) => (byte)Math.Max(0, Math.Min(255, v));
            return Color.FromArgb(c.A, Clamp(c.R + delta), Clamp(c.G + delta), Clamp(c.B + delta));
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;
            _cloudScroll += _cloudDriftSpeed * dt;

            for (int i = 0; i < _drops.Count; i++)
            {
                RainDrop d = _drops[i];
                d.X += _windSlant * (d.IsForeground ? 1.0 : 0.75) * dt;
                d.Y += d.Speed * dt;
                if (d.Y > height + 24.0)
                {
                    d.Y = 38.0 + _rng.NextDouble() * 44.0;
                    d.X = _rng.NextDouble() * width;
                }
                if (d.X < -24.0) d.X = width + 18.0;
                if (d.X > width + 24.0) d.X = -18.0;
            }

            if (_lightningFlash > 0.0)
            {
                _lightningFlash = Math.Max(0.0, _lightningFlash - dt * 3.4);
            }

            if (_elapsed >= _nextLightningTime && _elapsed < TotalDuration - 1.3)
            {
                _lightningFlash = 1.0;
                _nextLightningTime = _elapsed + 1.65 + _rng.NextDouble() * 1.45;
                BuildLightningBolt(width, height);
                _onThunder();
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        private void BuildLightningBolt(double width, double height)
        {
            _forkBranches.Clear();
            double x = width * (0.14 + _rng.NextDouble() * 0.72);
            _boltOriginX = x;
            double y = 72.0;
            List<Point> pts = new List<Point>(10) { new Point(x, y) };
            for (int s = 1; s <= 7; s++)
            {
                x += (_rng.NextDouble() - 0.5) * 98.0;
                y = 72.0 + (height - 140.0) * (s / 7.0);
                Point pt = new Point(x, y);
                pts.Add(pt);

                // Occasional realistic forked side branch from mid-bolt nodes
                if ((s == 2 || s == 4) && _rng.NextDouble() < 0.72)
                {
                    double dir = _rng.Next(2) == 0 ? -1.0 : 1.0;
                    Point mid = new Point(pt.X + dir * (35.0 + _rng.NextDouble() * 48.0), pt.Y + 42.0 + _rng.NextDouble() * 52.0);
                    Point tip = new Point(mid.X + dir * (22.0 + _rng.NextDouble() * 45.0), mid.Y + 38.0 + _rng.NextDouble() * 48.0);
                    _forkBranches.Add((pt, mid));
                    _forkBranches.Add((mid, tip));
                }
            }
            _boltPoints = pts.ToArray();
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double intro = OverlayDrawUtil.SmoothStep(_elapsed / 0.75);
            double outro = _elapsed > TotalDuration - 1.1 ? 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 1.1)) / 1.1) : 1.0;
            double env = intro * outro;
            if (env <= 0.01) return;

            dc.PushOpacity(env);

            // Gloomy atmospheric storm tint + sheet-lightning sky flash
            dc.DrawRectangle(_ambientTintBrush, null, new Rect(0, 0, width, height));
            if (_lightningFlash > 0.04)
            {
                dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(118 * _lightningFlash), 224, 240, 255)), null, new Rect(0, 0, width, height));
            }

            // Soft descending rain-shaft mist beneath the cloud deck
            if (_rainCurtainBrush != null)
            {
                dc.DrawRectangle(_rainCurtainBrush, null, new Rect(0, 32.0, width, 195.0));
            }

            // Two-depth slanting rain streaks (distant mist rain + crisp foreground rain)
            double slantRatio = _windSlant / 760.0;
            for (int i = 0; i < _drops.Count; i++)
            {
                RainDrop d = _drops[i];
                Pen pen = d.IsForeground ? _nearRainPen : _farRainPen;
                double ratio = d.IsForeground ? slantRatio : slantRatio * 0.78;
                dc.DrawLine(pen, new Point(d.X, d.Y), new Point(d.X + d.Len * ratio, d.Y + d.Len));
            }

            // Jagged forked lightning bolt emerging from the cloud base
            if (_lightningFlash > 0.12 && _boltPoints.Length >= 2)
            {
                StreamGeometry bolt = new StreamGeometry();
                using (StreamGeometryContext ctx = bolt.Open())
                {
                    ctx.BeginFigure(_boltPoints[0], isFilled: false, isClosed: false);
                    for (int i = 1; i < _boltPoints.Length; i++) ctx.LineTo(_boltPoints[i], isStroked: true, isSmoothJoin: false);
                }
                bolt.Freeze();

                Pen forkGlowPen = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(130 * _lightningFlash), 132, 206, 255), 5.5);
                Pen forkCorePen = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(220 * _lightningFlash), 245, 252, 255), 2.1);
                for (int f = 0; f < _forkBranches.Count; f++)
                {
                    dc.DrawLine(forkGlowPen, _forkBranches[f].A, _forkBranches[f].B);
                    dc.DrawLine(forkCorePen, _forkBranches[f].A, _forkBranches[f].B);
                }

                dc.DrawGeometry(null, OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(175 * _lightningFlash), 132, 206, 255), 11.5), bolt);
                dc.DrawGeometry(null, OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(252 * _lightningFlash), 255, 255, 255), 4.0), bolt);
            }

            // Volumetric multi-layered cumulonimbus storm bank along the top of the screen
            double wrapSpan = width + 460.0;
            RenderCloudLayer(dc, 0, wrapSpan, _layer0Brushes);
            RenderCloudLayer(dc, 1, wrapSpan, _layer1Brushes);

            // Internal sheet-lightning illumination glowing FROM INSIDE the thunderhead behind the dark rain base!
            if (_lightningFlash > 0.05)
            {
                RadialGradientBrush innerGlow = new RadialGradientBrush
                {
                    Center = new Point(0.5, 0.5),
                    GradientOrigin = new Point(0.5, 0.5),
                    RadiusX = 0.5,
                    RadiusY = 0.5,
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb((byte)(225 * _lightningFlash), 235, 248, 255), 0.0),
                        new GradientStop(Color.FromArgb((byte)(145 * _lightningFlash), 146, 208, 255), 0.45),
                        new GradientStop(Color.FromArgb(0, 120, 185, 255), 1.0)
                    }
                };
                innerGlow.Freeze();
                dc.DrawEllipse(innerGlow, null, new Point(_boltOriginX, 46.0), 270.0, 108.0);
            }

            RenderCloudLayer(dc, 2, wrapSpan, _layer2Brushes);
            RenderCloudLayer(dc, 3, wrapSpan, _layer3Brushes);

            dc.Pop();
        }

        private void RenderCloudLayer(DrawingContext dc, int layer, double wrapSpan, RadialGradientBrush[] brushes)
        {
            if (brushes.Length == 0) return;

            for (int i = 0; i < _puffs.Count; i++)
            {
                CloudPuff p = _puffs[i];
                if (p.Layer != layer) continue;

                double rawX = p.BaseX + _cloudScroll * p.Parallax;
                double wrappedX = ((rawX + 230.0) % wrapSpan + wrapSpan) % wrapSpan - 230.0;
                double y = p.Y + Math.Sin(_elapsed * 0.75 + p.BobPhase) * p.BobAmp;

                dc.DrawEllipse(brushes[p.BrushVariant % brushes.Length], null, new Point(wrappedX, y), p.Rx, p.Ry);
            }
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class WizardTempestusAnnoyance : WizardSpellAnnoyanceBase
    {
        private TempestusOverlayEffect? _effect;

        public override string Id => "WizardTempestus";
        public override string MenuTitle => "Spell: \"TEMPESTUS!\" (Thunderstorm)";
        protected override string Incantation => "TEMPESTUS THUNDERUS!! ⛈️🪄";
        protected override string FollowUpQuip => "Phew — good thing I packed a tiny wizard umbrella! Looks like your forecast is clearing up now!";

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            Color[] umbrellaColors = { Color.FromRgb(236, 56, 78), Color.FromRgb(42, 168, 242), Color.FromRgb(248, 198, 42), Color.FromRgb(156, 72, 232) };
            UmbrellaColor = umbrellaColors[ctx.Rng.Next(umbrellaColors.Length)];
            ShowUmbrella = true;

            _effect = new TempestusOverlayEffect(() => ctx.Sounds.PlayThunderBoom());
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
            => _effect != null && _effect.IsActive;

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("WizardTempestus");
            _effect = null;
        }
    }

    // =========================================================================
    // SPELL 6: "SPOTLIGHTUS!" — Dark Theatrical Vignette + Cursor Spotlight
    // =========================================================================
    internal sealed class SpotlightusOverlayEffect : IOverlayEffect
    {
        private const double TotalDuration = 7.2;
        private Point _cursorPt = new Point(640, 400);
        private Point _spotPt = new Point(640, 400);
        private Color _ringColor = Color.FromRgb(255, 224, 96);
        private double _spotRadius = 155.0;
        private double _wanderPhase;
        private double _elapsed;
        private bool _isActive;

        public string EffectId => "WizardSpotlightus";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => true;
        public bool RenderAboveClippy => true;
        public int ZOrder => 106;

        public void Begin(double width, double height, Random rng)
        {
            _cursorPt = new Point(width * 0.5, height * 0.5);
            _spotPt = _cursorPt;
            _spotRadius = 125.0 + rng.NextDouble() * 65.0;
            Color[] tints = { Color.FromRgb(255, 224, 96), Color.FromRgb(118, 232, 255), Color.FromRgb(255, 138, 224) };
            _ringColor = tints[rng.Next(tints.Length)];
            _wanderPhase = rng.NextDouble() * Math.PI * 2.0;
            _elapsed = 0.0;
            _isActive = true;
        }

        public void UpdateCursorPoint(Point overlayPos) => _cursorPt = overlayPos;

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            // Cheekily wanders off the cursor briefly midway through the spell before snapping back!
            bool cheekyWander = _elapsed > 2.4 && _elapsed < 4.3;
            Point target = cheekyWander
                ? new Point(_cursorPt.X + Math.Sin(_elapsed * 3.5 + _wanderPhase) * 210.0, _cursorPt.Y + Math.Cos(_elapsed * 2.9 + _wanderPhase) * 140.0)
                : _cursorPt;

            double blend = 1.0 - Math.Exp(-dt * 9.5);
            _spotPt = new Point(_spotPt.X + (target.X - _spotPt.X) * blend, _spotPt.Y + (target.Y - _spotPt.Y) * blend);

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double intro = OverlayDrawUtil.SmoothStep(_elapsed / 0.55);
            double outro = _elapsed > TotalDuration - 0.85 ? 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 0.85)) / 0.85) : 1.0;
            double env = intro * outro;
            if (env <= 0.01) return;

            // Full-screen theatrical dark veil with a crystal-clear magical spotlight hole punched right through!
            CombinedGeometry darkMask = new CombinedGeometry(
                GeometryCombineMode.Exclude,
                new RectangleGeometry(new Rect(0, 0, width, height)),
                new EllipseGeometry(_spotPt, _spotRadius, _spotRadius));
            darkMask.Freeze();

            dc.PushOpacity(env);
            dc.DrawGeometry(OverlayDrawUtil.CreateBrush(Color.FromArgb(206, 10, 12, 22)), null, darkMask);

            // Soft magical golden spotlight halo ring
            dc.DrawEllipse(null, OverlayDrawUtil.CreatePen(Color.FromArgb(145, _ringColor.R, _ringColor.G, _ringColor.B), 4.5), _spotPt, _spotRadius, _spotRadius);
            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class WizardSpotlightusAnnoyance : WizardSpellAnnoyanceBase
    {
        private SpotlightusOverlayEffect? _effect;

        public override string Id => "WizardSpotlightus";
        public override string MenuTitle => "Spell: \"SPOTLIGHTUS!\" (Cursor Spotlight)";
        protected override string Incantation => "SPOTLIGHTUS LUMOS!! 🔦🪄";
        protected override string FollowUpQuip => "Lights up! Hope that magical stage spotlight helped you focus — sorry it got distracted for a second!";

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _effect = new SpotlightusOverlayEffect();
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
            => _effect != null && _effect.IsActive;

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("WizardSpotlightus");
            _effect = null;
        }
    }
}
