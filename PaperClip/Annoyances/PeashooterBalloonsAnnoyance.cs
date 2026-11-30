using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// Full-screen overlay of colorful glossy balloons drifting up the monitor while Clippy
    /// snipes them out of the sky with flying green peas!
    /// </summary>
    internal sealed class PeashooterBalloonsOverlayEffect : IOverlayEffect
    {
        public sealed class FloatingBalloon
        {
            public int Id;
            public double X, Y, Rx, Ry, RiseSpeed, SwayPhase, SwayAmp, SwayFreq;
            public Color Color;
            public bool IsGoldenStar;
            public bool HasSmiley;
            public bool Popped;
            public double WobbleTime;
        }

        private sealed class FlyingPea
        {
            public Point Pos, Prev;
            public Vector Vel;
            public int TargetBalloonId;
            public double Life;
        }

        private sealed class PopBurst
        {
            public Point Origin;
            public Color Color;
            public double Elapsed;
            public bool IsGolden;
            public List<(Point Pos, Vector Vel, double Rot, double Spin, double Size, Color Col)> Shards = new List<(Point, Vector, double, double, double, Color)>(16);
            public double StringX, StringY, StringFallVel, StringPhase;
        }

        private static readonly Color[] BalloonColors =
        {
            Color.FromRgb(242, 54, 72),   // Party Red
            Color.FromRgb(42, 166, 248),  // Sky Blue
            Color.FromRgb(252, 206, 36),  // Sunny Yellow
            Color.FromRgb(64, 212, 114),  // Lime Green
            Color.FromRgb(186, 86, 248),  // Party Purple
            Color.FromRgb(255, 112, 184), // Hot Pink
            Color.FromRgb(255, 146, 46)   // Tangerine
        };

        private readonly List<FloatingBalloon> _balloons = new List<FloatingBalloon>(18);
        private readonly List<FlyingPea> _peas = new List<FlyingPea>(12);
        private readonly List<PopBurst> _bursts = new List<PopBurst>(16);
        private readonly Random _rng = new Random();
        private readonly Action _onBalloonPop;

        private int _nextId = 1;
        private int _totalToSpawn;
        private int _spawnedCount;
        private double _spawnCooldown;
        private double _elapsed;
        private bool _isActive;

        public PeashooterBalloonsOverlayEffect(Action onBalloonPop)
        {
            _onBalloonPop = onBalloonPop;
        }

        public string EffectId => "PeashooterBalloons";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 88;

        public int PoppedCount { get; private set; }
        public int TotalBalloons => _totalToSpawn;
        public bool HasRemainingBalloons => _spawnedCount < _totalToSpawn || _balloons.Count > 0;
        public bool HasActiveVisuals => _balloons.Count > 0 || _peas.Count > 0 || _bursts.Count > 0;

        public void Begin(double width, double height, Random rng)
        {
            _balloons.Clear();
            _peas.Clear();
            _bursts.Clear();
            _nextId = 1;
            _totalToSpawn = rng.Next(10, 15);
            _spawnedCount = 0;
            PoppedCount = 0;
            _spawnCooldown = 0.05;
            _elapsed = 0.0;
            _isActive = true;

            // Spawn an initial cluster of 3 balloons right away so the sky fills immediately!
            for (int i = 0; i < 3; i++)
            {
                SpawnBalloon(width, height, rng, initialYOffset: i * 48.0);
            }
        }

        private void SpawnBalloon(double width, double height, Random rng, double initialYOffset = 0.0)
        {
            if (_spawnedCount >= _totalToSpawn) return;
            _spawnedCount++;

            bool golden = _spawnedCount == _totalToSpawn - 1 && rng.NextDouble() < 0.65;
            double rx = 24.0 + rng.NextDouble() * 11.0;
            _balloons.Add(new FloatingBalloon
            {
                Id = _nextId++,
                X = 95.0 + rng.NextDouble() * Math.Max(220.0, width - 250.0),
                Y = height + 42.0 + initialYOffset,
                Rx = rx,
                Ry = rx * (1.16 + rng.NextDouble() * 0.12),
                RiseSpeed = 105.0 + rng.NextDouble() * 75.0,
                SwayPhase = rng.NextDouble() * Math.PI * 2.0,
                SwayAmp = 24.0 + rng.NextDouble() * 32.0,
                SwayFreq = 1.6 + rng.NextDouble() * 1.3,
                Color = golden ? Color.FromRgb(255, 214, 42) : BalloonColors[rng.Next(BalloonColors.Length)],
                IsGoldenStar = golden,
                HasSmiley = !golden && rng.NextDouble() < 0.28,
                Popped = false,
                WobbleTime = 0.0
            });
        }

        public FloatingBalloon? PickBestTarget(double width, double height)
        {
            FloatingBalloon? best = null;
            double bestScore = double.MaxValue;
            for (int i = 0; i < _balloons.Count; i++)
            {
                FloatingBalloon b = _balloons[i];
                if (b.Popped) continue;
                if (b.Y > height - 35.0 || b.Y < 45.0) continue;

                // Prioritize balloons closer to escaping off the top!
                double score = b.Y;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = b;
                }
            }
            return best;
        }

        public Point PredictTargetPoint(FloatingBalloon target, Point muzzlePt)
        {
            double dist = (new Point(target.X, target.Y) - muzzlePt).Length;
            double leadTime = Math.Min(0.42, dist / 1550.0);
            double predX = target.X + Math.Cos(_elapsed * target.SwayFreq + target.SwayPhase) * target.SwayAmp * target.SwayFreq * leadTime * 0.4;
            double predY = target.Y - target.RiseSpeed * leadTime;
            return new Point(predX, predY);
        }

        public void FirePea(Point muzzlePt, Point aimPt, int targetBalloonId, bool deliberateMiss)
        {
            Vector dir = aimPt - muzzlePt;
            if (dir.LengthSquared < 1.0) dir = new Vector(-1.0, -0.5);
            dir.Normalize();

            if (deliberateMiss)
            {
                // Slight comical aim whiff so Clippy has to double-tap!
                double errRad = (_rng.Next(2) == 0 ? 1.0 : -1.0) * (0.095 + _rng.NextDouble() * 0.05);
                double cos = Math.Cos(errRad);
                double sin = Math.Sin(errRad);
                dir = new Vector(dir.X * cos - dir.Y * sin, dir.X * sin + dir.Y * cos);
            }

            const double speed = 1550.0;
            _peas.Add(new FlyingPea
            {
                Pos = muzzlePt,
                Prev = muzzlePt,
                Vel = dir * speed,
                TargetBalloonId = targetBalloonId,
                Life = 0.0
            });
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            // Stagger spawning of new balloons from bottom of monitor
            if (_spawnedCount < _totalToSpawn)
            {
                _spawnCooldown -= dt;
                if (_spawnCooldown <= 0.0)
                {
                    SpawnBalloon(width, height, _rng);
                    _spawnCooldown = 0.36 + _rng.NextDouble() * 0.36;
                }
            }

            // Drift balloons upward with natural sinusoidal float
            for (int i = _balloons.Count - 1; i >= 0; i--)
            {
                FloatingBalloon b = _balloons[i];
                b.Y -= b.RiseSpeed * dt;
                b.X += Math.Cos(_elapsed * b.SwayFreq + b.SwayPhase) * b.SwayAmp * dt;
                if (b.WobbleTime > 0.0) b.WobbleTime = Math.Max(0.0, b.WobbleTime - dt * 3.0);

                if (b.Y < -b.Ry - 95.0)
                {
                    _balloons.RemoveAt(i);
                }
            }

            // Advance flying green peas & test collision against all floating balloons!
            for (int i = _peas.Count - 1; i >= 0; i--)
            {
                FlyingPea pea = _peas[i];
                pea.Prev = pea.Pos;
                pea.Life += dt;
                pea.Vel = new Vector(pea.Vel.X, pea.Vel.Y + 260.0 * dt); // gentle gravity arc
                pea.Pos = new Point(pea.Pos.X + pea.Vel.X * dt, pea.Pos.Y + pea.Vel.Y * dt);

                bool hit = false;
                for (int bIdx = _balloons.Count - 1; bIdx >= 0; bIdx--)
                {
                    FloatingBalloon b = _balloons[bIdx];
                    double dx = (pea.Pos.X - b.X) / (b.Rx + 7.5);
                    double dy = (pea.Pos.Y - b.Y) / (b.Ry + 7.5);
                    if (dx * dx + dy * dy <= 1.0)
                    {
                        PopBalloon(b);
                        _balloons.RemoveAt(bIdx);
                        hit = true;
                        break;
                    }
                }

                if (hit || pea.Life > 2.2 || pea.Pos.X < -60 || pea.Pos.X > width + 60 || pea.Pos.Y < -60 || pea.Pos.Y > height + 60)
                {
                    _peas.RemoveAt(i);
                }
            }

            // Animate pop confetti bursts & fluttering severed balloon ribbons
            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                PopBurst burst = _bursts[i];
                burst.Elapsed += dt;
                burst.StringY += burst.StringFallVel * dt;
                burst.StringX += Math.Sin(burst.Elapsed * 5.2 + burst.StringPhase) * 28.0 * dt;

                for (int s = 0; s < burst.Shards.Count; s++)
                {
                    var sh = burst.Shards[s];
                    Vector nv = new Vector(sh.Vel.X * (1.0 - dt * 1.4), sh.Vel.Y + 620.0 * dt);
                    Point np = new Point(sh.Pos.X + nv.X * dt, sh.Pos.Y + nv.Y * dt);
                    burst.Shards[s] = (np, nv, sh.Rot + sh.Spin * dt, sh.Spin, sh.Size, sh.Col);
                }

                if (burst.Elapsed > 1.35) _bursts.RemoveAt(i);
            }

            if (!HasRemainingBalloons && !HasActiveVisuals)
            {
                _isActive = false;
            }

            return true;
        }

        private void PopBalloon(FloatingBalloon b)
        {
            b.Popped = true;
            PoppedCount++;
            _onBalloonPop();

            PopBurst burst = new PopBurst
            {
                Origin = new Point(b.X, b.Y),
                Color = b.Color,
                Elapsed = 0.0,
                IsGolden = b.IsGoldenStar,
                StringX = b.X,
                StringY = b.Y + b.Ry,
                StringFallVel = 68.0 + _rng.NextDouble() * 28.0,
                StringPhase = _rng.NextDouble() * Math.PI * 2.0
            };

            int shardCount = b.IsGoldenStar ? 22 : 14;
            for (int s = 0; s < shardCount; s++)
            {
                double ang = (Math.PI * 2.0 * s / shardCount) + (_rng.NextDouble() - 0.5) * 0.35;
                double spd = 140.0 + _rng.NextDouble() * 240.0;
                Color col = (s % 3 == 0) ? Colors.White : (b.IsGoldenStar ? Color.FromRgb(255, 224, 62) : b.Color);
                burst.Shards.Add((
                    new Point(b.X, b.Y),
                    new Vector(Math.Cos(ang) * spd, Math.Sin(ang) * spd - 65.0),
                    _rng.NextDouble() * 360.0,
                    (_rng.Next(2) == 0 ? 1.0 : -1.0) * (240.0 + _rng.NextDouble() * 360.0),
                    4.5 + _rng.NextDouble() * 5.0,
                    col));
            }

            _bursts.Add(burst);
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            // 1. Floating glossy party balloons
            for (int i = 0; i < _balloons.Count; i++)
            {
                DrawBalloon(dc, _balloons[i]);
            }

            // 2. Pop bursts, shredded latex shards & falling severed ribbons
            Typeface tf = new Typeface(new FontFamily("Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            for (int i = 0; i < _bursts.Count; i++)
            {
                PopBurst burst = _bursts[i];
                double p = burst.Elapsed;

                // Crisp expanding starburst pop ring during first 0.28s
                if (p < 0.28)
                {
                    double rp = p / 0.28;
                    double rad = 16.0 + rp * 44.0;
                    Pen ringPen = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)((1.0 - rp) * 235), burst.Color.R, burst.Color.G, burst.Color.B), 3.0 * (1.0 - rp) + 1.0);
                    for (int k = 0; k < 8; k++)
                    {
                        double ang = k * Math.PI * 0.25 + 0.2;
                        dc.DrawLine(ringPen,
                            new Point(burst.Origin.X + Math.Cos(ang) * (rad * 0.55), burst.Origin.Y + Math.Sin(ang) * (rad * 0.55)),
                            new Point(burst.Origin.X + Math.Cos(ang) * rad, burst.Origin.Y + Math.Sin(ang) * rad));
                    }

                    string popText = burst.IsGolden ? "BONUS POP!" : "POP!";
                    FormattedText ft = new FormattedText(popText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 14.0, OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)((1.0 - rp) * 255), 255, 255, 255)), 1.0);
                    FormattedText sh = new FormattedText(popText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 14.0, OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)((1.0 - rp) * 210), 20, 22, 30)), 1.0);
                    dc.DrawText(sh, new Point(burst.Origin.X - ft.Width * 0.5 + 1.2, burst.Origin.Y - ft.Height * 0.5 + 1.2));
                    dc.DrawText(ft, new Point(burst.Origin.X - ft.Width * 0.5, burst.Origin.Y - ft.Height * 0.5));
                }

                // Shredded confetti shards
                double shardAlpha = Math.Max(0.0, 1.0 - (p / 1.35));
                for (int s = 0; s < burst.Shards.Count; s++)
                {
                    var sh = burst.Shards[s];
                    dc.PushTransform(new RotateTransform(sh.Rot, sh.Pos.X, sh.Pos.Y));
                    Brush sb = OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(shardAlpha * 235), sh.Col.R, sh.Col.G, sh.Col.B));
                    dc.DrawRoundedRectangle(sb, null, new Rect(sh.Pos.X - sh.Size * 0.5, sh.Pos.Y - sh.Size * 0.28, sh.Size, sh.Size * 0.56), 1.2, 1.2);
                    dc.Pop();
                }

                // Severed curly ribbon fluttering gently downward
                Pen ribbonPen = OverlayDrawUtil.CreatePen(Color.FromArgb((byte)(shardAlpha * 180), 236, 240, 248), 1.4);
                DrawCurlyRibbon(dc, new Point(burst.StringX, burst.StringY), 46.0, burst.Elapsed * 4.5 + burst.StringPhase, ribbonPen);
            }

            // 3. Flying glossy green peas!
            Brush peaBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(118, 224, 62));
            Pen peaOutline = OverlayDrawUtil.CreatePen(Color.FromRgb(32, 92, 22), 1.3);
            Pen peaTrail = OverlayDrawUtil.CreatePen(Color.FromArgb(120, 168, 248, 124), 4.5);
            for (int i = 0; i < _peas.Count; i++)
            {
                FlyingPea pea = _peas[i];
                dc.DrawLine(peaTrail, pea.Prev, pea.Pos);
                dc.DrawEllipse(peaBrush, peaOutline, pea.Pos, 5.2, 5.2);
                dc.DrawEllipse(Brushes.White, null, new Point(pea.Pos.X - 1.6, pea.Pos.Y - 1.6), 1.6, 1.6);
            }
        }

        private void DrawBalloon(DrawingContext dc, FloatingBalloon b)
        {
            Point c = new Point(b.X, b.Y);
            double knotY = c.Y + b.Ry + 1.5;

            // Swaying curly ribbon string underneath
            Pen stringPen = OverlayDrawUtil.CreatePen(Color.FromArgb(190, 234, 238, 246), 1.5);
            DrawCurlyRibbon(dc, new Point(c.X, knotY + 3.0), 58.0, _elapsed * 3.2 + b.SwayPhase, stringPen);

            // Balloon tie knot triangle
            StreamGeometry knot = new StreamGeometry();
            using (StreamGeometryContext ctx = knot.Open())
            {
                ctx.BeginFigure(new Point(c.X, knotY - 2.0), true, true);
                ctx.LineTo(new Point(c.X - 4.5, knotY + 5.0), true, false);
                ctx.LineTo(new Point(c.X + 4.5, knotY + 5.0), true, false);
            }
            knot.Freeze();
            Brush solidCol = OverlayDrawUtil.CreateBrush(b.Color);
            Pen rimPen = OverlayDrawUtil.CreatePen(Color.FromArgb(200, (byte)(b.Color.R * 0.55), (byte)(b.Color.G * 0.55), (byte)(b.Color.B * 0.55)), 1.5);
            dc.DrawGeometry(solidCol, rimPen, knot);

            // Glossy shaded balloon body
            RadialGradientBrush bodyBrush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.48),
                GradientOrigin = new Point(0.32, 0.28),
                RadiusX = 0.60,
                RadiusY = 0.60,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(242, (byte)Math.Min(255, b.Color.R + 95), (byte)Math.Min(255, b.Color.G + 95), (byte)Math.Min(255, b.Color.B + 95)), 0.0),
                    new GradientStop(Color.FromArgb(236, b.Color.R, b.Color.G, b.Color.B), 0.55),
                    new GradientStop(Color.FromArgb(240, (byte)(b.Color.R * 0.65), (byte)(b.Color.G * 0.65), (byte)(b.Color.B * 0.65)), 1.0)
                }
            };
            bodyBrush.Freeze();
            dc.DrawEllipse(bodyBrush, rimPen, c, b.Rx, b.Ry);

            // Crisp glossy white highlight oval
            dc.PushTransform(new RotateTransform(-24.0, c.X - b.Rx * 0.36, c.Y - b.Ry * 0.34));
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(175, 255, 255, 255)), null, new Point(c.X - b.Rx * 0.36, c.Y - b.Ry * 0.34), b.Rx * 0.18, b.Ry * 0.28);
            dc.Pop();

            // Occasional cheeky smiley face or golden star decal!
            if (b.HasSmiley)
            {
                Pen facePen = OverlayDrawUtil.CreatePen(Color.FromArgb(175, 24, 26, 34), 1.6);
                Brush eyeB = OverlayDrawUtil.CreateBrush(Color.FromArgb(185, 24, 26, 34));
                dc.DrawEllipse(eyeB, null, new Point(c.X - 6.5, c.Y - 4.0), 2.2, 2.8);
                dc.DrawEllipse(eyeB, null, new Point(c.X + 6.5, c.Y - 4.0), 2.2, 2.8);
                StreamGeometry smile = new StreamGeometry();
                using (StreamGeometryContext ctx = smile.Open())
                {
                    ctx.BeginFigure(new Point(c.X - 8.5, c.Y + 4.5), false, false);
                    ctx.QuadraticBezierTo(new Point(c.X, c.Y + 12.5), new Point(c.X + 8.5, c.Y + 4.5), true, false);
                }
                smile.Freeze();
                dc.DrawGeometry(null, facePen, smile);
            }
            else if (b.IsGoldenStar)
            {
                Typeface tf = new Typeface(new FontFamily("Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
                FormattedText ft = new FormattedText("97", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 15.0, OverlayDrawUtil.CreateBrush(Color.FromRgb(142, 76, 8)), 1.0);
                dc.DrawText(ft, new Point(c.X - ft.Width * 0.5, c.Y - ft.Height * 0.5));
            }
        }

        private static void DrawCurlyRibbon(DrawingContext dc, Point top, double length, double phase, Pen pen)
        {
            StreamGeometry geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(top, false, false);
                const int segs = 6;
                for (int s = 1; s <= segs; s++)
                {
                    double frac = (double)s / segs;
                    double sx = top.X + Math.Sin(phase + frac * 5.2) * (5.5 * frac + 2.0);
                    double sy = top.Y + length * frac;
                    ctx.LineTo(new Point(sx, sy), true, true);
                }
            }
            geo.Freeze();
            dc.DrawGeometry(null, pen, geo);
        }

        public void Clear() => _isActive = false;
    }

    /// <summary>
    /// Colorful balloons float up the screen while Clippy aims a retro peashooter tube from his corner,
    /// firing green peas to snipe and pop them in mid-air with confetti bursts!
    /// </summary>
    internal sealed class PeashooterBalloonsAnnoyance : IAnnoyanceModule
    {
        private PeashooterBalloonsOverlayEffect? _effect;
        private int _tubeStyle; // 0 = classic bamboo reed, 1 = neon green plastic, 2 = striped carnival tube
        private double _fireCooldown;
        private double _puffRecoil;
        private double _aimAngleDeg = -145.0;
        private double _maxDuration = 12.5;
        private double _elapsed;

        public string Id => "PeashooterBalloons";
        public string MenuTitle => "Peashooter & Floating Balloons";
        public string ToggleTitle => "Peashooter & Floating Balloons";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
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

            _effect = new PeashooterBalloonsOverlayEffect(() => ctx.Sounds.PlayBalloonPop());
            _effect.Begin(w, h, ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _tubeStyle = ctx.Rng.Next(3);
            _fireCooldown = 0.55;
            _puffRecoil = 0.0;
            _elapsed = 0.0;
            _maxDuration = 12.5;

            ctx.Clippy.SetTapPose(1.04, 0.90, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawPeashooterProp;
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

            _elapsed += dt;
            if (_puffRecoil > 0.0) _puffRecoil = Math.Max(0.0, _puffRecoil - dt * 5.2);

            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            Point mouthScreenPx = ctx.Clippy.PointToScreen(new Point(112.0, 102.0));
            Point mouthOverlayPt = ctx.Overlay.Canvas.PointFromScreen(mouthScreenPx);

            PeashooterBalloonsOverlayEffect.FloatingBalloon? target = _effect.PickBestTarget(w, h);
            if (target != null)
            {
                Point predicted = _effect.PredictTargetPoint(target, mouthOverlayPt);
                double targetAngle = Math.Atan2(predicted.Y - mouthOverlayPt.Y, predicted.X - mouthOverlayPt.X) * 180.0 / Math.PI;
                _aimAngleDeg = targetAngle;

                _fireCooldown -= dt;
                if (_fireCooldown <= 0.0)
                {
                    _fireCooldown = 0.34 + ctx.Rng.NextDouble() * 0.24;
                    double rad = targetAngle * Math.PI / 180.0;
                    Point muzzlePt = new Point(mouthOverlayPt.X + Math.Cos(rad) * 52.0, mouthOverlayPt.Y + Math.Sin(rad) * 52.0);
                    bool deliberateMiss = ctx.Rng.NextDouble() < 0.22;

                    _puffRecoil = 1.0;
                    ctx.Clippy.ApplyDragImpulse(new Vector(-Math.Cos(rad) * 9.0, -Math.Sin(rad) * 6.0));
                    ctx.Sounds.PlayPeashooterPuff();
                    _effect.FirePea(muzzlePt, predicted, target.Id, deliberateMiss);
                    ctx.Overlay.Canvas.InvalidateVisual();
                }
            }

            if ((!_effect.HasRemainingBalloons && !_effect.HasActiveVisuals) || _elapsed >= _maxDuration)
            {
                int popped = _effect.PoppedCount;
                int total = _effect.TotalBalloons;
                ctx.Overlay.Canvas.RemoveEffect("PeashooterBalloons");
                _effect = null;
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;

                string quip = popped >= total
                    ? $"PERFECT SCORE — {popped}/{total} balloons popped!! 🎈🏆 My lungs are totally fine! 😅"
                    : popped >= total - 2
                        ? $"Sniped {popped} out of {total} balloons with a peashooter! 🎈🎯 That escape artist clearly had wind assistance! 😤"
                        : $"Popped {popped} out of {total} balloons! 🎈😄 Don't worry, all stray peas are 100% organic! 🌿";

                ctx.ShowFollowUpQuip(quip, "Nice aim, Clippy!");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("PeashooterBalloons");
            _effect = null;
        }

        private void DrawPeashooterProp(DrawingContext dc, Point handPt)
        {
            // Anchor peashooter near Clippy's inner wire "mouth" area (96, 102)
            Point origin = new Point(98.0, 102.0);
            double recoil = _puffRecoil;

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new TranslateTransform(-recoil * 6.5, 0.0));
            tg.Children.Add(new RotateTransform(_aimAngleDeg));
            tg.Children.Add(new TranslateTransform(origin.X, origin.Y));
            dc.PushTransform(tg);

            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(26, 30, 36), 1.5);
            Brush tubeBrush = _tubeStyle == 0
                ? OverlayDrawUtil.CreateBrush(Color.FromRgb(214, 184, 106))  // Classic bamboo reed
                : _tubeStyle == 1
                    ? OverlayDrawUtil.CreateBrush(Color.FromRgb(64, 198, 92)) // Neon green plastic tube
                    : OverlayDrawUtil.CreateBrush(Color.FromRgb(246, 246, 242)); // Striped carnival blowpipe

            // Main blowpipe tube barrel
            dc.DrawRoundedRectangle(tubeBrush, outline, new Rect(-2.0, -4.0, 52.0, 8.0), 3.0, 3.0);

            if (_tubeStyle == 0)
            {
                // Bamboo joint rings
                Pen jointPen = OverlayDrawUtil.CreatePen(Color.FromRgb(138, 104, 42), 1.8);
                dc.DrawLine(jointPen, new Point(14.0, -4.0), new Point(14.0, 4.0));
                dc.DrawLine(jointPen, new Point(32.0, -4.0), new Point(32.0, 4.0));
            }
            else if (_tubeStyle == 2)
            {
                // Red carnival diagonal stripes
                Pen stripePen = OverlayDrawUtil.CreatePen(Color.FromRgb(226, 46, 62), 3.2);
                for (int s = 0; s < 4; s++)
                {
                    double sx = 6.0 + s * 11.0;
                    dc.DrawLine(stripePen, new Point(sx, -3.5), new Point(sx + 4.0, 3.5));
                }
            }

            // Dark hollow muzzle tip opening
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(24, 28, 34)), outline, new Point(49.5, 0.0), 2.5, 4.2);

            // Air-puff burst rings & flying pea exit flash right at muzzle when firing!
            if (recoil > 0.20)
            {
                double p = (recoil - 0.20) / 0.80;
                Brush puff = OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(175 * p), 240, 250, 255));
                dc.DrawEllipse(puff, null, new Point(56.0 + (1.0 - p) * 12.0, 0.0), 6.0 + (1.0 - p) * 6.0, 4.5 + (1.0 - p) * 5.0);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(118, 224, 62)), null, new Point(53.0, 0.0), 4.0 * p, 4.0 * p);
            }

            dc.Pop();
        }
    }
}
