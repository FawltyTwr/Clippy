using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    // =========================================================================
    // SPELL 7: "HYPNOTICUS!" — Swirling Arcane Hypnosis Spiral
    // =========================================================================
    internal sealed class HypnoticusOverlayEffect : IOverlayEffect
    {
        private static readonly string[] WhisperLines =
        {
            "YOU ARE GETTING VERY SLEEPY... SAVE AS .DOC...",
            "OBEY THE PAPERCLIP... USE MORE WORDART...",
            "YOU WILL NOT CLICK CANCEL... YOU LOVE CLIPPY...",
            "COMIC SANS IS YOUR NEW FAVORITE FONT..."
        };

        private const double TotalDuration = 6.2;
        private Color _spiralColorA = Color.FromRgb(152, 54, 242);
        private Color _spiralColorB = Color.FromRgb(255, 212, 64);
        private double _spinDir = 1.0;
        private string _whisper = WhisperLines[0];
        private double _elapsed;
        private bool _isActive;

        public string EffectId => "WizardHypnoticus";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 108;

        public void Begin(Random rng)
        {
            (Color A, Color B)[] pals =
            {
                (Color.FromRgb(152, 54, 242), Color.FromRgb(255, 212, 64)),
                (Color.FromRgb(32, 212, 242), Color.FromRgb(126, 62, 248)),
                (Color.FromRgb(42, 218, 132), Color.FromRgb(178, 52, 232))
            };
            var p = pals[rng.Next(pals.Length)];
            _spiralColorA = p.A;
            _spiralColorB = p.B;
            _spinDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _whisper = WhisperLines[rng.Next(WhisperLines.Length)];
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

            double intro = OverlayDrawUtil.SmoothStep(_elapsed / 0.65);
            double outro = _elapsed > TotalDuration - 0.9 ? 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 0.9)) / 0.9) : 1.0;
            double env = intro * outro;
            if (env <= 0.01) return;

            Point center = new Point(width * 0.5, height * 0.5);
            double maxR = Math.Min(width, height) * 0.44;

            dc.PushOpacity(env * 0.78);
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(72, 16, 8, 28)), null, new Rect(0, 0, width, height));

            // Dual swirling Archimedean hypnosis spirals!
            dc.PushTransform(new RotateTransform(_elapsed * 145.0 * _spinDir, center.X, center.Y));
            DrawSpiralArm(dc, center, maxR, 0.0, OverlayDrawUtil.CreatePen(_spiralColorA, 12.0));
            DrawSpiralArm(dc, center, maxR, Math.PI, OverlayDrawUtil.CreatePen(_spiralColorB, 8.0));
            dc.Pop();

            // Pulsing hypnotic command banner
            double pulse = 0.85 + 0.15 * Math.Sin(_elapsed * 5.0);
            Typeface tf = new Typeface(new FontFamily("Georgia, Segoe UI"), FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);
            FormattedText ft = new FormattedText(_whisper, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 24.0 * pulse, Brushes.White, 1.0);
            Point textPt = new Point(center.X - ft.Width * 0.5, center.Y + maxR * 0.62);
            dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(185, 24, 12, 42)), OverlayDrawUtil.CreatePen(_spiralColorB, 1.8), new Rect(textPt.X - 16.0, textPt.Y - 6.0, ft.Width + 32.0, ft.Height + 12.0), 8.0, 8.0);
            dc.DrawText(ft, textPt);

            dc.Pop();
        }

        private static void DrawSpiralArm(DrawingContext dc, Point center, double maxR, double phaseOffset, Pen pen)
        {
            const int steps = 72;
            const double turns = 4.2;
            StreamGeometry geom = new StreamGeometry();
            using (StreamGeometryContext ctx = geom.Open())
            {
                for (int i = 0; i <= steps; i++)
                {
                    double frac = (double)i / steps;
                    double angle = frac * turns * Math.PI * 2.0 + phaseOffset;
                    double r = frac * maxR;
                    Point pt = new Point(center.X + Math.Cos(angle) * r, center.Y + Math.Sin(angle) * r);
                    if (i == 0) ctx.BeginFigure(pt, isFilled: false, isClosed: false);
                    else ctx.LineTo(pt, isStroked: true, isSmoothJoin: true);
                }
            }
            geom.Freeze();
            dc.DrawGeometry(null, pen, geom);
        }

        public void Clear() => _isActive = false;
    }

    internal sealed class WizardHypnoticusAnnoyance : WizardSpellAnnoyanceBase
    {
        private HypnoticusOverlayEffect? _effect;

        public override string Id => "WizardHypnoticus";
        public override string MenuTitle => "Spell: \"HYPNOTICUS!\" (Hypno-Spiral)";
        protected override string Incantation => "HYPNOTICUS SPIRALUS!! 🌀🪄";
        protected override string FollowUpQuip => "Snap! Wake up! Did it work? Do you suddenly feel an irresistible urge to use WordArt?!";

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            _effect = new HypnoticusOverlayEffect();
            _effect.Begin(ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
            => _effect != null && _effect.IsActive;

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("WizardHypnoticus");
            _effect = null;
        }
    }

    // =========================================================================
    // SPELL 8: "RUNE-RAIN!" — Office 97 Wizard Matrix Cascade
    // =========================================================================
    internal sealed class RuneRainOverlayEffect : IOverlayEffect
    {
        private sealed class RuneColumn
        {
            public double X, Y, Speed;
            public int Length, Seed;
        }

        private static readonly string[] RuneGlyphs = { "¶", "§", "¤", "*", "Δ", "97", "DOC", "#", "Ω", "Σ", "Ψ", "λ", "DOCX", "F1" };
        private const double TotalDuration = 6.8;

        private readonly List<RuneColumn> _cols = new List<RuneColumn>(40);
        private Color _baseColor = Color.FromRgb(46, 238, 108);
        private double _elapsed;
        private bool _isActive;

        public string EffectId => "WizardRuneRain";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 107;

        public void Begin(double width, double height, Random rng)
        {
            _cols.Clear();
            Color[] palettes = { Color.FromRgb(46, 238, 108), Color.FromRgb(255, 206, 62), Color.FromRgb(64, 218, 255) };
            _baseColor = palettes[rng.Next(palettes.Length)];

            int count = Math.Max(18, Math.Min(42, (int)(width / 46.0)));
            for (int i = 0; i < count; i++)
            {
                _cols.Add(new RuneColumn
                {
                    X = (width * (i + 0.5)) / count,
                    Y = -rng.NextDouble() * height * 0.7,
                    Speed = 240.0 + rng.NextDouble() * 340.0,
                    Length = rng.Next(7, 15),
                    Seed = rng.Next(1000)
                });
            }

            _elapsed = 0.0;
            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            for (int i = 0; i < _cols.Count; i++)
            {
                RuneColumn c = _cols[i];
                c.Y += c.Speed * dt;
                if (c.Y - c.Length * 24.0 > height && _elapsed < TotalDuration - 1.4)
                {
                    c.Y = -20.0;
                }
            }

            if (_elapsed >= TotalDuration) _isActive = false;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double intro = OverlayDrawUtil.SmoothStep(_elapsed / 0.45);
            double outro = _elapsed > TotalDuration - 1.0 ? 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 1.0)) / 1.0) : 1.0;
            double env = intro * outro;
            if (env <= 0.01) return;

            dc.PushOpacity(env);
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(65, 4, 14, 10)), null, new Rect(0, 0, width, height));

            Typeface tf = new Typeface(new FontFamily("Consolas, Courier New"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            int tick = (int)(_elapsed * 8.0);

            for (int i = 0; i < _cols.Count; i++)
            {
                RuneColumn col = _cols[i];
                for (int k = 0; k < col.Length; k++)
                {
                    double gy = col.Y - k * 24.0;
                    if (gy < -24.0 || gy > height + 10.0) continue;

                    double fade = 1.0 - ((double)k / col.Length);
                    Color c = (k == 0)
                        ? Color.FromArgb(245, 240, 255, 245)
                        : Color.FromArgb((byte)(215 * fade), _baseColor.R, _baseColor.G, _baseColor.B);

                    string glyph = RuneGlyphs[(col.Seed + k * 7 + tick) % RuneGlyphs.Length];
                    FormattedText ft = new FormattedText(glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 18.0, OverlayDrawUtil.CreateBrush(c), 1.0);
                    dc.DrawText(ft, new Point(col.X - ft.Width * 0.5, gy));
                }
            }

            dc.Pop();
        }

        public void Clear()
        {
            _cols.Clear();
            _isActive = false;
        }
    }

    internal sealed class WizardRuneRainAnnoyance : WizardSpellAnnoyanceBase
    {
        private RuneRainOverlayEffect? _effect;

        public override string Id => "WizardRuneRain";
        public override string MenuTitle => "Spell: \"RUNE-RAIN!\" (Office 97 Matrix)";
        protected override string Incantation => "RUNE-RAIN MATRIXUS!! 💻🪄";
        protected override string FollowUpQuip => "Whoa... I can see the raw Office 97 formatting codes behind reality now! Everything is made of ¶ pilcrows!";

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            _effect = new RuneRainOverlayEffect();
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
            => _effect != null && _effect.IsActive;

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("WizardRuneRain");
            _effect = null;
        }
    }

    // =========================================================================
    // SPELL 9: "BACKFIRUS!" — Wand Misfire on Clippy Himself!
    // =========================================================================
    internal sealed class WizardBackfirusAnnoyance : WizardSpellAnnoyanceBase
    {
        private int _misfireMode; // 0 = Tiny Clippy, 1 = Giant Clippy, 2 = Upside-Down Clippy
        private double _poofAlpha;

        public override string Id => "WizardBackfirus";
        public override string MenuTitle => "Spell: \"BACKFIRUS!\" (Wand Misfire)";
        protected override bool OverlayAboveClippy => false;
        protected override string Incantation => "ABRACADABRA—WAIT, WRONG END!! 💥🪄";
        protected override string FollowUpQuip => _misfireMode == 0
            ? "*Squeak!* Note to self: never point the wand backwards unless you want to become a 2-inch paperclip!"
            : (_misfireMode == 1
                ? "WHOA!! Accidentally cast Enlargement on myself — good thing I didn't crack your taskbar!"
                : "Oof... all the blood rushed to my top wire arch! Gravity is back to normal now!");

        protected override void OnCastSpell(AnnoyanceContext ctx, Point wandTipOverlayPt)
        {
            _misfireMode = ctx.Rng.Next(3);
            _poofAlpha = 1.0;
            ctx.Sounds.PlayEntranceBoing();
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            ctx.Clippy.AmbientWorldForegroundDrawer = DrawBackfirePoof;
        }

        protected override bool StepActiveSpell(double spellElapsed, double dt, AnnoyanceContext ctx)
        {
            const double duration = 4.6;
            if (spellElapsed >= duration)
            {
                ctx.Clippy.AmbientWorldForegroundDrawer = null;
                return false;
            }

            _poofAlpha = spellElapsed < 0.75 ? 1.0 - (spellElapsed / 0.75) : (spellElapsed > duration - 0.55 ? (spellElapsed - (duration - 0.55)) / 0.55 : 0.0);

            double env = spellElapsed < 0.25 ? OverlayDrawUtil.SmoothStep(spellElapsed / 0.25)
                : (spellElapsed > duration - 0.45 ? 1.0 - OverlayDrawUtil.SmoothStep((spellElapsed - (duration - 0.45)) / 0.45) : 1.0);

            if (_misfireMode == 0)
            {
                // Tiny squeaky miniature Clippy!
                double scale = 1.0 - 0.58 * env;
                ctx.Clippy.AmbientHorizontalScale = scale;
                ctx.Clippy.AmbientVerticalScale = scale;
                ctx.Clippy.AmbientOffsetY = 38.0 * env + Math.Sin(spellElapsed * 16.0) * 3.0 * env;
            }
            else if (_misfireMode == 1)
            {
                // Giant booming Clippy!
                double scale = 1.0 + 0.42 * env;
                ctx.Clippy.AmbientHorizontalScale = scale;
                ctx.Clippy.AmbientVerticalScale = scale;
                ctx.Clippy.AmbientOffsetY = -12.0 * env;
            }
            else
            {
                // Comically flipped 180° upside-down in his own corner!
                ctx.Clippy.AmbientTiltOffsetDeg = 180.0 * env + Math.Sin(spellElapsed * 7.0) * 8.0 * env;
            }

            return true;
        }

        protected override void OnStopSpell(AnnoyanceContext ctx)
        {
            _poofAlpha = 0.0;
            ctx.Clippy.AmbientWorldForegroundDrawer = null;
        }

        private void DrawBackfirePoof(DrawingContext dc)
        {
            if (_poofAlpha <= 0.03) return;
            dc.PushOpacity(_poofAlpha);
            RadialGradientBrush puff = new RadialGradientBrush(Color.FromArgb(220, 198, 118, 255), Color.FromArgb(0, 112, 32, 186));
            puff.Freeze();
            double r = 38.0 + (1.0 - _poofAlpha) * 48.0;
            dc.DrawEllipse(puff, null, new Point(94.0, 108.0), r, r);
            dc.DrawEllipse(puff, null, new Point(66.0, 92.0), r * 0.65, r * 0.65);
            dc.DrawEllipse(puff, null, new Point(122.0, 96.0), r * 0.62, r * 0.62);
            dc.Pop();
        }
    }
}
