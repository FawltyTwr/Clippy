using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class FlySwarmOverlayEffect : IOverlayEffect
    {
        internal sealed class BuzzingFly
        {
            public Point Pos;
            public Point Anchor;
            public double OrbitRx;
            public double OrbitRy;
            public double SpeedX;
            public double SpeedY;
            public double Phase;
            public bool Alive = true;
        }

        private readonly List<BuzzingFly> _flies = new List<BuzzingFly>(8);
        private readonly List<DrawingGroup> _splats = new List<DrawingGroup>(8);
        private readonly List<WetPaintDrip> _drips = new List<WetPaintDrip>(16);
        private readonly Random _rng = new Random();

        private readonly SolidColorBrush _flyBodyBrush;
        private readonly SolidColorBrush _wingBrush;
        private readonly Pen _wingPen;

        private double _elapsed;
        private double _squeegeeWipeFraction;

        public FlySwarmOverlayEffect()
        {
            _flyBodyBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(26, 28, 34));
            _wingBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(185, 224, 240, 255));
            _wingPen = OverlayDrawUtil.CreatePen(Color.FromArgb(165, 92, 108, 128), 1.0);
        }

        public string EffectId => "FlySwarmSwat";
        public bool IsActive => HasLivingFlies || _splats.Count > 0;
        public bool CountsAsPaint => _splats.Count > 0;
        public bool WantsCursorTracking => false;
        public int ZOrder => 25;

        public bool HasLivingFlies
        {
            get
            {
                for (int i = 0; i < _flies.Count; i++)
                {
                    if (_flies[i].Alive) return true;
                }
                return false;
            }
        }

        public int TotalFlyCount => _flies.Count;

        public void SpawnSwarm(double width, double height, int count, Random rng)
        {
            _flies.Clear();
            double marginX = Math.Max(90.0, width * 0.12);
            double marginY = Math.Max(90.0, height * 0.14);

            for (int i = 0; i < count; i++)
            {
                Point anchor = new Point(
                    marginX + rng.NextDouble() * Math.Max(60.0, width - marginX * 2.0),
                    marginY + rng.NextDouble() * Math.Max(60.0, height - marginY * 2.0));
                _flies.Add(new BuzzingFly
                {
                    Anchor = anchor,
                    Pos = anchor,
                    OrbitRx = 32.0 + rng.NextDouble() * 68.0,
                    OrbitRy = 22.0 + rng.NextDouble() * 48.0,
                    SpeedX = (rng.Next(2) == 0 ? 1.0 : -1.0) * (1.8 + rng.NextDouble() * 1.9),
                    SpeedY = (rng.Next(2) == 0 ? 1.0 : -1.0) * (2.3 + rng.NextDouble() * 2.2),
                    Phase = rng.NextDouble() * Math.PI * 2.0,
                    Alive = true
                });
            }
        }

        public BuzzingFly? GetNextLivingFly()
        {
            for (int i = 0; i < _flies.Count; i++)
            {
                if (_flies[i].Alive) return _flies[i];
            }
            return null;
        }

        public void SwatFly(BuzzingFly fly)
        {
            if (!fly.Alive) return;
            fly.Alive = false;

            double radius = 19.0 + _rng.NextDouble() * 14.0;
            _splats.Add(BuildRedFlyGutsSplat(fly.Pos, radius));

            Color gutsRed = Color.FromRgb(178, 18, 28);
            int dripCount = _rng.Next(1, 3);
            for (int d = 0; d < dripCount; d++)
            {
                Point origin = new Point(fly.Pos.X + (_rng.NextDouble() - 0.5) * radius * 0.8, fly.Pos.Y + radius * 0.35);
                _drips.Add(new WetPaintDrip(origin, gutsRed, 28.0 + _rng.NextDouble() * 58.0, 10.0 + _rng.NextDouble() * 12.0, 0.95, 0.92));
            }
        }

        public void SetSqueegeeWipeFraction(double fraction) => _squeegeeWipeFraction = fraction;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            bool changed = false;

            for (int i = 0; i < _flies.Count; i++)
            {
                BuzzingFly f = _flies[i];
                if (!f.Alive) continue;

                double x = f.Anchor.X + Math.Sin(_elapsed * f.SpeedX + f.Phase) * f.OrbitRx + Math.Sin(_elapsed * 32.0 + i) * 2.5;
                double y = f.Anchor.Y + Math.Cos(_elapsed * f.SpeedY + f.Phase * 1.3) * f.OrbitRy + Math.Cos(_elapsed * 36.0 + i) * 2.5;
                f.Pos = new Point(Math.Max(36.0, Math.Min(width - 36.0, x)), Math.Max(36.0, Math.Min(height - 36.0, y)));
                changed = true;
            }

            for (int i = 0; i < _drips.Count; i++)
            {
                WetPaintDrip d = _drips[i];
                if (d.CurrentLength < d.MaxLength)
                {
                    d.CurrentLength = Math.Min(d.MaxLength, d.CurrentLength + d.Speed * dt);
                    changed = true;
                }
            }

            return changed;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            bool clippedWipe = _squeegeeWipeFraction > 0.001;
            double wipeLineY = height * _squeegeeWipeFraction;

            if (clippedWipe)
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, wipeLineY, width, Math.Max(0.0, height - wipeLineY))));
            }

            // 1. Comical glossy red fly-guts splats & slow drips on the monitor glass
            for (int i = 0; i < _splats.Count; i++)
            {
                dc.DrawDrawing(_splats[i]);
            }

            for (int i = 0; i < _drips.Count; i++)
            {
                WetPaintDrip drip = _drips[i];
                if (drip.CurrentLength < 1.5) continue;
                Point tip = new Point(drip.Origin.X, drip.Origin.Y + drip.CurrentLength);
                dc.DrawLine(drip.DripPen, drip.Origin, tip);
                dc.DrawEllipse(drip.BeadBrush, null, tip, 2.8, 3.4);
            }

            if (clippedWipe)
            {
                dc.Pop();
                if (_squeegeeWipeFraction < 0.995)
                {
                    Pen foamPen = OverlayDrawUtil.CreatePen(Color.FromArgb(215, 225, 248, 255), 8.0);
                    Pen bladePen = OverlayDrawUtil.CreatePen(Color.FromArgb(230, 30, 136, 229), 4.0);
                    dc.DrawLine(foamPen, new Point(0, wipeLineY - 3.0), new Point(width, wipeLineY - 3.0));
                    dc.DrawLine(bladePen, new Point(0, wipeLineY), new Point(width, wipeLineY));
                }
            }

            // 2. Live buzzing cartoon flies
            double wingFlap = Math.Sin(_elapsed * 92.0) * 24.0;
            for (int i = 0; i < _flies.Count; i++)
            {
                BuzzingFly f = _flies[i];
                if (!f.Alive) continue;

                dc.PushTransform(new RotateTransform(-28.0 + wingFlap, f.Pos.X, f.Pos.Y));
                dc.DrawEllipse(_wingBrush, _wingPen, new Point(f.Pos.X - 4.8, f.Pos.Y - 5.2), 6.2, 3.2);
                dc.Pop();

                dc.PushTransform(new RotateTransform(28.0 - wingFlap, f.Pos.X, f.Pos.Y));
                dc.DrawEllipse(_wingBrush, _wingPen, new Point(f.Pos.X + 4.8, f.Pos.Y - 5.2), 6.2, 3.2);
                dc.Pop();

                dc.DrawEllipse(_flyBodyBrush, null, f.Pos, 5.2, 3.8);
                // Tiny red cartoon bug eyes!
                SolidColorBrush eyeBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(220, 38, 42));
                dc.DrawEllipse(eyeBrush, null, new Point(f.Pos.X - 2.0, f.Pos.Y - 1.2), 1.4, 1.4);
                dc.DrawEllipse(eyeBrush, null, new Point(f.Pos.X + 2.0, f.Pos.Y - 1.2), 1.4, 1.4);
            }
        }

        private DrawingGroup BuildRedFlyGutsSplat(Point center, double baseRadius)
        {
            DrawingGroup group = new DrawingGroup();
            using (DrawingContext dc = group.Open())
            {
                // Vibrant cartoon crimson / cherry-red fly-guts splat!
                RadialGradientBrush gutsBrush = new RadialGradientBrush(
                    Color.FromArgb(240, 212, 22, 34),
                    Color.FromArgb(228, 138, 12, 20));
                gutsBrush.Freeze();
                Pen rimPen = OverlayDrawUtil.CreatePen(Color.FromArgb(185, 92, 8, 14), 1.4);

                const int lobes = 16;
                Point[] pts = new Point[lobes];
                for (int i = 0; i < lobes; i++)
                {
                    double a = (Math.PI * 2.0 * i) / lobes + (_rng.NextDouble() - 0.5) * 0.16;
                    double rad = (i % 2 == 0)
                        ? baseRadius * (0.90 + _rng.NextDouble() * 0.65)
                        : baseRadius * (0.42 + _rng.NextDouble() * 0.28);
                    pts[i] = new Point(center.X + Math.Cos(a) * rad, center.Y + Math.Sin(a) * rad);
                }

                StreamGeometry blob = new StreamGeometry();
                using (StreamGeometryContext ctx = blob.Open())
                {
                    Point startMid = new Point((pts[lobes - 1].X + pts[0].X) * 0.5, (pts[lobes - 1].Y + pts[0].Y) * 0.5);
                    ctx.BeginFigure(startMid, isFilled: true, isClosed: true);
                    for (int i = 0; i < lobes; i++)
                    {
                        Point cur = pts[i];
                        Point next = pts[(i + 1) % lobes];
                        ctx.QuadraticBezierTo(cur, new Point((cur.X + next.X) * 0.5, (cur.Y + next.Y) * 0.5), isStroked: true, isSmoothJoin: true);
                    }
                }
                blob.Freeze();
                dc.DrawGeometry(gutsBrush, rimPen, blob);

                // Flying red splatter droplets around impact point
                SolidColorBrush dropBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(230, 186, 16, 26));
                int drops = 8 + _rng.Next(6);
                for (int d = 0; d < drops; d++)
                {
                    double a = _rng.NextDouble() * Math.PI * 2.0;
                    double dist = baseRadius * (1.05 + _rng.NextDouble() * 1.15);
                    double r = 1.6 + _rng.NextDouble() * 3.8;
                    dc.DrawEllipse(dropBrush, null, new Point(center.X + Math.Cos(a) * dist, center.Y + Math.Sin(a) * dist), r, r * 0.8);
                }

                // Squashed dark fly speck + tiny crooked cartoon wing stuck in the splat!
                dc.DrawEllipse(_flyBodyBrush, null, center, 4.4, 2.8);
                dc.PushTransform(new RotateTransform(_rng.Next(360), center.X, center.Y));
                dc.DrawEllipse(_wingBrush, _wingPen, new Point(center.X + 5.5, center.Y - 2.5), 4.6, 2.2);
                dc.Pop();

                // Wet glossy highlight
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(130, 255, 224, 224)), null, new Point(center.X - baseRadius * 0.22, center.Y - baseRadius * 0.24), baseRadius * 0.22, baseRadius * 0.11);
            }
            group.Freeze();
            return group;
        }

        public void Clear()
        {
            _flies.Clear();
            _splats.Clear();
            _drips.Clear();
            _squeegeeWipeFraction = 0.0;
        }
    }

    internal sealed class FlySwarmSwatAnnoyance : IAnnoyanceModule
    {
        private static readonly Color[] SwatterColors =
        {
            Color.FromRgb(42, 206, 98),  // Neon Green Flyswatter
            Color.FromRgb(236, 52, 68),  // Classic Red Flyswatter
            Color.FromRgb(48, 152, 244)  // Retro Blue Flyswatter
        };

        private static readonly string[] VictoryQuips =
        {
            "SMACK!! Got every single one of those pesky flies! Don't worry — I'll squeegee the... er... bug jam off your glass in a moment!",
            "Five-star pest control service! My rolled-up legal pad never misses! Clicks still go right through the splats!",
            "BOOM! Fly swarm eliminated! Sorry about the red splats on your monitor — I got a little carried away!"
        };

        private FlySwarmOverlayEffect? _effect;
        private FlySwarmOverlayEffect.BuzzingFly? _targetFly;
        private double _homeLeft;
        private double _homeTop;
        private double _hopStartLeft;
        private double _hopStartTop;
        private double _hopTargetLeft;
        private double _hopTargetTop;
        private double _hopElapsed;
        private double _hopDuration;
        private double _swatAnimProgress;
        private bool _isSwatting;
        private bool _returningHome;
        private bool _useRolledNotepad;
        private Color _swatterColor = SwatterColors[0];

        public string Id => "FlySwarmSwat";
        public string MenuTitle => "Fly Swarm & Swat";
        public string ToggleTitle => "Fly Swarm & Swat";
        public AnnoyanceCategory Category => AnnoyanceCategory.ScreenGlass;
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

            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            _effect = ctx.Overlay.Canvas.GetEffect<FlySwarmOverlayEffect>();
            if (_effect == null)
            {
                _effect = new FlySwarmOverlayEffect();
                ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            }

            int flyCount = ctx.Rng.Next(4, 8);
            _effect.SpawnSwarm(overlayW, overlayH, flyCount, ctx.Rng);

            _useRolledNotepad = ctx.Rng.Next(2) == 0;
            _swatterColor = SwatterColors[ctx.Rng.Next(SwatterColors.Length)];

            _homeLeft = ctx.WindowLeft;
            _homeTop = ctx.WindowTop;
            _returningHome = false;
            _isSwatting = false;
            _swatAnimProgress = 0.0;

            BeginHopToNextFly(ctx);

            ctx.Clippy.SetTapPose(1.06, 0.85, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawSwatWeaponProp;
            ctx.Clippy.Expression = ClippyExpression.Surprised;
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

            if (_isSwatting)
            {
                _swatAnimProgress += dt / 0.24;
                if (_swatAnimProgress >= 0.50 && _targetFly != null && _targetFly.Alive)
                {
                    _effect.SwatFly(_targetFly);
                    ctx.Overlay.Canvas.InvalidateVisual();
                    ctx.Sounds.PlayFlySwatSmack();
                    ctx.Clippy.TriggerGlassKnockRipple();
                }

                if (_swatAnimProgress >= 1.0)
                {
                    _isSwatting = false;
                    _swatAnimProgress = 0.0;
                    _targetFly = null;
                    BeginHopToNextFly(ctx);
                }
                return true;
            }

            _hopElapsed += dt;
            double p = Math.Min(1.0, _hopElapsed / _hopDuration);
            double smooth = OverlayDrawUtil.SmoothStep(p);

            // Track moving target fly dynamically right up until impact!
            if (!_returningHome && _targetFly != null && _targetFly.Alive)
            {
                ComputeTargetWindowForFly(ctx, _targetFly.Pos, out _hopTargetLeft, out _hopTargetTop);
            }

            double nx = _hopStartLeft + (_hopTargetLeft - _hopStartLeft) * smooth;
            double ny = _hopStartTop + (_hopTargetTop - _hopStartTop) * smooth - Math.Sin(Math.PI * p) * 78.0;
            Vector delta = new Vector(nx - ctx.WindowLeft, ny - ctx.WindowTop);
            ctx.MoveWindowAtomically(nx, ny);
            ctx.Clippy.ApplyDragImpulse(delta * 0.4);
            ctx.Clippy.SetBouncePose(0.0, 1.0 + 0.12 * Math.Sin(Math.PI * p));

            if (p >= 1.0)
            {
                if (_returningHome)
                {
                    ctx.Clippy.SetBouncePose(0.0, 1.0);
                    ctx.ResetClippyProps();
                    ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                    string quip = VictoryQuips[ctx.Rng.Next(VictoryQuips.Length)];
                    ctx.ShowFollowUpQuip(quip, "Ew, thanks Clippy!", autoWipePaintSeconds: 10.5);
                    return false;
                }

                _isSwatting = true;
                _swatAnimProgress = 0.0;
                ctx.Clippy.Expression = ClippyExpression.ImpatientTap;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _targetFly = null;
            _effect = null;
        }

        private void BeginHopToNextFly(AnnoyanceContext ctx)
        {
            _targetFly = _effect?.GetNextLivingFly();
            _hopStartLeft = ctx.WindowLeft;
            _hopStartTop = ctx.WindowTop;
            _hopElapsed = 0.0;

            if (_targetFly != null)
            {
                ComputeTargetWindowForFly(ctx, _targetFly.Pos, out _hopTargetLeft, out _hopTargetTop);
                _hopDuration = 0.34 + ctx.Rng.NextDouble() * 0.16;
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            }
            else
            {
                _returningHome = true;
                _hopTargetLeft = _homeLeft;
                _hopTargetTop = _homeTop;
                _hopDuration = 0.52;
            }

            ctx.Sounds.PlayHopWhoosh();
        }

        private static void ComputeTargetWindowForFly(AnnoyanceContext ctx, Point flyOverlayPos, out double targetLeft, out double targetTop)
        {
            double overlayL = ctx.Overlay.Left;
            double overlayT = ctx.Overlay.Top;
            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            // Align Clippy's outstretched swatter tip (~x=175, y=365 in MainWindow coords) right onto the fly!
            double desiredL = overlayL + flyOverlayPos.X - 185.0;
            double desiredT = overlayT + flyOverlayPos.Y - 360.0;
            targetLeft = Math.Max(overlayL + 8.0, Math.Min(overlayL + overlayW - ctx.WindowWidth - 8.0, desiredL));
            targetTop = Math.Max(overlayT + 8.0, Math.Min(overlayT + overlayH - ctx.WindowHeight - 8.0, desiredT));
        }

        private void DrawSwatWeaponProp(DrawingContext dc, Point handPt)
        {
            // Wind back then SNAP forward on swat!
            double swingAngle = _isSwatting
                ? -48.0 + Math.Sin(_swatAnimProgress * Math.PI) * 98.0
                : -32.0 + Math.Sin(_hopElapsed * 14.0) * 10.0;

            dc.PushTransform(new TranslateTransform(handPt.X, handPt.Y));
            dc.PushTransform(new RotateTransform(swingAngle));

            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(32, 34, 42), 1.35);

            if (_useRolledNotepad)
            {
                // Rolled-up yellow Office 97 ruled legal pad!
                LinearGradientBrush padBrush = new LinearGradientBrush(
                    Color.FromRgb(252, 246, 168),
                    Color.FromRgb(218, 206, 114),
                    new Point(0.0, 0.0),
                    new Point(1.0, 0.0));
                padBrush.Freeze();
                dc.DrawRoundedRectangle(padBrush, outline, new Rect(-5.0, -52.0, 12.0, 56.0), 4.0, 4.0);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(176, 166, 94)), outline, new Point(1.0, -50.0), 5.5, 2.5);
                Pen rule = ClippyCanvas.CreateFrozenPen(Color.FromArgb(135, 118, 146, 188), 1.0);
                for (int r = 0; r < 5; r++)
                {
                    dc.DrawLine(rule, new Point(-4.0, -40.0 + r * 8.0), new Point(6.0, -40.0 + r * 8.0));
                }
            }
            else
            {
                // Retro colorful plastic mesh flyswatter!
                Pen handlePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(186, 194, 208), 3.0);
                dc.DrawLine(handlePen, new Point(0.0, 6.0), new Point(0.0, -28.0));

                SolidColorBrush meshBrush = OverlayDrawUtil.CreateBrush(_swatterColor);
                dc.DrawRoundedRectangle(meshBrush, outline, new Rect(-14.0, -54.0, 28.0, 28.0), 4.0, 4.0);
                Pen gridPen = ClippyCanvas.CreateFrozenPen(Color.FromArgb(135, 20, 24, 30), 1.0);
                for (int i = -8; i <= 8; i += 4)
                {
                    dc.DrawLine(gridPen, new Point(i, -52.0), new Point(i, -28.0));
                    dc.DrawLine(gridPen, new Point(-12.0, -40.0 + i), new Point(12.0, -40.0 + i));
                }
            }

            dc.Pop();
            dc.Pop();
        }
    }
}
