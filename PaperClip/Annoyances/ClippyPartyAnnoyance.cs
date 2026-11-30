using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class ClippyPartyOverlayEffect : IOverlayEffect
    {
        private sealed class DancingGuest
        {
            public int Kind; // 0 = Ruler, 1 = Pencil, 2 = Paperclip Intern
            public double BaseXFraction;
            public double PhaseOffset;
            public double DanceStyle; // 0 = hop, 1 = sway-twist, 2 = disco spin
            public Color AccentColor;
            public double Scale;
        }

        private sealed class PartyNote
        {
            public Point Pos;
            public double Vy;
            public double SwayPhase;
            public double Age;
            public double Lifetime;
            public int Glyph;
            public Color Color;
        }

        private static readonly Color[][] DiscoPalettes =
        {
            new[] { Color.FromRgb(255, 42, 138), Color.FromRgb(42, 224, 255), Color.FromRgb(255, 224, 42), Color.FromRgb(82, 255, 118), Color.FromRgb(186, 68, 255) },
            new[] { Color.FromRgb(255, 46, 206), Color.FromRgb(0, 236, 255), Color.FromRgb(144, 58, 255), Color.FromRgb(255, 132, 46), Color.FromRgb(74, 255, 204) },
            new[] { Color.FromRgb(255, 208, 42), Color.FromRgb(178, 52, 255), Color.FromRgb(255, 86, 128), Color.FromRgb(64, 198, 255), Color.FromRgb(255, 246, 152) }
        };

        private const double TotalDuration = 8.4;

        private readonly List<DancingGuest> _guests = new List<DancingGuest>(8);
        private readonly List<PartyNote> _notes = new List<PartyNote>(48);
        private readonly Random _rng = new Random();

        private Color[] _palette = DiscoPalettes[0];
        private double _beatHz = 2.08; // ~125 BPM
        private double _elapsed;
        private double _noteSpawnTimer;
        private bool _isActive;

        public string EffectId => "ClippyParty";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 88;
        public double BeatHz => _beatHz;

        public void Begin(Random rng)
        {
            _palette = DiscoPalettes[rng.Next(DiscoPalettes.Length)];
            _beatHz = 1.95 + rng.NextDouble() * 0.30; // 117–135 BPM!
            _elapsed = 0.0;
            _noteSpawnTimer = 0.0;
            _notes.Clear();
            _guests.Clear();

            Color[] rulerColors = { Color.FromRgb(236, 192, 86), Color.FromRgb(118, 194, 246), Color.FromRgb(226, 184, 112) };
            Color[] pencilColors = { Color.FromRgb(248, 204, 42), Color.FromRgb(56, 186, 178), Color.FromRgb(232, 68, 76) };

            // Summon the full stationery rave crew: Googly-Eyed Ruler + Googly-Eyed Pencil + 4 Paperclip Interns!
            _guests.Add(new DancingGuest
            {
                Kind = 0, // Wooden / plastic Ruler
                BaseXFraction = 0.24 + (rng.NextDouble() - 0.5) * 0.06,
                PhaseOffset = rng.NextDouble() * Math.PI * 2.0,
                DanceStyle = rng.Next(3),
                AccentColor = rulerColors[rng.Next(rulerColors.Length)],
                Scale = 1.0
            });
            _guests.Add(new DancingGuest
            {
                Kind = 1, // #2 Pencil
                BaseXFraction = 0.72 + (rng.NextDouble() - 0.5) * 0.06,
                PhaseOffset = rng.NextDouble() * Math.PI * 2.0,
                DanceStyle = rng.Next(3),
                AccentColor = pencilColors[rng.Next(pencilColors.Length)],
                Scale = 1.0
            });

            double[] internSlots = { 0.35, 0.45, 0.55, 0.63 };
            for (int i = 0; i < 4; i++)
            {
                _guests.Add(new DancingGuest
                {
                    Kind = 2, // Paperclip Intern
                    BaseXFraction = internSlots[i] + (rng.NextDouble() - 0.5) * 0.03,
                    PhaseOffset = i * 0.85 + rng.NextDouble() * 0.5,
                    DanceStyle = rng.Next(3),
                    AccentColor = _palette[i % _palette.Length],
                    Scale = 0.76 + rng.NextDouble() * 0.14
                });
            }

            _isActive = true;
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            if (_elapsed < TotalDuration - 1.1)
            {
                _noteSpawnTimer -= dt;
                if (_noteSpawnTimer <= 0.0 && _notes.Count < 42)
                {
                    _noteSpawnTimer = 0.14;
                    // Spawn musical notes rising from both corner speakers & across the dance floor!
                    double x;
                    int zone = _rng.Next(3);
                    if (zone == 0) x = 40.0 + _rng.NextDouble() * 110.0;
                    else if (zone == 1) x = Math.Max(40.0, width - 150.0 + _rng.NextDouble() * 110.0);
                    else x = width * (0.18 + _rng.NextDouble() * 0.64);

                    _notes.Add(new PartyNote
                    {
                        Pos = new Point(x, height - 90.0 - _rng.NextDouble() * 60.0),
                        Vy = -(68.0 + _rng.NextDouble() * 58.0),
                        SwayPhase = _rng.NextDouble() * Math.PI * 2.0,
                        Age = 0.0,
                        Lifetime = 2.6 + _rng.NextDouble() * 1.4,
                        Glyph = _rng.Next(3),
                        Color = _palette[_rng.Next(_palette.Length)]
                    });
                }
            }

            for (int i = _notes.Count - 1; i >= 0; i--)
            {
                PartyNote n = _notes[i];
                n.Age += dt;
                if (n.Age >= n.Lifetime || n.Pos.Y < -30.0)
                {
                    _notes.RemoveAt(i);
                    continue;
                }
                n.Pos = new Point(n.Pos.X + Math.Sin(n.Age * 3.8 + n.SwayPhase) * 26.0 * dt, n.Pos.Y + n.Vy * dt);
            }

            if (_elapsed >= TotalDuration)
            {
                _isActive = false;
            }
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double intro = OverlayDrawUtil.SmoothStep(_elapsed / 0.65);
            double outro = _elapsed > TotalDuration - 0.95 ? 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - (TotalDuration - 0.95)) / 0.95) : 1.0;
            double env = intro * outro;
            if (env <= 0.01) return;

            double beatPhase = (_elapsed * _beatHz) % 1.0;
            double bassThump = Math.Pow(1.0 - beatPhase, 2.4); // Punchy thump right on every downbeat!

            dc.PushOpacity(env);

            // 1. Sweeping translucent disco spotlights & lighting rig along the top of the screen
            DrawDiscoLightsAndBall(dc, width, height, env, bassThump);

            // 2. Two thumping retro hi-fi tower speakers rolled into bottom-left & bottom-right corners!
            double speakerSlide = (1.0 - intro) * 140.0 + (1.0 - outro) * 140.0;
            DrawCornerSpeaker(dc, new Point(18.0 - speakerSlide, height - 156.0), bassThump, isRight: false);
            DrawCornerSpeaker(dc, new Point(width - 114.0 + speakerSlide, height - 156.0), bassThump, isRight: true);

            // 3. Dancing stationery crew: Googly-Eyed Ruler, Googly-Eyed Pencil, & 4 Paperclip Interns!
            double crewSlideY = (1.0 - intro) * 180.0 + (1.0 - outro) * 180.0;
            for (int i = 0; i < _guests.Count; i++)
            {
                DancingGuest g = _guests[i];
                double gx = width * g.BaseXFraction;
                double hop = Math.Abs(Math.Sin(_elapsed * Math.PI * _beatHz + g.PhaseOffset)) * 28.0;
                double gy = height - 92.0 - hop + crewSlideY;
                double sway = Math.Sin(_elapsed * Math.PI * _beatHz + g.PhaseOffset) * 14.0;
                double spinX = g.DanceStyle == 2 ? Math.Cos(_elapsed * 3.8 + g.PhaseOffset) : 1.0;
                if (Math.Abs(spinX) < 0.12) spinX = spinX < 0 ? -0.12 : 0.12;

                dc.PushTransform(new TranslateTransform(gx, gy));
                dc.PushTransform(new ScaleTransform(g.Scale * spinX, g.Scale));
                dc.PushTransform(new RotateTransform(sway));

                if (g.Kind == 0) DrawGooglyRuler(dc, g.AccentColor);
                else if (g.Kind == 1) DrawGooglyPencil(dc, g.AccentColor);
                else DrawMiniInternClippy(dc, g.AccentColor);

                dc.Pop();
                dc.Pop();
                dc.Pop();
            }

            // 4. Colorful musical notes drifting all the way up the screen!
            for (int i = 0; i < _notes.Count; i++)
            {
                PartyNote n = _notes[i];
                double p = n.Age / n.Lifetime;
                double alpha = Math.Sin(p * Math.PI);
                if (alpha <= 0.03) continue;

                SolidColorBrush nb = OverlayDrawUtil.CreateBrush(n.Color);
                Pen np = OverlayDrawUtil.CreatePen(n.Color, 2.2);
                dc.PushOpacity(alpha * 0.92);
                DrawMusicGlyph(dc, n.Pos, n.Glyph, nb, np);
                dc.Pop();
            }

            dc.Pop();
        }

        private void DrawDiscoLightsAndBall(DrawingContext dc, double width, double height, double env, double bassThump)
        {
            double dropY = (1.0 - env) * -90.0;

            // Top black stage truss bar
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(225, 26, 28, 36)), null, new Rect(0.0, dropY, width, 16.0));

            // 6 multi-colored disco lamps casting sweeping translucent conical beams!
            const int lampCount = 6;
            for (int i = 0; i < lampCount; i++)
            {
                double lx = width * (0.10 + (0.80 * i) / (lampCount - 1));
                double ly = 14.0 + dropY;
                Color col = _palette[i % _palette.Length];

                double sweepAngle = Math.Sin(_elapsed * (1.8 + (i % 3) * 0.55) + i * 1.1) * 0.52;
                double beamLen = height * 0.85;
                double spread = 0.14 + bassThump * 0.04;

                Point p1 = new Point(lx + Math.Sin(sweepAngle - spread) * beamLen, ly + Math.Cos(sweepAngle - spread) * beamLen);
                Point p2 = new Point(lx + Math.Sin(sweepAngle + spread) * beamLen, ly + Math.Cos(sweepAngle + spread) * beamLen);

                LinearGradientBrush coneBrush = new LinearGradientBrush(
                    Color.FromArgb((byte)(68 + bassThump * 34), col.R, col.G, col.B),
                    Color.FromArgb(0, col.R, col.G, col.B),
                    new Point(0.5, 0.0),
                    new Point(0.5, 1.0));
                coneBrush.Freeze();

                StreamGeometry cone = new StreamGeometry();
                using (StreamGeometryContext ctx = cone.Open())
                {
                    ctx.BeginFigure(new Point(lx, ly), isFilled: true, isClosed: true);
                    ctx.LineTo(p1, isStroked: false, isSmoothJoin: false);
                    ctx.LineTo(p2, isStroked: false, isSmoothJoin: false);
                }
                cone.Freeze();
                dc.DrawGeometry(coneBrush, null, cone);

                // Glowing lamp housing bulb
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(col), OverlayDrawUtil.CreatePen(Color.FromRgb(22, 24, 30), 1.5), new Point(lx, ly + 4.0), 10.0, 7.5);
                dc.DrawEllipse(Brushes.White, null, new Point(lx, ly + 3.0), 4.0, 2.8);
            }

            // Classic spinning mirrored disco ball hanging from center top!
            Point ballCenter = new Point(width * 0.5, 58.0 + dropY);
            dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromRgb(176, 182, 196), 2.2), new Point(ballCenter.X, dropY), new Point(ballCenter.X, ballCenter.Y - 26.0));

            RadialGradientBrush mirrorBall = new RadialGradientBrush(Color.FromRgb(245, 248, 255), Color.FromRgb(118, 128, 148));
            mirrorBall.Freeze();
            dc.DrawEllipse(mirrorBall, OverlayDrawUtil.CreatePen(Color.FromRgb(64, 70, 86), 1.6), ballCenter, 26.0, 26.0);

            // Sparkling rotating mirror tiles & reflected color glints
            for (int f = 0; f < 10; f++)
            {
                double a = _elapsed * 2.8 + f * 0.62;
                double fx = ballCenter.X + Math.Sin(a) * 18.0;
                double fy = ballCenter.Y + ((f % 5) - 2) * 8.5;
                if (Math.Cos(a) > -0.2)
                {
                    Color fc = (f % 3 == 0) ? Colors.White : _palette[f % _palette.Length];
                    dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(200, fc.R, fc.G, fc.B)), null, new Rect(fx - 3.0, fy - 2.5, 6.0, 5.0));
                }
            }
        }

        private void DrawCornerSpeaker(DrawingContext dc, Point topLeft, double bassThump, bool isRight)
        {
            double w = 96.0;
            double h = 148.0;
            double thumpScale = 1.0 + bassThump * 0.055;
            Point center = new Point(topLeft.X + w * 0.5, topLeft.Y + h * 0.5);

            dc.PushTransform(new ScaleTransform(thumpScale, thumpScale, center.X, topLeft.Y + h));

            // Retro dark charcoal hi-fi cabinet with metallic trim
            Pen outline = OverlayDrawUtil.CreatePen(Color.FromRgb(18, 20, 26), 2.2);
            dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(38, 42, 52)), outline, new Rect(topLeft.X, topLeft.Y, w, h), 7.0, 7.0);
            dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(26, 28, 36)), null, new Rect(topLeft.X + 7.0, topLeft.Y + 7.0, w - 14.0, h - 14.0), 4.0, 4.0);

            // Upper tweeter cone
            Point tweeter = new Point(center.X, topLeft.Y + 38.0);
            double tPulse = 1.0 + bassThump * 0.14;
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(56, 62, 74)), OverlayDrawUtil.CreatePen(Color.FromRgb(142, 150, 168), 2.0), tweeter, 19.0 * tPulse, 19.0 * tPulse);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(24, 26, 32)), null, tweeter, 7.5 * tPulse, 7.5 * tPulse);

            // Big lower bass woofer cone pumping hard on the beat!
            Point woofer = new Point(center.X, topLeft.Y + 102.0);
            double wPulse = 1.0 + bassThump * 0.20;
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(52, 56, 68)), OverlayDrawUtil.CreatePen(Color.FromRgb(168, 176, 194), 2.6), woofer, 32.0 * wPulse, 32.0 * wPulse);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(24, 26, 34)), null, woofer, 13.0 * wPulse, 13.0 * wPulse);

            // Pulsing neon sound-wave arcs radiating inward from the woofer!
            if (bassThump > 0.25)
            {
                Color waveCol = _palette[isRight ? 1 : 0];
                Pen wavePen = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(180 * bassThump), waveCol.R, waveCol.G, waveCol.B), 2.4);
                double dir = isRight ? -1.0 : 1.0;
                double arcX = isRight ? topLeft.X - 10.0 - (1.0 - bassThump) * 26.0 : topLeft.X + w + 10.0 + (1.0 - bassThump) * 26.0;
                StreamGeometry arc = new StreamGeometry();
                using (StreamGeometryContext ctx = arc.Open())
                {
                    ctx.BeginFigure(new Point(arcX, woofer.Y - 22.0), isFilled: false, isClosed: false);
                    ctx.QuadraticBezierTo(new Point(arcX + dir * 16.0, woofer.Y), new Point(arcX, woofer.Y + 22.0), isStroked: true, isSmoothJoin: true);
                }
                arc.Freeze();
                dc.DrawGeometry(null, wavePen, arc);
            }

            dc.Pop();
        }

        private static void DrawGooglyRuler(DrawingContext dc, Color bodyColor)
        {
            Pen outline = OverlayDrawUtil.CreatePen(Color.FromRgb(48, 36, 18), 1.8);
            SolidColorBrush body = OverlayDrawUtil.CreateBrush(bodyColor);

            // Tall dancing wooden/plastic ruler!
            dc.DrawRoundedRectangle(body, outline, new Rect(-18.0, -76.0, 36.0, 148.0), 3.0, 3.0);

            // Crisp ruler measurement tick marks along left edge
            Pen tickPen = OverlayDrawUtil.CreatePen(Color.FromRgb(42, 34, 20), 1.3);
            for (int t = 0; t < 13; t++)
            {
                double ty = -66.0 + t * 11.0;
                double len = (t % 2 == 0) ? 12.0 : 7.0;
                dc.DrawLine(tickPen, new Point(-17.0, ty), new Point(-17.0 + len, ty));
            }

            // Big hilarious googly eyes & happy smile!
            DrawCartoonGooglyEyes(dc, new Point(-6.5, -24.0), new Point(7.5, -22.0), 7.4);
            StreamGeometry smile = new StreamGeometry();
            using (StreamGeometryContext ctx = smile.Open())
            {
                ctx.BeginFigure(new Point(-7.0, -6.0), isFilled: false, isClosed: false);
                ctx.QuadraticBezierTo(new Point(1.0, 5.0), new Point(9.0, -6.0), isStroked: true, isSmoothJoin: true);
            }
            smile.Freeze();
            dc.DrawGeometry(null, outline, smile);
        }

        private static void DrawGooglyPencil(DrawingContext dc, Color bodyColor)
        {
            Pen outline = OverlayDrawUtil.CreatePen(Color.FromRgb(38, 30, 18), 1.8);

            // Pink rubber eraser cap + silver ferrule
            dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(242, 134, 158)), outline, new Rect(-12.0, -76.0, 24.0, 18.0), 5.0, 5.0);
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(198, 204, 218)), outline, new Rect(-12.5, -60.0, 25.0, 10.0));

            // Hexagonal #2 pencil barrel
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(bodyColor), outline, new Rect(-12.0, -50.0, 24.0, 94.0));
            dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromArgb(65, 0, 0, 0), 1.2), new Point(-4.0, -50.0), new Point(-4.0, 44.0));
            dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromArgb(65, 0, 0, 0), 1.2), new Point(4.0, -50.0), new Point(4.0, 44.0));

            // Sharpened wooden cone + graphite tip!
            StreamGeometry woodTip = new StreamGeometry();
            using (StreamGeometryContext ctx = woodTip.Open())
            {
                ctx.BeginFigure(new Point(-12.0, 44.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(0.0, 74.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(12.0, 44.0), isStroked: true, isSmoothJoin: false);
            }
            woodTip.Freeze();
            dc.DrawGeometry(OverlayDrawUtil.CreateBrush(Color.FromRgb(234, 198, 146)), outline, woodTip);

            StreamGeometry lead = new StreamGeometry();
            using (StreamGeometryContext ctx = lead.Open())
            {
                ctx.BeginFigure(new Point(-4.2, 63.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(0.0, 74.0), isStroked: false, isSmoothJoin: false);
                ctx.LineTo(new Point(4.2, 63.0), isStroked: false, isSmoothJoin: false);
            }
            lead.Freeze();
            dc.DrawGeometry(OverlayDrawUtil.CreateBrush(Color.FromRgb(32, 34, 42)), null, lead);

            DrawCartoonGooglyEyes(dc, new Point(-6.0, -18.0), new Point(6.5, -16.0), 7.2);
        }

        private static void DrawMiniInternClippy(DrawingContext dc, Color partyTieColor)
        {
            Pen wireOuter = OverlayDrawUtil.CreatePen(Color.FromRgb(52, 56, 72), 6.4);
            Pen wireInner = OverlayDrawUtil.CreatePen(Color.FromRgb(186, 194, 214), 3.2);

            StreamGeometry wire = new StreamGeometry();
            using (StreamGeometryContext ctx = wire.Open())
            {
                ctx.BeginFigure(new Point(-6.0, 8.0), isFilled: false, isClosed: false);
                ctx.LineTo(new Point(-4.0, 32.0), isStroked: true, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(4.0, 40.0), new Point(10.0, 30.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(10.0, -24.0), isStroked: true, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(-2.0, -48.0), new Point(-16.0, -24.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(-12.0, 42.0), isStroked: true, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(4.0, 56.0), new Point(18.0, 38.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(22.0, -2.0), isStroked: true, isSmoothJoin: true);
            }
            wire.Freeze();
            dc.DrawGeometry(null, wireOuter, wire);
            dc.DrawGeometry(null, wireInner, wire);

            // Cute tiny party hat on each dancing intern!
            StreamGeometry hat = new StreamGeometry();
            using (StreamGeometryContext ctx = hat.Open())
            {
                ctx.BeginFigure(new Point(-12.0, -34.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(-2.0, -56.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(8.0, -34.0), isStroked: true, isSmoothJoin: false);
            }
            hat.Freeze();
            dc.DrawGeometry(OverlayDrawUtil.CreateBrush(partyTieColor), OverlayDrawUtil.CreatePen(Color.FromRgb(28, 30, 38), 1.2), hat);

            DrawCartoonGooglyEyes(dc, new Point(-11.0, -14.0), new Point(9.0, -10.0), 8.2);
        }

        private static void DrawCartoonGooglyEyes(DrawingContext dc, Point left, Point right, double r)
        {
            Pen rim = OverlayDrawUtil.CreatePen(Color.FromRgb(28, 30, 38), 1.5);
            dc.DrawEllipse(Brushes.White, rim, left, r, r);
            dc.DrawEllipse(Brushes.Black, null, new Point(left.X + 1.2, left.Y + 0.8), r * 0.44, r * 0.44);
            dc.DrawEllipse(Brushes.White, null, new Point(left.X + 0.2, left.Y - 0.6), r * 0.16, r * 0.16);

            dc.DrawEllipse(Brushes.White, rim, right, r, r);
            dc.DrawEllipse(Brushes.Black, null, new Point(right.X - 0.8, right.Y + 0.8), r * 0.44, r * 0.44);
            dc.DrawEllipse(Brushes.White, null, new Point(right.X - 1.8, right.Y - 0.6), r * 0.16, r * 0.16);
        }

        private static void DrawMusicGlyph(DrawingContext dc, Point pt, int glyph, Brush fill, Pen pen)
        {
            if (glyph == 0)
            {
                dc.DrawEllipse(fill, null, pt, 5.0, 3.6);
                Point top = new Point(pt.X + 4.2, pt.Y - 16.0);
                dc.DrawLine(pen, new Point(pt.X + 4.2, pt.Y), top);
                StreamGeometry flag = new StreamGeometry();
                using (StreamGeometryContext ctx = flag.Open())
                {
                    ctx.BeginFigure(top, isFilled: false, isClosed: false);
                    ctx.QuadraticBezierTo(new Point(top.X + 9.0, top.Y + 3.0), new Point(top.X + 6.5, top.Y + 10.0), isStroked: true, isSmoothJoin: true);
                }
                flag.Freeze();
                dc.DrawGeometry(null, pen, flag);
            }
            else
            {
                Point right = new Point(pt.X + 12.0, pt.Y - 2.5);
                dc.DrawEllipse(fill, null, pt, 4.4, 3.2);
                dc.DrawEllipse(fill, null, right, 4.4, 3.2);
                Point lt = new Point(pt.X + 3.6, pt.Y - 15.0);
                Point rt = new Point(right.X + 3.6, right.Y - 15.0);
                dc.DrawLine(pen, new Point(pt.X + 3.6, pt.Y), lt);
                dc.DrawLine(pen, new Point(right.X + 3.6, right.Y), rt);
                dc.DrawLine(pen, lt, rt);
                if (glyph == 2)
                {
                    dc.DrawLine(pen, new Point(lt.X, lt.Y + 4.0), new Point(rt.X, rt.Y + 4.0));
                }
            }
        }

        public void Clear()
        {
            _guests.Clear();
            _notes.Clear();
            _isActive = false;
        }
    }

    internal sealed class ClippyPartyAnnoyance : IAnnoyanceModule
    {
        private ClippyPartyOverlayEffect? _effect;
        private double _elapsed;
        private double _musicLoopTimer;

        public string Id => "ClippyParty";
        public string MenuTitle => "Clippy Party! (Stationery Disco)";
        public string ToggleTitle => "Clippy Party! (Stationery Disco)";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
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
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            _effect = new ClippyPartyOverlayEffect();
            _effect.Begin(ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _elapsed = 0.0;
            _musicLoopTimer = 0.0;

            ctx.Clippy.CustomPropDrawer = DrawDiscoShadesProp;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Sounds.PlayDiscoPartyLoop();
            _musicLoopTimer = 2.65;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.Clippy.ClearAmbientOverrides();
                ctx.Clippy.SetBouncePose(0.0, 1.0);
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "WHOO!! Nothing boosts Q4 morale like an unscheduled stationery disco rave! Ruler and Pencil say hi — same time tomorrow?!",
                    "Turn the music down!");
                return false;
            }

            _elapsed += dt;
            _musicLoopTimer -= dt;
            if (_musicLoopTimer <= 0.0 && _elapsed < 6.4)
            {
                ctx.Sounds.PlayDiscoPartyLoop();
                _musicLoopTimer = 2.65;
            }

            // Clippy dances joyfully in sync with the disco beat!
            double beat = _elapsed * Math.PI * _effect.BeatHz;
            double hop = Math.Abs(Math.Sin(beat)) * 18.0;
            double groove = Math.Sin(beat);

            ctx.Clippy.AmbientOffsetY = -hop;
            ctx.Clippy.AmbientTiltOffsetDeg = groove * 15.0;
            ctx.Clippy.OverrideArmTipPoint = new Point(132.0 + groove * 16.0, 88.0 - Math.Abs(groove) * 24.0);
            ctx.Clippy.OverrideLeftBrowLift = -5.5 + groove * 3.0;
            ctx.Clippy.OverrideRightBrowLift = -5.5 - groove * 3.0;
            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("ClippyParty");
            ctx.Clippy.ClearAmbientOverrides();
            _effect = null;
        }

        private void DrawDiscoShadesProp(DrawingContext dc, Point armTip)
        {
            // Retro neon party sunglasses perched coolly over Clippy's googly eyes!
            Pen frame = ClippyCanvas.CreateFrozenPen(Color.FromRgb(24, 26, 36), 2.2);
            LinearGradientBrush lens = new LinearGradientBrush(
                Color.FromArgb(205, 42, 224, 255),
                Color.FromArgb(205, 255, 42, 168),
                new Point(0.0, 0.0),
                new Point(1.0, 1.0));
            lens.Freeze();

            dc.PushTransform(new RotateTransform(6.0, 88.0, 78.0));
            dc.DrawRoundedRectangle(lens, frame, new Rect(53.0, 64.0, 29.0, 18.0), 4.0, 4.0);
            dc.DrawRoundedRectangle(lens, frame, new Rect(90.0, 66.0, 29.0, 18.0), 4.0, 4.0);
            dc.DrawLine(frame, new Point(82.0, 72.0), new Point(90.0, 73.0));
            dc.Pop();
        }
    }
}
