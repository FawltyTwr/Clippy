using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PaperClip.Annoyances
{
    // =========================================================================
    // SPELL 1: "FROSTBITUS!" — Instant Monitor Ice Freeze & Icicles
    // =========================================================================
    internal sealed class FrostbitusOverlayEffect : IOverlayEffect
    {
        private readonly struct Icicle { public readonly double X, Width, Length; public Icicle(double x, double w, double l) { X = x; Width = w; Length = l; } }
        private readonly struct FrostCrystal { public readonly Point Center; public readonly double Radius, AngleDeg; public FrostCrystal(Point c, double r, double a) { Center = c; Radius = r; AngleDeg = a; } }

        private const double TotalDuration = 7.2;
        private readonly List<Icicle> _icicles = new List<Icicle>(36);
        private readonly List<FrostCrystal> _crystals = new List<FrostCrystal>(28);
        private Color _iceTint = Color.FromRgb(168, 230, 255);
        private double _elapsed;
        private bool _isActive;

        public string EffectId => "WizardFrostbitus";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 102;

        public void Begin(double width, double height, Random rng)
        {
            _icicles.Clear();
            _crystals.Clear();

            Color[] iceHues = { Color.FromRgb(162, 228, 255), Color.FromRgb(190, 236, 255), Color.FromRgb(152, 212, 252) };
            _iceTint = iceHues[rng.Next(iceHues.Length)];

            int icicleCount = rng.Next(24, 38);
            for (int i = 0; i < icicleCount; i++)
            {
                double x = (width * (i + 0.3 + rng.NextDouble() * 0.4)) / icicleCount;
                _icicles.Add(new Icicle(x, 12.0 + rng.NextDouble() * 20.0, 42.0 + rng.NextDouble() * 125.0));
            }

            // Frost crystals creeping inward from all 4 borders
            for (int i = 0; i < 24; i++)
            {
                int side = i % 4;
                double cx = side == 0 ? rng.NextDouble() * 165.0 : (side == 1 ? width - rng.NextDouble() * 165.0 : rng.NextDouble() * width);
                double cy = side == 2 ? rng.NextDouble() * 140.0 : (side == 3 ? height - rng.NextDouble() * 140.0 : rng.NextDouble() * height);
                _crystals.Add(new FrostCrystal(new Point(cx, cy), 45.0 + rng.NextDouble() * 80.0, rng.NextDouble() * 360.0));
            }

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
            if (!_isActive) return;

            double freezeIn = OverlayDrawUtil.SmoothStep(_elapsed / 1.15);
            double thawOut = _elapsed > TotalDuration - 1.8 ? 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 1.8)) / 1.8) : 1.0;
            double env = freezeIn * thawOut;
            if (env <= 0.01) return;

            dc.PushOpacity(env);

            // Translucent icy blue perimeter vignette creeping inward from all 4 corners!
            RadialGradientBrush frostVignette = new RadialGradientBrush(
                Color.FromArgb(0, _iceTint.R, _iceTint.G, _iceTint.B),
                Color.FromArgb(190, _iceTint.R, _iceTint.G, _iceTint.B))
            {
                RadiusX = 0.72,
                RadiusY = 0.72
            };
            frostVignette.GradientStops.Add(new GradientStop(Color.FromArgb(65, 224, 248, 255), 0.62));
            frostVignette.Freeze();
            dc.DrawRectangle(frostVignette, null, new Rect(0, 0, width, height));

            // Crystalline branching frost ferns along edges
            Pen crystalPen = OverlayDrawUtil.CreatePen(Color.FromArgb(175, 236, 250, 255), 2.2);
            for (int i = 0; i < _crystals.Count; i++)
            {
                FrostCrystal c = _crystals[i];
                double r = c.Radius * freezeIn;
                dc.PushTransform(new RotateTransform(c.AngleDeg, c.Center.X, c.Center.Y));
                for (int arm = 0; arm < 6; arm++)
                {
                    double a = arm * Math.PI / 3.0;
                    Point tip = new Point(c.Center.X + Math.Cos(a) * r, c.Center.Y + Math.Sin(a) * r);
                    dc.DrawLine(crystalPen, c.Center, tip);
                }
                dc.Pop();
            }

            // Sharp hanging translucent icicles along the top monitor bezel!
            LinearGradientBrush icicleBrush = new LinearGradientBrush(
                Color.FromArgb(220, 238, 252, 255),
                Color.FromArgb(165, _iceTint.R, _iceTint.G, _iceTint.B),
                new Point(0.5, 0.0),
                new Point(0.5, 1.0));
            icicleBrush.Freeze();
            Pen icicleRim = OverlayDrawUtil.CreatePen(Color.FromArgb(190, 255, 255, 255), 1.3);

            for (int i = 0; i < _icicles.Count; i++)
            {
                Icicle ic = _icicles[i];
                double len = ic.Length * freezeIn;
                StreamGeometry g = new StreamGeometry();
                using (StreamGeometryContext ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(ic.X - ic.Width * 0.5, 0.0), isFilled: true, isClosed: true);
                    ctx.LineTo(new Point(ic.X + ic.Width * 0.5, 0.0), isStroked: false, isSmoothJoin: false);
                    ctx.LineTo(new Point(ic.X, len), isStroked: true, isSmoothJoin: false);
                }
                g.Freeze();
                dc.DrawGeometry(icicleBrush, icicleRim, g);
            }

            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class WizardFrostbitusAnnoyance : WizardSpellAnnoyanceBase
    {
        private FrostbitusOverlayEffect? _effect;

        public override string Id => "WizardFrostbitus";
        public override string MenuTitle => "Spell: \"FROSTBITUS!\" (Ice Freeze)";
        protected override string Incantation => "FROSTBITUS MONITORUS!! ❄️🪄";
        protected override string FollowUpQuip => "Brrr!! Accidentally froze your monitor solid! Good thing wizards also know a thawing cantrip!";

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _effect = new FrostbitusOverlayEffect();
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            ctx.Sounds.PlayIceFreezeCrackle();
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
            => _effect != null && _effect.IsActive;

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("WizardFrostbitus");
            _effect = null;
        }
    }

    // =========================================================================
    // SPELL 2: "BUBBLIFICUS!" — Floating Iridescent Desktop Soap Bubbles
    // =========================================================================
    internal sealed class BubblificusOverlayEffect : IOverlayEffect
    {
        private sealed class DesktopBubble
        {
            public Point HomeCenter;
            public Point Pos;
            public double Radius;
            public double Vy;
            public double SwayPhase;
            public double SwayAmp;
            public double PopTime;
            public bool Popped;
            public double PopRingAge;
        }

        private readonly List<DesktopBubble> _bubbles = new List<DesktopBubble>(18);
        private readonly Action _onPop;
        private BitmapSource? _snapshot;
        private double _builtW;
        private double _builtH;
        private double _elapsed;
        private bool _isActive;

        public BubblificusOverlayEffect(Action onPop) => _onPop = onPop;

        public string EffectId => "WizardBubblificus";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 87;

        public void Begin(BitmapSource snapshot, double width, double height, Random rng)
        {
            _snapshot = snapshot;
            _builtW = width > 0 ? width : 1920.0;
            _builtH = height > 0 ? height : 1080.0;
            _bubbles.Clear();

            int count = rng.Next(11, 17);
            for (int i = 0; i < count; i++)
            {
                double r = 46.0 + rng.NextDouble() * 54.0;
                Point home = new Point(
                    r + 20.0 + rng.NextDouble() * Math.Max(40.0, _builtW - (r + 20.0) * 2.0),
                    r + 90.0 + rng.NextDouble() * Math.Max(40.0, _builtH - (r + 90.0) * 2.0));
                _bubbles.Add(new DesktopBubble
                {
                    HomeCenter = home,
                    Pos = home,
                    Radius = r,
                    Vy = -(32.0 + rng.NextDouble() * 48.0),
                    SwayPhase = rng.NextDouble() * Math.PI * 2.0,
                    SwayAmp = 22.0 + rng.NextDouble() * 34.0,
                    PopTime = 3.8 + rng.NextDouble() * 2.4,
                    Popped = false,
                    PopRingAge = 0.0
                });
            }

            _elapsed = 0.0;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            bool anyAlive = false;
            int popsThisFrame = 0;
            for (int i = 0; i < _bubbles.Count; i++)
            {
                DesktopBubble b = _bubbles[i];
                if (!b.Popped)
                {
                    b.Pos = new Point(b.Pos.X + Math.Sin(_elapsed * 2.6 + b.SwayPhase) * b.SwayAmp * dt, b.Pos.Y + b.Vy * dt);
                    if (_elapsed >= b.PopTime || b.Pos.Y < -b.Radius)
                    {
                        b.Popped = true;
                        b.PopRingAge = 0.0;
                        if (popsThisFrame < 1)
                        {
                            _onPop();
                            popsThisFrame++;
                        }
                    }
                    anyAlive = true;
                }
                else if (b.PopRingAge < 0.35)
                {
                    b.PopRingAge += dt;
                    anyAlive = true;
                }
            }

            if (!anyAlive) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive || _snapshot == null) return;

            for (int i = 0; i < _bubbles.Count; i++)
            {
                DesktopBubble b = _bubbles[i];
                if (b.Popped)
                {
                    if (b.PopRingAge < 0.35)
                    {
                        double p = b.PopRingAge / 0.35;
                        Pen popPen = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(210 * (1.0 - p)), 195, 240, 255), 2.4);
                        dc.DrawEllipse(null, popPen, b.Pos, b.Radius * (1.0 + p * 0.35), b.Radius * (1.0 + p * 0.35));
                    }
                    continue;
                }

                // Draw the floating desktop cutout trapped inside a shimmering soap bubble!
                double dx = b.Pos.X - b.HomeCenter.X;
                double dy = b.Pos.Y - b.HomeCenter.Y;

                // Dark circular void left behind briefly where the bubble lifted off
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(145, 18, 22, 34)), null, b.HomeCenter, b.Radius * 0.96, b.Radius * 0.96);

                EllipseGeometry clip = new EllipseGeometry(b.Pos, b.Radius, b.Radius);
                clip.Freeze();

                dc.PushClip(clip);
                dc.PushTransform(new TranslateTransform(dx, dy));
                dc.DrawImage(_snapshot, new Rect(0.0, 0.0, _builtW, _builtH));
                dc.Pop();
                dc.Pop();

                // Iridescent soap-bubble sheen & specular highlight
                LinearGradientBrush irid = new LinearGradientBrush(
                    Color.FromArgb(150, 120, 232, 255),
                    Color.FromArgb(150, 255, 130, 232),
                    new Point(0.0, 0.0),
                    new Point(1.0, 1.0));
                irid.Freeze();
                Pen bubbleRim = new Pen(irid, 2.8);
                bubbleRim.Freeze();

                dc.DrawEllipse(null, bubbleRim, b.Pos, b.Radius, b.Radius);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(145, 255, 255, 255)), null,
                    new Point(b.Pos.X - b.Radius * 0.34, b.Pos.Y - b.Radius * 0.34), b.Radius * 0.24, b.Radius * 0.13);
            }
        }

        public void Clear()
        {
            _bubbles.Clear();
            _snapshot = null;
            _isActive = false;
        }
    }

    internal sealed class WizardBubblificusAnnoyance : WizardSpellAnnoyanceBase
    {
        private BubblificusOverlayEffect? _effect;

        public override string Id => "WizardBubblificus";
        public override string MenuTitle => "Spell: \"BUBBLIFICUS!\" (Desktop Bubbles)";
        protected override bool OverlayAboveClippy => false;
        protected override string Incantation => "BUBBLIFICUS FLOATUS!! 🫧🪄";
        protected override string FollowUpQuip => "Whoa! Your desktop floated away inside giant wizard soap bubbles! Good thing they popped cleanly!";

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            BitmapSource? snap = SlidingPuzzleOverlayEffect.CaptureOverlayMonitorSnapshot(ctx);
            if (snap == null) return;

            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _effect = new BubblificusOverlayEffect(() => ctx.Sounds.PlayBubblePopMagic());
            _effect.Begin(snap, w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            ctx.Sounds.PlayBubblePopMagic();
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
            => _effect != null && _effect.IsActive;

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("WizardBubblificus");
            _effect = null;
        }
    }

    // =========================================================================
    // SPELL 3: "TOADIFICUS!" — Plague of Googly-Eyed Hopping Cartoon Frogs
    // =========================================================================
    internal sealed class ToadificusOverlayEffect : IOverlayEffect
    {
        private sealed class CartoonFrog
        {
            public double X, Y, Vx, HopHeight, HopPhase, HopFreq, Scale;
            public Color BodyColor, BellyColor;
            public bool HasMiniWizardHat;
        }

        private const double TotalDuration = 7.4;
        private readonly List<CartoonFrog> _frogs = new List<CartoonFrog>(12);
        private readonly Action _onRibbit;
        private double _elapsed;
        private double _ribbitTimer;
        private bool _isActive;

        public ToadificusOverlayEffect(Action onRibbit) => _onRibbit = onRibbit;

        public string EffectId => "WizardToadificus";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 89;

        public void Begin(double width, double height, Random rng)
        {
            _frogs.Clear();
            (Color Body, Color Belly)[] frogColors =
            {
                (Color.FromRgb(64, 178, 56), Color.FromRgb(186, 236, 134)),   // Classic Tree Frog Green
                (Color.FromRgb(118, 196, 42), Color.FromRgb(218, 246, 152)),  // Lime Frog
                (Color.FromRgb(236, 186, 36), Color.FromRgb(252, 236, 148)),  // Golden Toad
                (Color.FromRgb(48, 162, 148), Color.FromRgb(172, 234, 224))   // Teal Swamp Frog
            };

            int count = rng.Next(6, 11);
            for (int i = 0; i < count; i++)
            {
                var pal = frogColors[rng.Next(frogColors.Length)];
                double dir = rng.Next(2) == 0 ? 1.0 : -1.0;
                _frogs.Add(new CartoonFrog
                {
                    X = width * (0.10 + rng.NextDouble() * 0.80),
                    Y = height - 48.0 - rng.NextDouble() * 26.0,
                    Vx = dir * (95.0 + rng.NextDouble() * 145.0),
                    HopHeight = 48.0 + rng.NextDouble() * 68.0,
                    HopPhase = rng.NextDouble() * Math.PI * 2.0,
                    HopFreq = 2.6 + rng.NextDouble() * 1.4,
                    Scale = 0.78 + rng.NextDouble() * 0.42,
                    BodyColor = pal.Body,
                    BellyColor = pal.Belly,
                    HasMiniWizardHat = (i == 0) // At least 1 frog always gets a tiny wizard hat!
                });
            }

            _elapsed = 0.0;
            _ribbitTimer = 0.35;
            _isActive = true;
            _onRibbit();
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            _ribbitTimer -= dt;
            if (_ribbitTimer <= 0.0 && _elapsed < TotalDuration - 1.2)
            {
                _onRibbit();
                _ribbitTimer = 0.85;
            }

            for (int i = 0; i < _frogs.Count; i++)
            {
                CartoonFrog f = _frogs[i];
                double hop = Math.Abs(Math.Sin(_elapsed * f.HopFreq + f.HopPhase));
                // Frogs only move horizontally while airborne!
                if (hop > 0.12)
                {
                    f.X += f.Vx * dt;
                    if (f.X < 40.0) { f.X = 40.0; f.Vx = Math.Abs(f.Vx); }
                    if (f.X > width - 40.0) { f.X = width - 40.0; f.Vx = -Math.Abs(f.Vx); }
                }
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double intro = OverlayDrawUtil.SmoothStep(_elapsed / 0.35);
            double outro = _elapsed > TotalDuration - 0.65 ? 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 0.65)) / 0.65) : 1.0;
            double env = intro * outro;
            if (env <= 0.02) return;

            Pen outline = OverlayDrawUtil.CreatePen(Color.FromRgb(26, 48, 22), 1.8);

            dc.PushOpacity(env);
            for (int i = 0; i < _frogs.Count; i++)
            {
                CartoonFrog f = _frogs[i];
                double hop = Math.Abs(Math.Sin(_elapsed * f.HopFreq + f.HopPhase));
                double y = f.Y - hop * f.HopHeight;
                double facing = f.Vx >= 0 ? 1.0 : -1.0;

                // Soft shadow on the floor
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(90 * (1.0 - hop * 0.55)), 0, 0, 0)), null, new Point(f.X, f.Y + 14.0), 22.0 * f.Scale, 6.0 * f.Scale);

                dc.PushTransform(new TranslateTransform(f.X, y));
                dc.PushTransform(new ScaleTransform(f.Scale * facing, f.Scale));

                SolidColorBrush body = OverlayDrawUtil.CreateBrush(f.BodyColor);
                SolidColorBrush belly = OverlayDrawUtil.CreateBrush(f.BellyColor);

                // Back springy legs
                dc.DrawEllipse(body, outline, new Point(-16.0, 9.0 + hop * 8.0), 11.0, 6.5);
                // Plump cartoon frog body & belly
                dc.DrawEllipse(body, outline, new Point(0.0, 0.0), 22.0, 15.0);
                dc.DrawEllipse(belly, null, new Point(4.0, 4.0), 14.0, 9.5);
                // Big goofy smile
                StreamGeometry smile = new StreamGeometry();
                using (StreamGeometryContext ctx = smile.Open())
                {
                    ctx.BeginFigure(new Point(4.0, 2.0), isFilled: false, isClosed: false);
                    ctx.QuadraticBezierTo(new Point(14.0, 7.0), new Point(20.0, 0.0), isStroked: true, isSmoothJoin: true);
                }
                smile.Freeze();
                dc.DrawGeometry(null, outline, smile);

                // Bulging googly frog eyes on top!
                dc.DrawEllipse(body, outline, new Point(2.0, -13.0), 8.0, 8.0);
                dc.DrawEllipse(body, outline, new Point(13.0, -12.0), 7.6, 7.6);
                dc.DrawEllipse(Brushes.White, outline, new Point(3.0, -13.5), 6.2, 6.2);
                dc.DrawEllipse(Brushes.White, outline, new Point(14.0, -12.5), 6.0, 6.0);
                dc.DrawEllipse(Brushes.Black, null, new Point(5.0, -13.5), 2.8, 2.8);
                dc.DrawEllipse(Brushes.Black, null, new Point(15.5, -12.5), 2.8, 2.8);

                if (f.HasMiniWizardHat)
                {
                    StreamGeometry hat = new StreamGeometry();
                    using (StreamGeometryContext ctx = hat.Open())
                    {
                        ctx.BeginFigure(new Point(-8.0, -16.0), isFilled: true, isClosed: true);
                        ctx.LineTo(new Point(-16.0, -38.0), isStroked: true, isSmoothJoin: false);
                        ctx.LineTo(new Point(6.0, -18.0), isStroked: true, isSmoothJoin: false);
                    }
                    hat.Freeze();
                    dc.DrawGeometry(OverlayDrawUtil.CreateBrush(Color.FromRgb(96, 46, 178)), outline, hat);
                }

                dc.Pop();
                dc.Pop();
            }
            dc.Pop();
        }

        public void Clear()
        {
            _frogs.Clear();
            _isActive = false;
        }
    }

    internal sealed class WizardToadificusAnnoyance : WizardSpellAnnoyanceBase
    {
        private ToadificusOverlayEffect? _effect;

        public override string Id => "WizardToadificus";
        public override string MenuTitle => "Spell: \"TOADIFICUS!\" (Frog Plague)";
        protected override bool OverlayAboveClippy => false;
        protected override string Incantation => "TOADIFICUS RIBBITUS!! 🐸🪄";
        protected override string FollowUpQuip => "RIBBIT!! Sorry about the sudden amphibian infestation — I was trying to conjure a cup of tea!";

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _effect = new ToadificusOverlayEffect(() => ctx.Sounds.PlayFrogRibbit());
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
            => _effect != null && _effect.IsActive;

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("WizardToadificus");
            _effect = null;
        }
    }
}
