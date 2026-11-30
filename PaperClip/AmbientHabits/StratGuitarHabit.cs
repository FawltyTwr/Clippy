using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Clippy straps on a glossy electric Stratocaster guitar (candy-apple red, sunburst, surf green,
    /// lake placid blue, or olympic white), silently shreds randomized rock solo moves in his corner,
    /// and sends colorful randomized musical notes floating into the air.
    /// </summary>
    public sealed class StratGuitarHabit : IAmbientHabit
    {
        private readonly struct GuitarFinish
        {
            public readonly Color BodyLight;
            public readonly Color BodyDark;
            public readonly Color Pickguard;

            public GuitarFinish(Color bodyLight, Color bodyDark, Color pickguard)
            {
                BodyLight = bodyLight;
                BodyDark = bodyDark;
                Pickguard = pickguard;
            }
        }

        private static readonly GuitarFinish[] Finishes =
        {
            // Classic Candy-Apple Red Strat (weighted twice so Red appears often!)
            new GuitarFinish(Color.FromRgb(238, 36, 42), Color.FromRgb(152, 14, 22), Color.FromRgb(248, 248, 244)),
            new GuitarFinish(Color.FromRgb(238, 36, 42), Color.FromRgb(152, 14, 22), Color.FromRgb(248, 248, 244)),
            // 2-Tone Vintage Sunburst
            new GuitarFinish(Color.FromRgb(244, 174, 48), Color.FromRgb(78, 32, 14), Color.FromRgb(246, 242, 226)),
            // 1960s Surf Green
            new GuitarFinish(Color.FromRgb(126, 228, 198), Color.FromRgb(56, 168, 142), Color.FromRgb(246, 248, 244)),
            // Lake Placid Metallic Blue
            new GuitarFinish(Color.FromRgb(56, 152, 242), Color.FromRgb(22, 68, 148), Color.FromRgb(244, 246, 250)),
            // Olympic White w/ Tortoise Pickguard
            new GuitarFinish(Color.FromRgb(248, 246, 236), Color.FromRgb(204, 198, 182), Color.FromRgb(142, 46, 28))
        };

        private static readonly Color[] NotePalette =
        {
            Color.FromRgb(236, 52, 92),
            Color.FromRgb(42, 168, 242),
            Color.FromRgb(244, 168, 28),
            Color.FromRgb(148, 72, 238),
            Color.FromRgb(38, 188, 112),
            Color.FromRgb(44, 52, 74)
        };

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Pen OutlinePen;
        private static readonly SolidColorBrush MapleNeckBrush;
        private static readonly Pen StringPen;
        private static readonly SolidColorBrush ChromeBrush;
        private static readonly Pen StrapPen;

        private GuitarFinish _finish = Finishes[0];
        private int _soloStyle; // 0 = classic strum groove, 1 = frantic shred solo, 2 = dramatic rockstar lean-back & whammy dive
        private double _strumSpeed = 14.0;
        private int _noteSeed;
        private double _elapsed;
        private double _wearAlpha;

        public string Id => "StratGuitar";
        public double DurationSeconds => 5.4;

        static StratGuitarHabit()
        {
            SolidColorBrush outline = new SolidColorBrush(Color.FromRgb(28, 30, 38));
            outline.Freeze();
            OutlinePen = new Pen(outline, 1.35);
            OutlinePen.Freeze();

            MapleNeckBrush = new SolidColorBrush(Color.FromRgb(228, 190, 126));
            MapleNeckBrush.Freeze();

            SolidColorBrush str = new SolidColorBrush(Color.FromArgb(185, 224, 230, 242));
            str.Freeze();
            StringPen = new Pen(str, 0.7);
            StringPen.Freeze();

            ChromeBrush = new SolidColorBrush(Color.FromRgb(210, 216, 228));
            ChromeBrush.Freeze();

            SolidColorBrush strap = new SolidColorBrush(Color.FromRgb(36, 38, 46));
            strap.Freeze();
            StrapPen = new Pen(strap, 4.2)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            StrapPen.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _finish = Finishes[rng.Next(Finishes.Length)];
            _soloStyle = rng.Next(3);
            _strumSpeed = _soloStyle == 1 ? 22.0 + rng.NextDouble() * 6.0 : 12.0 + rng.NextDouble() * 5.0;
            _noteSeed = rng.Next(1000, 99999);
            _elapsed = 0.0;
            _wearAlpha = 0.0;

            canvas.AmbientForegroundDrawer = DrawStratocaster;
            canvas.AmbientWorldForegroundDrawer = DrawFloatingRockNotes;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            double enter = SmoothStep(elapsedSeconds / 0.45);
            double exit = elapsedSeconds > 4.80 ? 1.0 - SmoothStep((elapsedSeconds - 4.80) / 0.60) : 1.0;
            _wearAlpha = enter * exit;

            double groove = (elapsedSeconds > 0.40 && elapsedSeconds < 4.75) ? _wearAlpha : 0.0;
            double strum = Math.Sin(elapsedSeconds * _strumSpeed);

            // Wire arm strums vigorously across the pickups!
            Point strumTarget = new Point(100.0 + strum * 8.0, 134.0 + Math.Cos(elapsedSeconds * _strumSpeed) * 11.0);
            canvas.OverrideArmTipPoint = _wearAlpha > 0.04 ? Lerp(RestArmTip, strumTarget, _wearAlpha) : (Point?)null;

            if (_soloStyle == 0)
            {
                // Classic rhythmic rock groove bounce
                double beat = Math.Abs(Math.Sin(elapsedSeconds * 5.2));
                canvas.AmbientTiltOffsetDeg = (Math.Sin(elapsedSeconds * 5.2) * 10.0) * groove;
                canvas.AmbientOffsetY = (-beat * 6.0) * groove;
                canvas.AmbientSquintAmount = 0.42 * groove;
                canvas.OverrideLeftBrowLift = (-4.5 + beat * 3.5) * groove;
                canvas.OverrideRightBrowLift = (-4.5 + beat * 3.5) * groove;
            }
            else if (_soloStyle == 1)
            {
                // High-energy frantic guitar shred solo!
                double shred = Math.Sin(elapsedSeconds * 11.5);
                canvas.AmbientTiltOffsetDeg = (shred * 13.5 - 4.0) * groove;
                canvas.AmbientOffsetX = Math.Sin(elapsedSeconds * 14.0) * 3.0 * groove;
                canvas.AmbientOffsetY = -Math.Abs(shred) * 7.5 * groove;
                canvas.AmbientSquintAmount = 0.68 * groove;
                canvas.OverrideLeftBrowLift = -6.0 * groove;
                canvas.OverrideRightBrowLift = 2.0 * groove;
                canvas.OverrideLeftBrowTilt = -12.0 * groove;
                canvas.OverrideRightBrowTilt = 14.0 * groove;
            }
            else
            {
                // Dramatic rockstar lean-back & whammy-bar dive!
                double dive = Math.Sin(elapsedSeconds * 2.8);
                canvas.AmbientTiltOffsetDeg = (-14.0 + dive * 16.0) * groove;
                canvas.AmbientOffsetY = (-4.0 + Math.Abs(dive) * 6.0) * groove;
                canvas.AmbientSquintAmount = 0.78 * groove;
                canvas.OverrideLeftBrowLift = -7.5 * groove;
                canvas.OverrideRightBrowLift = -7.5 * groove;
                canvas.OverrideLeftBrowTilt = -10.0 * groove;
                canvas.OverrideRightBrowTilt = 10.0 * groove;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _wearAlpha = 0.0;
            canvas.AmbientForegroundDrawer = null;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawStratocaster(DrawingContext dc, Point armTip)
        {
            if (_wearAlpha <= 0.02)
            {
                return;
            }

            LinearGradientBrush bodyBrush = new LinearGradientBrush(
                _finish.BodyLight,
                _finish.BodyDark,
                new Point(0.2, 0.1),
                new Point(0.85, 0.9));
            bodyBrush.Freeze();

            SolidColorBrush guardBrush = new SolidColorBrush(_finish.Pickguard);
            guardBrush.Freeze();

            dc.PushOpacity(_wearAlpha);

            // Black rock guitar strap slung over Clippy's left shoulder wire
            dc.DrawLine(StrapPen, new Point(70.0, 96.0), new Point(112.0, 146.0));

            double guitarSway = Math.Sin(_elapsed * (_soloStyle == 1 ? 11.5 : 5.2)) * 5.0;
            double tiltDeg = _soloStyle == 2 ? -34.0 + guitarSway : -26.0 + guitarSway;

            dc.PushTransform(new TranslateTransform(98.0, 138.0));
            dc.PushTransform(new RotateTransform(tiltDeg));

            // 1. Iconic double-cutaway Stratocaster body!
            StreamGeometry body = new StreamGeometry();
            using (StreamGeometryContext ctx = body.Open())
            {
                // Lower bout -> waist -> upper horn -> neck pocket -> lower horn -> lower bout
                ctx.BeginFigure(new Point(-16.0, -4.0), isFilled: true, isClosed: true);
                // Upper horn (longer Strat horn)
                ctx.BezierTo(new Point(-26.0, -24.0), new Point(-6.0, -30.0), new Point(-2.0, -14.0), isStroked: true, isSmoothJoin: true);
                // Neck pocket
                ctx.LineTo(new Point(6.0, -14.0), isStroked: true, isSmoothJoin: false);
                // Lower horn (shorter treble cutaway)
                ctx.BezierTo(new Point(10.0, -22.0), new Point(22.0, -16.0), new Point(16.0, -2.0), isStroked: true, isSmoothJoin: true);
                // Contoured Strat waist & big lower bout
                ctx.BezierTo(new Point(28.0, 10.0), new Point(22.0, 26.0), new Point(4.0, 26.0), isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(-16.0, 26.0), new Point(-26.0, 12.0), new Point(-16.0, -4.0), isStroked: true, isSmoothJoin: true);
            }
            body.Freeze();
            dc.DrawGeometry(bodyBrush, OutlinePen, body);

            // 2. Classic white/cream Strat pickguard
            StreamGeometry guard = new StreamGeometry();
            using (StreamGeometryContext ctx = guard.Open())
            {
                ctx.BeginFigure(new Point(-9.0, -8.0), isFilled: true, isClosed: true);
                ctx.QuadraticBezierTo(new Point(-1.0, -15.0), new Point(9.0, -10.0), isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(16.0, 2.0), new Point(12.0, 16.0), new Point(-2.0, 14.0), isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(-14.0, 12.0), new Point(-15.0, 0.0), new Point(-9.0, -8.0), isStroked: true, isSmoothJoin: true);
            }
            guard.Freeze();
            dc.DrawGeometry(guardBrush, OutlinePen, guard);

            // 3. Three signature single-coil Strat pickups + bridge & chrome whammy bar!
            SolidColorBrush pickupBrush = new SolidColorBrush(Color.FromRgb(42, 44, 52));
            pickupBrush.Freeze();
            dc.DrawRoundedRectangle(pickupBrush, null, new Rect(-6.0, -6.0, 12.0, 3.0), 1.0, 1.0);
            dc.DrawRoundedRectangle(pickupBrush, null, new Rect(-6.0, 0.0, 12.0, 3.0), 1.0, 1.0);
            dc.PushTransform(new RotateTransform(-12.0, 0.0, 7.5));
            dc.DrawRoundedRectangle(pickupBrush, null, new Rect(-6.0, 6.0, 12.0, 3.0), 1.0, 1.0);
            dc.Pop();

            // Chrome tremolo bridge + whammy bar
            dc.DrawRectangle(ChromeBrush, OutlinePen, new Rect(-7.0, 13.0, 14.0, 5.0));
            Pen whammyPen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(215, 222, 232), 1.5);
            dc.DrawLine(whammyPen, new Point(5.0, 15.0), new Point(15.0, 8.0));

            // 4. Maple neck & classic 6-in-line Fender headstock pointing up-left!
            dc.DrawRectangle(MapleNeckBrush, OutlinePen, new Rect(-3.6, -54.0, 7.2, 42.0));
            // Frets along the maple fretboard
            Pen fretPen = ClippyCanvas.CreateFrozenPen(Color.FromArgb(140, 120, 92, 56), 0.8);
            for (int f = 0; f < 7; f++)
            {
                double fy = -16.0 - f * 5.2;
                dc.DrawLine(fretPen, new Point(-3.4, fy), new Point(3.4, fy));
            }

            // Iconic contoured Strat headstock + 6 tuning pegs
            StreamGeometry headstock = new StreamGeometry();
            using (StreamGeometryContext ctx = headstock.Open())
            {
                ctx.BeginFigure(new Point(-3.6, -54.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(-7.5, -69.0), isStroked: true, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(-2.0, -76.0), new Point(5.0, -68.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(3.6, -54.0), isStroked: true, isSmoothJoin: true);
            }
            headstock.Freeze();
            dc.DrawGeometry(MapleNeckBrush, OutlinePen, headstock);
            for (int peg = 0; peg < 4; peg++)
            {
                dc.DrawEllipse(ChromeBrush, null, new Point(-7.0 - peg * 0.4, -56.5 - peg * 3.4), 1.4, 1.4);
            }

            // Guitar strings running from bridge up to headstock
            for (int s = -1; s <= 1; s++)
            {
                dc.DrawLine(StringPen, new Point(s * 2.0, 13.0), new Point(s * 1.6, -56.0));
            }

            dc.Pop();
            dc.Pop();
            dc.Pop();
        }

        private void DrawFloatingRockNotes(DrawingContext dc)
        {
            if (_elapsed < 0.45 || _elapsed > 4.85)
            {
                return;
            }

            // 5 colorful randomized floating musical notes (eighth, beamed, & double-beamed) drifting upward!
            for (int i = 0; i < 5; i++)
            {
                int hash = (_noteSeed * 31 + i * 7919) & 0x7FFFFFFF;
                double period = 1.25 + (hash % 45) * 0.012;
                double phase = ((_elapsed - 0.45) + i * 0.34) % period;
                double p = phase / period;
                double alpha = Math.Sin(p * Math.PI);
                if (alpha <= 0.04) continue;

                Color noteColor = NotePalette[hash % NotePalette.Length];
                SolidColorBrush nb = new SolidColorBrush(noteColor);
                nb.Freeze();
                Pen np = new Pen(nb, 1.75) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                np.Freeze();

                double side = (i % 2 == 0) ? 1.0 : -1.0;
                double startX = side > 0 ? 128.0 + (hash % 20) : 44.0 - (hash % 16);
                double x = startX + side * p * (18.0 + (hash % 18)) + Math.Sin(p * Math.PI * 2.5 + i) * 7.0;
                double y = 112.0 - p * (68.0 + (hash % 24));
                double scale = 0.85 + (hash % 30) * 0.012;

                dc.PushOpacity(alpha * 0.92);
                dc.PushTransform(new ScaleTransform(scale, scale, x, y));

                int glyph = hash % 3;
                if (glyph == 0)
                {
                    // Single eighth note
                    dc.DrawEllipse(nb, null, new Point(x, y), 3.6, 2.6);
                    Point top = new Point(x + 3.0, y - 12.0);
                    dc.DrawLine(np, new Point(x + 3.0, y), top);
                    StreamGeometry flag = new StreamGeometry();
                    using (StreamGeometryContext ctx = flag.Open())
                    {
                        ctx.BeginFigure(top, isFilled: false, isClosed: false);
                        ctx.QuadraticBezierTo(new Point(top.X + 6.5, top.Y + 2.5), new Point(top.X + 4.5, top.Y + 7.5), isStroked: true, isSmoothJoin: true);
                    }
                    flag.Freeze();
                    dc.DrawGeometry(null, np, flag);
                }
                else if (glyph == 1)
                {
                    // Beamed eighth notes
                    Point rHead = new Point(x + 9.0, y - 2.2);
                    dc.DrawEllipse(nb, null, new Point(x, y), 3.2, 2.4);
                    dc.DrawEllipse(nb, null, rHead, 3.2, 2.4);
                    Point lt = new Point(x + 2.6, y - 11.5);
                    Point rt = new Point(rHead.X + 2.6, rHead.Y - 11.5);
                    dc.DrawLine(np, new Point(x + 2.6, y), lt);
                    dc.DrawLine(np, new Point(rHead.X + 2.6, rHead.Y), rt);
                    dc.DrawLine(np, lt, rt);
                }
                else
                {
                    // Double-beamed sixteenth notes (shredding!)
                    Point rHead = new Point(x + 9.5, y - 1.5);
                    dc.DrawEllipse(nb, null, new Point(x, y), 3.0, 2.2);
                    dc.DrawEllipse(nb, null, rHead, 3.0, 2.2);
                    Point lt = new Point(x + 2.4, y - 12.0);
                    Point rt = new Point(rHead.X + 2.4, rHead.Y - 12.0);
                    dc.DrawLine(np, new Point(x + 2.4, y), lt);
                    dc.DrawLine(np, new Point(rHead.X + 2.4, rHead.Y), rt);
                    dc.DrawLine(np, lt, rt);
                    dc.DrawLine(np, new Point(lt.X, lt.Y + 3.2), new Point(rt.X, rt.Y + 3.2));
                }

                dc.Pop();
                dc.Pop();
            }
        }

        private static Point Lerp(Point a, Point b, double t)
        {
            return new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        private static double SmoothStep(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
