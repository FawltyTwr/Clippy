using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// Full-screen overlay for Clippy's dartboard &amp; wild stray screen-sticking darts.
    /// </summary>
    internal sealed class DartThrowOverlayEffect : IOverlayEffect
    {
        private sealed class FlyingDart
        {
            public Point Start, Target, Current, Prev;
            public Color FlightColor;
            public double Elapsed, FlightDuration, ArcHeight;
            public bool HitsBoard;
            public bool BouncesOffWire;
            public string ScoreLabel = string.Empty;
        }

        private sealed class StuckDart
        {
            public Point Tip;
            public double AngleRad;
            public Color FlightColor;
            public double WobbleTimer;
            public bool OnGlass;
            public double[] CrackAngles = Array.Empty<double>();
            public double[] CrackLengths = Array.Empty<double>();
        }

        private sealed class BouncedDart
        {
            public Point Pos;
            public Vector Vel;
            public double AngleDeg, SpinDegPerSec;
            public Color FlightColor;
        }

        private sealed class ScorePopup
        {
            public Point Pos;
            public string Text = string.Empty;
            public Color Color;
            public double Elapsed;
        }

        private readonly List<FlyingDart> _flying = new List<FlyingDart>(8);
        private readonly List<StuckDart> _stuck = new List<StuckDart>(12);
        private readonly List<BouncedDart> _bounced = new List<BouncedDart>(4);
        private readonly List<ScorePopup> _popups = new List<ScorePopup>(12);
        private readonly Random _rng = new Random();
        private readonly Action<bool> _onImpactSound; // true = corkboard thunk, false = glass crack

        private Point _boardCenter;
        private double _boardRadius = 112.0;
        private int _boardTheme; // 0 = classic pub bristle, 1 = retro 90s neon, 2 = corkboard target
        private double _boardEnter;
        private bool _fadeRequested;
        private double _fadeDelayRemaining;
        private double _fadeElapsed;
        private bool _isActive;

        public DartThrowOverlayEffect(Action<bool> onImpactSound)
        {
            _onImpactSound = onImpactSound;
        }

        public string EffectId => "DartThrow";
        public bool IsActive => _isActive;
        public bool IsFlying => _flying.Count > 0;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 86;

        public Point BoardCenter => _boardCenter;
        public double BoardRadius => _boardRadius;

        public void Begin(double width, double height, Point clippyOverlayCenter, Random rng)
        {
            _flying.Clear();
            _stuck.Clear();
            _bounced.Clear();
            _popups.Clear();

            _boardTheme = rng.Next(3);
            _boardRadius = 98.0 + rng.NextDouble() * 24.0;

            // Place dartboard on the opposite side of the monitor from Clippy so darts fly dramatically across!
            bool clippyOnRight = clippyOverlayCenter.X > width * 0.5;
            double bx = clippyOnRight
                ? width * (0.18 + rng.NextDouble() * 0.28)
                : width * (0.54 + rng.NextDouble() * 0.28);
            double by = height * (0.24 + rng.NextDouble() * 0.34);

            _boardCenter = new Point(
                Math.Max(_boardRadius + 30.0, Math.Min(width - _boardRadius - 30.0, bx)),
                Math.Max(_boardRadius + 30.0, Math.Min(height - _boardRadius - 50.0, by)));

            _boardEnter = 0.0;
            _fadeRequested = false;
            _fadeDelayRemaining = 0.0;
            _fadeElapsed = 0.0;
            _isActive = true;
        }

        public void BeginFadeOut(double delaySeconds = 2.6)
        {
            _fadeRequested = true;
            _fadeDelayRemaining = Math.Max(0.0, delaySeconds);
            _fadeElapsed = 0.0;
        }

        public void LaunchDart(Point startPt, Point targetPt, Color flightColor, bool hitsBoard, bool bouncesOffWire, string scoreLabel)
        {
            double dist = (targetPt - startPt).Length;
            double duration = Math.Max(0.20, Math.Min(0.46, dist / 1650.0));
            _flying.Add(new FlyingDart
            {
                Start = startPt,
                Target = targetPt,
                Current = startPt,
                Prev = startPt,
                FlightColor = flightColor,
                Elapsed = 0.0,
                FlightDuration = duration,
                ArcHeight = 45.0 + Math.Min(110.0, dist * 0.14),
                HitsBoard = hitsBoard,
                BouncesOffWire = bouncesOffWire,
                ScoreLabel = scoreLabel
            });
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;

            if (_boardEnter < 1.0)
            {
                _boardEnter = Math.Min(1.0, _boardEnter + dt * 2.8);
            }

            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                FlyingDart d = _flying[i];
                d.Prev = d.Current;
                d.Elapsed += dt;
                double p = Math.Min(1.0, d.Elapsed / d.FlightDuration);
                double arc = Math.Sin(Math.PI * p) * d.ArcHeight;
                d.Current = new Point(
                    d.Start.X + (d.Target.X - d.Start.X) * p,
                    d.Start.Y + (d.Target.Y - d.Start.Y) * p - arc);

                if (p >= 1.0)
                {
                    _flying.RemoveAt(i);
                    double impactAngle = Math.Atan2(d.Current.Y - d.Prev.Y, d.Current.X - d.Prev.X);

                    if (d.BouncesOffWire)
                    {
                        _bounced.Add(new BouncedDart
                        {
                            Pos = d.Target,
                            Vel = new Vector((d.Start.X > d.Target.X ? 1.0 : -1.0) * (120.0 + _rng.NextDouble() * 90.0), -180.0 - _rng.NextDouble() * 80.0),
                            AngleDeg = impactAngle * 180.0 / Math.PI,
                            SpinDegPerSec = (_rng.Next(2) == 0 ? 1.0 : -1.0) * 580.0,
                            FlightColor = d.FlightColor
                        });
                        _popups.Add(new ScorePopup { Pos = d.Target, Text = "BOUNCE-OUT!", Color = Color.FromRgb(255, 196, 46), Elapsed = 0.0 });
                        _onImpactSound(true);
                    }
                    else
                    {
                        StuckDart stuck = new StuckDart
                        {
                            Tip = d.Target,
                            AngleRad = impactAngle,
                            FlightColor = d.FlightColor,
                            WobbleTimer = 1.0,
                            OnGlass = !d.HitsBoard
                        };

                        if (stuck.OnGlass)
                        {
                            int rays = 6 + _rng.Next(4);
                            stuck.CrackAngles = new double[rays];
                            stuck.CrackLengths = new double[rays];
                            for (int r = 0; r < rays; r++)
                            {
                                stuck.CrackAngles[r] = (Math.PI * 2.0 * r / rays) + (_rng.NextDouble() - 0.5) * 0.45;
                                stuck.CrackLengths[r] = 16.0 + _rng.NextDouble() * 28.0;
                            }
                            _popups.Add(new ScorePopup { Pos = d.Target, Text = "OOPS!", Color = Color.FromRgb(255, 86, 86), Elapsed = 0.0 });
                        }
                        else if (!string.IsNullOrEmpty(d.ScoreLabel))
                        {
                            Color popCol = d.ScoreLabel.Contains("BULLSEYE") ? Color.FromRgb(255, 224, 48) : Color.FromRgb(118, 248, 146);
                            _popups.Add(new ScorePopup { Pos = d.Target, Text = d.ScoreLabel, Color = popCol, Elapsed = 0.0 });
                        }

                        _stuck.Add(stuck);
                        _onImpactSound(d.HitsBoard);
                    }
                }
            }

            for (int i = 0; i < _stuck.Count; i++)
            {
                if (_stuck[i].WobbleTimer > 0.0)
                {
                    _stuck[i].WobbleTimer = Math.Max(0.0, _stuck[i].WobbleTimer - dt * 1.65);
                }
            }

            for (int i = _bounced.Count - 1; i >= 0; i--)
            {
                BouncedDart b = _bounced[i];
                b.Vel = new Vector(b.Vel.X, b.Vel.Y + 980.0 * dt);
                b.Pos = new Point(b.Pos.X + b.Vel.X * dt, b.Pos.Y + b.Vel.Y * dt);
                b.AngleDeg += b.SpinDegPerSec * dt;
                if (b.Pos.Y > height + 80.0) _bounced.RemoveAt(i);
            }

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].Elapsed += dt;
                if (_popups[i].Elapsed > 1.35) _popups.RemoveAt(i);
            }

            if (_fadeRequested)
            {
                if (_fadeDelayRemaining > 0.0)
                {
                    _fadeDelayRemaining = Math.Max(0.0, _fadeDelayRemaining - dt);
                }
                else
                {
                    _fadeElapsed += dt;
                    if (_fadeElapsed >= 0.85)
                    {
                        _isActive = false;
                    }
                }
            }

            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            double fadeAlpha = (_fadeRequested && _fadeDelayRemaining <= 0.0)
                ? Math.Max(0.0, 1.0 - (_fadeElapsed / 0.85))
                : 1.0;

            dc.PushOpacity(fadeAlpha);

            // 1. Dartboard with bouncy drop-in scale
            double enterScale = 0.25 + 0.75 * OverlayDrawUtil.SmoothStep(_boardEnter);
            dc.PushTransform(new ScaleTransform(enterScale, enterScale, _boardCenter.X, _boardCenter.Y));
            DrawDartboard(dc, _boardCenter, _boardRadius);
            dc.Pop();

            // 2. Stuck darts (and tiny spiderweb glass cracks for wild stray shots!)
            for (int i = 0; i < _stuck.Count; i++)
            {
                StuckDart s = _stuck[i];
                if (s.OnGlass)
                {
                    DrawGlassCrackStar(dc, s.Tip, s.CrackAngles, s.CrackLengths);
                }

                double wobble = s.WobbleTimer > 0.0
                    ? Math.Sin(s.WobbleTimer * Math.PI * 6.5) * 14.0 * s.WobbleTimer
                    : 0.0;
                DrawDart(dc, s.Tip, s.AngleRad * 180.0 / Math.PI + wobble, s.FlightColor, stuckInSurface: true);
            }

            // 3. Flying darts with motion streaks
            for (int i = 0; i < _flying.Count; i++)
            {
                FlyingDart d = _flying[i];
                double ang = Math.Atan2(d.Current.Y - d.Prev.Y, d.Current.X - d.Prev.X) * 180.0 / Math.PI;
                dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromArgb(105, 255, 255, 255), 3.0), d.Prev, d.Current);
                DrawDart(dc, d.Current, ang, d.FlightColor, stuckInSurface: false);
            }

            // 4. Bounced-out tumbling darts
            for (int i = 0; i < _bounced.Count; i++)
            {
                BouncedDart b = _bounced[i];
                DrawDart(dc, b.Pos, b.AngleDeg, b.FlightColor, stuckInSurface: false);
            }

            // 5. Floating arcade score popups
            Typeface tf = new Typeface(new FontFamily("Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            for (int i = 0; i < _popups.Count; i++)
            {
                ScorePopup p = _popups[i];
                double t = p.Elapsed / 1.35;
                double op = Math.Max(0.0, 1.0 - t * t);
                Point loc = new Point(p.Pos.X, p.Pos.Y - 18.0 - t * 44.0);
                FormattedText shadow = new FormattedText(p.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 16.0, OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(op * 210), 14, 16, 22)), 1.0);
                FormattedText fg = new FormattedText(p.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 16.0, OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(op * 255), p.Color.R, p.Color.G, p.Color.B)), 1.0);
                dc.DrawText(shadow, new Point(loc.X - fg.Width * 0.5 + 1.5, loc.Y + 1.5));
                dc.DrawText(fg, new Point(loc.X - fg.Width * 0.5, loc.Y));
            }

            dc.Pop();
        }

        private void DrawDartboard(DrawingContext dc, Point c, double r)
        {
            // Cast drop shadow behind board
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(95, 10, 12, 18)), null, new Point(c.X + 7.0, c.Y + 9.0), r * 1.03, r * 1.03);

            // Outer number ring
            Color ringCol = _boardTheme == 2 ? Color.FromRgb(168, 118, 66) : (_boardTheme == 1 ? Color.FromRgb(26, 22, 54) : Color.FromRgb(22, 24, 30));
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(ringCol), OverlayDrawUtil.CreatePen(Color.FromRgb(220, 226, 238), 2.2), c, r, r);

            double playR = r * 0.80;
            Color segA = _boardTheme == 1 ? Color.FromRgb(32, 34, 68) : (_boardTheme == 2 ? Color.FromRgb(228, 188, 126) : Color.FromRgb(26, 28, 32));
            Color segB = _boardTheme == 1 ? Color.FromRgb(236, 244, 255) : (_boardTheme == 2 ? Color.FromRgb(246, 226, 184) : Color.FromRgb(244, 232, 198));
            Color accentA = _boardTheme == 1 ? Color.FromRgb(255, 48, 152) : Color.FromRgb(216, 36, 42);
            Color accentB = _boardTheme == 1 ? Color.FromRgb(36, 228, 212) : Color.FromRgb(32, 148, 62);

            Brush bSegA = OverlayDrawUtil.CreateBrush(segA);
            Brush bSegB = OverlayDrawUtil.CreateBrush(segB);
            Brush bAccA = OverlayDrawUtil.CreateBrush(accentA);
            Brush bAccB = OverlayDrawUtil.CreateBrush(accentB);
            Pen wirePen = OverlayDrawUtil.CreatePen(Color.FromArgb(200, 198, 206, 216), 1.1);

            const int wedges = 20;
            double step = (Math.PI * 2.0) / wedges;
            for (int i = 0; i < wedges; i++)
            {
                double a0 = i * step - Math.PI * 0.5 - step * 0.5;
                double a1 = a0 + step;
                bool even = (i % 2) == 0;

                // Main wedge
                DrawWedge(dc, c, 0.0, playR, a0, a1, even ? bSegA : bSegB, wirePen);
                // Double outer ring
                DrawWedge(dc, c, playR * 0.90, playR, a0, a1, even ? bAccA : bAccB, wirePen);
                // Triple inner ring
                DrawWedge(dc, c, playR * 0.54, playR * 0.64, a0, a1, even ? bAccA : bAccB, wirePen);
            }

            // Outer bull + inner crimson bullseye
            dc.DrawEllipse(bAccB, wirePen, c, playR * 0.16, playR * 0.16);
            dc.DrawEllipse(bAccA, wirePen, c, playR * 0.075, playR * 0.075);

            // Classic clockwise dartboard numbers around outer ring
            int[] nums = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };
            Typeface tf = new Typeface(new FontFamily("Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            Brush numBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(240, 244, 250));
            for (int i = 0; i < 20; i++)
            {
                double ang = i * step - Math.PI * 0.5;
                Point np = new Point(c.X + Math.Cos(ang) * (r * 0.90), c.Y + Math.Sin(ang) * (r * 0.90));
                FormattedText ft = new FormattedText(nums[i].ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 10.5, numBrush, 1.0);
                dc.DrawText(ft, new Point(np.X - ft.Width * 0.5, np.Y - ft.Height * 0.5));
            }
        }

        private static void DrawWedge(DrawingContext dc, Point c, double rInner, double rOuter, double a0, double a1, Brush fill, Pen pen)
        {
            Point pOut0 = new Point(c.X + Math.Cos(a0) * rOuter, c.Y + Math.Sin(a0) * rOuter);
            Point pOut1 = new Point(c.X + Math.Cos(a1) * rOuter, c.Y + Math.Sin(a1) * rOuter);

            StreamGeometry geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                if (rInner <= 0.01)
                {
                    ctx.BeginFigure(c, true, true);
                    ctx.LineTo(pOut0, true, false);
                    ctx.ArcTo(pOut1, new Size(rOuter, rOuter), 0.0, false, SweepDirection.Clockwise, true, false);
                }
                else
                {
                    Point pIn0 = new Point(c.X + Math.Cos(a0) * rInner, c.Y + Math.Sin(a0) * rInner);
                    Point pIn1 = new Point(c.X + Math.Cos(a1) * rInner, c.Y + Math.Sin(a1) * rInner);
                    ctx.BeginFigure(pIn0, true, true);
                    ctx.LineTo(pOut0, true, false);
                    ctx.ArcTo(pOut1, new Size(rOuter, rOuter), 0.0, false, SweepDirection.Clockwise, true, false);
                    ctx.LineTo(pIn1, true, false);
                    ctx.ArcTo(pIn0, new Size(rInner, rInner), 0.0, false, SweepDirection.Counterclockwise, true, false);
                }
            }
            geo.Freeze();
            dc.DrawGeometry(fill, pen, geo);
        }

        private static void DrawGlassCrackStar(DrawingContext dc, Point center, double[] angles, double[] lengths)
        {
            Pen darkCrack = OverlayDrawUtil.CreatePen(Color.FromArgb(190, 26, 32, 42), 1.7);
            Pen lightCrack = OverlayDrawUtil.CreatePen(Color.FromArgb(220, 236, 246, 255), 1.0);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(145, 226, 240, 255)), darkCrack, center, 4.5, 4.5);

            for (int i = 0; i < angles.Length; i++)
            {
                double a = angles[i];
                double len = lengths[i];
                Point mid = new Point(center.X + Math.Cos(a + 0.09) * (len * 0.55), center.Y + Math.Sin(a + 0.09) * (len * 0.55));
                Point end = new Point(center.X + Math.Cos(a) * len, center.Y + Math.Sin(a) * len);
                dc.DrawLine(darkCrack, center, mid);
                dc.DrawLine(darkCrack, mid, end);
                dc.DrawLine(lightCrack, center, mid);
                dc.DrawLine(lightCrack, mid, end);
            }
        }

        internal static void DrawDart(DrawingContext dc, Point tip, double angleDeg, Color flightColor, bool stuckInSurface)
        {
            dc.PushTransform(new RotateTransform(angleDeg, tip.X, tip.Y));
            Pen outline = OverlayDrawUtil.CreatePen(Color.FromRgb(24, 26, 34), 1.2);

            // Steel needle tip (slightly embedded if stuck)
            double needleLen = stuckInSurface ? 6.0 : 12.0;
            dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromRgb(218, 224, 234), 2.2), tip, new Point(tip.X - needleLen, tip.Y));

            // Knurled brass/chrome barrel
            dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(226, 186, 62)), outline, new Rect(tip.X - needleLen - 16.0, tip.Y - 3.2, 16.0, 6.4), 2.5, 2.5);
            // Narrow black shaft
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(42, 46, 56)), null, new Rect(tip.X - needleLen - 28.0, tip.Y - 1.5, 12.5, 3.0));

            // Colorful feathered tail flights
            double fx = tip.X - needleLen - 26.0;
            StreamGeometry flights = new StreamGeometry();
            using (StreamGeometryContext ctx = flights.Open())
            {
                ctx.BeginFigure(new Point(fx, tip.Y - 1.2), true, true);
                ctx.LineTo(new Point(fx - 13.0, tip.Y - 9.5), true, false);
                ctx.LineTo(new Point(fx - 18.0, tip.Y - 6.5), true, false);
                ctx.LineTo(new Point(fx - 15.0, tip.Y), true, false);
                ctx.LineTo(new Point(fx - 18.0, tip.Y + 6.5), true, false);
                ctx.LineTo(new Point(fx - 13.0, tip.Y + 9.5), true, false);
                ctx.LineTo(new Point(fx, tip.Y + 1.2), true, false);
            }
            flights.Freeze();
            dc.DrawGeometry(OverlayDrawUtil.CreateBrush(flightColor), outline, flights);

            // Crisp stripe accent on flight
            dc.DrawLine(OverlayDrawUtil.CreatePen(Colors.White, 1.4), new Point(fx - 4.0, tip.Y), new Point(fx - 15.0, tip.Y));
            dc.Pop();
        }

        public void Clear() => _isActive = false;
    }

    /// <summary>
    /// Clippy puts a dartboard on the screen and hurls a randomized volley of darts at it —
    /// hitting a mix of scores, wild glass-cracking stray throws, and occasional bullseyes!
    /// </summary>
    internal sealed class DartThrowAnnoyance : IAnnoyanceModule
    {
        private static readonly Color[] FlightColors =
        {
            Color.FromRgb(234, 46, 58),
            Color.FromRgb(42, 146, 246),
            Color.FromRgb(44, 196, 102),
            Color.FromRgb(252, 202, 36),
            Color.FromRgb(226, 62, 224)
        };

        private DartThrowOverlayEffect? _effect;
        private int _dartsRemaining;
        private int _boardHits;
        private int _glassHits;
        private bool _scoredBullseye;
        private double _throwCooldown;
        private double _windup;
        private double _aimAngleDeg;
        private Color _heldFlightColor = FlightColors[0];

        public string Id => "DartThrow";
        public string MenuTitle => "Dartboard & Wild Darts";
        public string ToggleTitle => "Dartboard & Wild Darts";
        public AnnoyanceCategory Category => AnnoyanceCategory.ScreenGlass;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank) return false;

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            Point clippyCenter = ctx.Overlay.Canvas.PointFromScreen(ctx.Clippy.PointToScreen(new Point(85.0, 85.0)));

            _effect = new DartThrowOverlayEffect(hitBoard =>
            {
                if (hitBoard) ctx.Sounds.PlayDartThunk();
                else ctx.Sounds.PlayGlassCrack();
            });
            _effect.Begin(w, h, clippyCenter, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _dartsRemaining = ctx.Rng.Next(6, 10);
            _boardHits = 0;
            _glassHits = 0;
            _scoredBullseye = false;
            _throwCooldown = 0.72;
            _windup = 0.0;
            _heldFlightColor = FlightColors[ctx.Rng.Next(FlightColors.Length)];

            ctx.Clippy.SetTapPose(1.04, 0.90, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawHeldDart;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }

            Point handScreenPx = ctx.Clippy.PointToScreen(new Point(134.0, 96.0));
            Point handOverlayPt = ctx.Overlay.Canvas.PointFromScreen(handScreenPx);
            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            _aimAngleDeg = Math.Atan2(_effect.BoardCenter.Y - handOverlayPt.Y, _effect.BoardCenter.X - handOverlayPt.X) * 180.0 / Math.PI;

            if (_dartsRemaining > 0)
            {
                _throwCooldown -= dt;
                // Dramatic arm wind-up right before each dart leaves!
                _windup = _throwCooldown < 0.28 ? Math.Max(0.0, 1.0 - (_throwCooldown / 0.28)) : 0.0;

                if (_throwCooldown <= 0.0)
                {
                    _dartsRemaining--;
                    _throwCooldown = 0.52 + ctx.Rng.NextDouble() * 0.28;
                    _windup = 0.0;

                    double roll = ctx.Rng.NextDouble();
                    Point targetPt;
                    bool hitsBoard;
                    bool bounces = false;
                    string label = string.Empty;

                    if (_dartsRemaining == 0 && !_scoredBullseye && ctx.Rng.NextDouble() < 0.42)
                    {
                        // Heroic final bullseye!
                        targetPt = new Point(
                            _effect.BoardCenter.X + (ctx.Rng.NextDouble() - 0.5) * 10.0,
                            _effect.BoardCenter.Y + (ctx.Rng.NextDouble() - 0.5) * 10.0);
                        hitsBoard = true;
                        _scoredBullseye = true;
                        _boardHits++;
                        label = "BULLSEYE!";
                    }
                    else if (roll < 0.30)
                    {
                        // Wild stray dart misses the board and sticks straight into the monitor glass!
                        double strayAng = ctx.Rng.NextDouble() * Math.PI * 2.0;
                        double strayDist = _effect.BoardRadius + 48.0 + ctx.Rng.NextDouble() * 165.0;
                        targetPt = new Point(
                            Math.Max(55.0, Math.Min(w - 55.0, _effect.BoardCenter.X + Math.Cos(strayAng) * strayDist)),
                            Math.Max(55.0, Math.Min(h - 55.0, _effect.BoardCenter.Y + Math.Sin(strayAng) * strayDist)));
                        hitsBoard = false;
                        _glassHits++;
                    }
                    else
                    {
                        // Hits the dartboard (with small chance of comedic wire bounce-out!)
                        double ang = ctx.Rng.NextDouble() * Math.PI * 2.0;
                        double rad = Math.Sqrt(ctx.Rng.NextDouble()) * (_effect.BoardRadius * 0.78);
                        targetPt = new Point(_effect.BoardCenter.X + Math.Cos(ang) * rad, _effect.BoardCenter.Y + Math.Sin(ang) * rad);
                        hitsBoard = true;
                        bounces = ctx.Rng.NextDouble() < 0.14;
                        if (!bounces)
                        {
                            _boardHits++;
                            if (rad < _effect.BoardRadius * 0.10) { _scoredBullseye = true; label = "BULLSEYE!"; }
                            else if (rad > _effect.BoardRadius * 0.68) label = "DOUBLE " + ctx.Rng.Next(12, 21) + "!";
                            else if (rad > _effect.BoardRadius * 0.42 && rad < _effect.BoardRadius * 0.54) label = "TRIPLE " + ctx.Rng.Next(15, 21) + "!";
                            else label = "+" + ctx.Rng.Next(5, 21);
                        }
                    }

                    Color flightCol = _heldFlightColor;
                    _heldFlightColor = FlightColors[ctx.Rng.Next(FlightColors.Length)];

                    double shotRad = Math.Atan2(targetPt.Y - handOverlayPt.Y, targetPt.X - handOverlayPt.X);
                    ctx.Clippy.ApplyDragImpulse(new Vector(Math.Cos(shotRad) * 14.0, Math.Sin(shotRad) * 9.0));
                    ctx.Sounds.PlayDartThrow();
                    _effect.LaunchDart(handOverlayPt, targetPt, flightCol, hitsBoard, bounces, label);
                    ctx.Overlay.Canvas.InvalidateVisual();
                }

                return true;
            }

            if (!_effect.IsFlying)
            {
                _effect.BeginFadeOut(delaySeconds: 3.4);
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = _glassHits > 0 ? ClippyExpression.Surprised : ClippyExpression.EagerHelpful;

                string quip = _scoredBullseye && _glassHits > 0
                    ? $"BULLSEYE!! 🎯 (Please ignore the {_glassHits} stray dart{(_glassHits == 1 ? "" : "s")} stuck in your monitor glass... 😅)"
                    : _scoredBullseye
                        ? "ONE HUNDRED AND EIGHTY!! 🎯🏆 I'm basically a pub darts legend now! 😎"
                        : _glassHits >= 2
                            ? $"Okay, {_boardHits} on the board and {_glassHits} directly into your screen... 😳 Don't worry, the glass cracks are purely decorative! 😂"
                            : "Not bad for a paperclip with zero depth perception! 🎯 Good thing those darts are strictly virtual! 😄";

                ctx.ShowFollowUpQuip(quip, "Put the darts away!");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("DartThrow");
            _effect = null;
        }

        private void DrawHeldDart(DrawingContext dc, Point handPt)
        {
            if (_dartsRemaining <= 0) return;
            double pullBack = _windup * 16.0;
            double rad = _aimAngleDeg * Math.PI / 180.0;
            Point dartTip = new Point(
                handPt.X + Math.Cos(rad) * (18.0 - pullBack),
                handPt.Y + Math.Sin(rad) * (18.0 - pullBack));
            DartThrowOverlayEffect.DrawDart(dc, dartTip, _aimAngleDeg, _heldFlightColor, stuckInSurface: false);
        }
    }
}
