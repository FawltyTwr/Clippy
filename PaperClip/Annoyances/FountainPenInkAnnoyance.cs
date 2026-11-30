using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class FountainInkOverlayEffect : IOverlayEffect
    {
        private sealed class InkSplotch
        {
            public Point Center;
            public double Age;
            public double SpreadDuration;
            public double BaseRadius;
            public DrawingGroup Visual = null!;
            public List<WetPaintDrip> Drips = new List<WetPaintDrip>(2);
        }

        private static readonly (Color Dark, Color Bleed, string Name)[] InkChoices =
        {
            (Color.FromRgb(14, 18, 42), Color.FromRgb(24, 34, 86), "midnight blue-black"),
            (Color.FromRgb(18, 46, 138), Color.FromRgb(36, 86, 212), "royal sapphire"),
            (Color.FromRgb(14, 72, 42), Color.FromRgb(28, 128, 72), "deep emerald"),
            (Color.FromRgb(138, 16, 28), Color.FromRgb(206, 36, 52), "teacher-grading red")
        };

        private readonly List<InkSplotch> _splotches = new List<InkSplotch>(28);
        private readonly Random _rng = new Random();
        private double _squeegeeWipeFraction;

        public string EffectId => "FountainInk";
        public bool IsActive => _splotches.Count > 0;
        public bool CountsAsPaint => _splotches.Count > 0;
        public bool WantsCursorTracking => false;
        public int ZOrder => 23;

        public static (Color Dark, Color Bleed, string Name) PickRandomInk(Random rng) => InkChoices[rng.Next(InkChoices.Length)];

        public void AddSplotch(Point center, double baseRadius, Color darkInk, Color bleedInk)
        {
            InkSplotch splotch = new InkSplotch
            {
                Center = center,
                Age = 0.0,
                SpreadDuration = 0.85 + _rng.NextDouble() * 0.55,
                BaseRadius = baseRadius,
                Visual = BuildInkVisual(center, baseRadius, darkInk, bleedInk)
            };

            int dripCount = _rng.Next(1, 3);
            for (int d = 0; d < dripCount; d++)
            {
                Point origin = new Point(
                    center.X + (_rng.NextDouble() - 0.5) * baseRadius * 0.85,
                    center.Y + baseRadius * 0.35);
                splotch.Drips.Add(new WetPaintDrip(
                    origin,
                    darkInk,
                    38.0 + _rng.NextDouble() * 82.0,
                    11.0 + _rng.NextDouble() * 14.0,
                    1.1,
                    0.94));
            }

            _splotches.Add(splotch);
        }

        public void SetSqueegeeWipeFraction(double fraction) => _squeegeeWipeFraction = fraction;

        public bool Step(double dt, double width, double height)
        {
            bool changed = false;
            for (int i = 0; i < _splotches.Count; i++)
            {
                InkSplotch s = _splotches[i];
                if (s.Age < s.SpreadDuration)
                {
                    s.Age = Math.Min(s.SpreadDuration, s.Age + dt);
                    changed = true;
                }

                for (int d = 0; d < s.Drips.Count; d++)
                {
                    WetPaintDrip drip = s.Drips[d];
                    if (s.Age > 0.25 && drip.CurrentLength < drip.MaxLength)
                    {
                        drip.CurrentLength = Math.Min(drip.MaxLength, drip.CurrentLength + drip.Speed * dt);
                        changed = true;
                    }
                }
            }
            return changed;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (_splotches.Count == 0) return;

            bool clippedWipe = _squeegeeWipeFraction > 0.001;
            double wipeLineY = height * _squeegeeWipeFraction;

            if (clippedWipe)
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, wipeLineY, width, Math.Max(0.0, height - wipeLineY))));
            }

            for (int i = 0; i < _splotches.Count; i++)
            {
                InkSplotch s = _splotches[i];
                double p = OverlayDrawUtil.SmoothStep(s.Age / s.SpreadDuration);
                double scale = 0.28 + 0.72 * p;

                dc.PushTransform(new ScaleTransform(scale, scale, s.Center.X, s.Center.Y));
                dc.DrawDrawing(s.Visual);
                dc.Pop();

                for (int d = 0; d < s.Drips.Count; d++)
                {
                    WetPaintDrip drip = s.Drips[d];
                    if (drip.CurrentLength < 1.5) continue;
                    Point tip = new Point(drip.Origin.X, drip.Origin.Y + drip.CurrentLength);
                    dc.DrawLine(drip.DripPen, drip.Origin, tip);
                    dc.DrawEllipse(drip.BeadBrush, null, tip, 3.0, 3.8);
                }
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
        }

        private DrawingGroup BuildInkVisual(Point center, double baseRadius, Color darkInk, Color bleedInk)
        {
            DrawingGroup group = new DrawingGroup();
            using (DrawingContext dc = group.Open())
            {
                RadialGradientBrush bleedBrush = new RadialGradientBrush(
                    Color.FromArgb(165, bleedInk.R, bleedInk.G, bleedInk.B),
                    Color.FromArgb(0, darkInk.R, darkInk.G, darkInk.B));
                bleedBrush.Freeze();
                dc.DrawEllipse(bleedBrush, null, center, baseRadius * 1.48, baseRadius * 1.40);

                RadialGradientBrush inkCore = new RadialGradientBrush(
                    Color.FromArgb(245, darkInk.R, darkInk.G, darkInk.B),
                    Color.FromArgb(232, bleedInk.R, bleedInk.G, bleedInk.B));
                inkCore.Freeze();

                const int lobes = 20;
                Point[] pts = new Point[lobes];
                for (int i = 0; i < lobes; i++)
                {
                    double a = (Math.PI * 2.0 * i) / lobes + (_rng.NextDouble() - 0.5) * 0.14;
                    double rad = (i % 2 == 0)
                        ? baseRadius * (0.92 + _rng.NextDouble() * 0.55)
                        : baseRadius * (0.56 + _rng.NextDouble() * 0.25);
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
                        ctx.QuadraticBezierTo(cur, new Point((cur.X + next.X) * 0.5, (cur.Y + next.Y) * 0.5), isStroked: false, isSmoothJoin: true);
                    }
                }
                blob.Freeze();
                dc.DrawGeometry(inkCore, null, blob);

                SolidColorBrush dropBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(228, darkInk.R, darkInk.G, darkInk.B));
                int drops = 9 + _rng.Next(7);
                for (int d = 0; d < drops; d++)
                {
                    double a = _rng.NextDouble() * Math.PI * 2.0;
                    double dist = baseRadius * (1.02 + _rng.NextDouble() * 1.15);
                    double r = 1.8 + _rng.NextDouble() * 4.4;
                    dc.DrawEllipse(dropBrush, null, new Point(center.X + Math.Cos(a) * dist, center.Y + Math.Sin(a) * dist), r, r * 0.85);
                }

                SolidColorBrush gloss = OverlayDrawUtil.CreateBrush(Color.FromArgb(90, 224, 232, 255));
                dc.PushTransform(new RotateTransform(-24.0, center.X - baseRadius * 0.22, center.Y - baseRadius * 0.22));
                dc.DrawEllipse(gloss, null, new Point(center.X - baseRadius * 0.22, center.Y - baseRadius * 0.22), baseRadius * 0.30, baseRadius * 0.13);
                dc.Pop();
            }
            group.Freeze();
            return group;
        }

        public void Clear()
        {
            _splotches.Clear();
            _squeegeeWipeFraction = 0.0;
        }
    }

    internal sealed class FountainPenInkAnnoyance : IAnnoyanceModule
    {
        private FountainInkOverlayEffect? _effect;
        private double _homeLeft;
        private double _homeTop;
        private double _hopStartLeft;
        private double _hopStartTop;
        private double _hopTargetLeft;
        private double _hopTargetTop;
        private double _hopElapsed;
        private double _hopDuration;
        private double _dripTimer;
        private int _hopsRemaining;
        private bool _returningHome;
        private double _penBobPhase;
        private Color _inkDark = Color.FromRgb(14, 18, 42);
        private Color _inkBleed = Color.FromRgb(24, 34, 86);
        private string _inkName = "midnight blue-black";

        public string Id => "FountainPenInk";
        public string MenuTitle => "Fountain Pen & Ink Pot";
        public string ToggleTitle => "Fountain Pen & Ink Pot";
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

            _effect = ctx.Overlay.Canvas.GetEffect<FountainInkOverlayEffect>();
            if (_effect == null)
            {
                _effect = new FountainInkOverlayEffect();
                ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            }

            var ink = FountainInkOverlayEffect.PickRandomInk(ctx.Rng);
            _inkDark = ink.Dark;
            _inkBleed = ink.Bleed;
            _inkName = ink.Name;

            _homeLeft = ctx.WindowLeft;
            _homeTop = ctx.WindowTop;
            _hopsRemaining = ctx.Rng.Next(4, 8);
            _returningHome = false;
            _dripTimer = 0.18;
            _penBobPhase = 0.0;

            BeginNextHopNearCursor(ctx);

            ctx.Clippy.SetTapPose(1.06, 0.85, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawFountainPenAndInkPot;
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

            _penBobPhase += dt * 11.0;
            _hopElapsed += dt;
            double p = Math.Min(1.0, _hopElapsed / _hopDuration);
            double smooth = OverlayDrawUtil.SmoothStep(p);

            double newLeft = _hopStartLeft + (_hopTargetLeft - _hopStartLeft) * smooth;
            double arcLift = Math.Sin(Math.PI * p) * (_returningHome ? 85.0 : 62.0);
            double newTop = _hopStartTop + (_hopTargetTop - _hopStartTop) * smooth - arcLift;

            Vector delta = new Vector(newLeft - ctx.WindowLeft, newTop - ctx.WindowTop);
            ctx.MoveWindowAtomically(newLeft, newTop);
            ctx.Clippy.ApplyDragImpulse(delta * 0.35);
            ctx.Clippy.SetBouncePose(0.0, 1.0 + 0.10 * Math.Sin(Math.PI * p));

            if (!_returningHome)
            {
                _dripTimer -= dt;
                if (_dripTimer <= 0.0)
                {
                    _dripTimer = 0.22 + ctx.Rng.NextDouble() * 0.14;
                    DropInkSplotchAtPen(ctx, 22.0 + ctx.Rng.NextDouble() * 24.0);
                }
            }

            if (p >= 1.0)
            {
                if (!_returningHome)
                {
                    DropInkSplotchAtPen(ctx, 28.0 + ctx.Rng.NextDouble() * 26.0);
                    _hopsRemaining--;
                    if (_hopsRemaining > 0)
                    {
                        BeginNextHopNearCursor(ctx);
                    }
                    else
                    {
                        _returningHome = true;
                        _hopStartLeft = ctx.WindowLeft;
                        _hopStartTop = ctx.WindowTop;
                        _hopTargetLeft = _homeLeft;
                        _hopTargetTop = _homeTop;
                        _hopElapsed = 0.0;
                        _hopDuration = 0.56;
                        ctx.Sounds.PlayHopWhoosh();
                        ctx.Clippy.Expression = ClippyExpression.Surprised;
                    }
                }
                else
                {
                    ctx.Clippy.SetBouncePose(0.0, 1.0);
                    ctx.ResetClippyProps();
                    ctx.Clippy.Expression = ClippyExpression.Surprised;
                    ctx.ShowFollowUpQuip(
                        $"\"Let me help with that!\" ...Oh dear, my antique 1897 fountain pen leaked {_inkName} ink everywhere! Good thing clicks go right through it and I'll wipe it off shortly!",
                        "Put the quill away!",
                        autoWipePaintSeconds: 10.5);
                    return false;
                }
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx) => _effect = null;

        private void BeginNextHopNearCursor(AnnoyanceContext ctx)
        {
            double overlayL = ctx.Overlay.Left;
            double overlayT = ctx.Overlay.Top;
            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            double anchorX = overlayL + overlayW * 0.5;
            double anchorY = overlayT + overlayH * 0.5;
            if (NativeMethods.TryGetCursorPosition(out int cx, out int cy))
            {
                DpiScale dpi = ctx.GetDpi();
                double sx = dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0;
                double sy = dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0;
                double dipX = cx / sx;
                double dipY = cy / sy;
                if (dipX >= overlayL - 40 && dipX <= overlayL + overlayW + 40 &&
                    dipY >= overlayT - 40 && dipY <= overlayT + overlayH + 40)
                {
                    anchorX = dipX;
                    anchorY = dipY;
                }
            }

            double spreadX = (ctx.Rng.NextDouble() - 0.5) * 320.0;
            double spreadY = (ctx.Rng.NextDouble() - 0.5) * 240.0;

            double targetL = Math.Max(overlayL + 10.0, Math.Min(overlayL + overlayW - ctx.WindowWidth - 10.0, anchorX - 110.0 + spreadX));
            double targetT = Math.Max(overlayT + 10.0, Math.Min(overlayT + overlayH - ctx.WindowHeight - 10.0, anchorY - 340.0 + spreadY));

            _hopStartLeft = ctx.WindowLeft;
            _hopStartTop = ctx.WindowTop;
            _hopTargetLeft = targetL;
            _hopTargetTop = targetT;
            _hopElapsed = 0.0;
            _hopDuration = 0.44 + ctx.Rng.NextDouble() * 0.16;
            ctx.Sounds.PlayHopWhoosh();
        }

        private void DropInkSplotchAtPen(AnnoyanceContext ctx, double radius)
        {
            if (_effect == null) return;
            Point nibScreenPx = ctx.Clippy.PointToScreen(new Point(146.0, 120.0));
            Point nibOverlayPt = ctx.Overlay.Canvas.PointFromScreen(nibScreenPx);
            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
            Point clamped = new Point(
                Math.Max(28.0, Math.Min(overlayW - 28.0, nibOverlayPt.X + (ctx.Rng.NextDouble() - 0.5) * 36.0)),
                Math.Max(28.0, Math.Min(overlayH - 28.0, nibOverlayPt.Y + (ctx.Rng.NextDouble() - 0.5) * 28.0)));

            _effect.AddSplotch(clamped, radius, _inkDark, _inkBleed);
            ctx.Overlay.Canvas.InvalidateVisual();
            ctx.Sounds.PlayInkDripSplotch();
        }

        private void DrawFountainPenAndInkPot(DrawingContext dc, Point handPt)
        {
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(18, 20, 30), 1.35);
            SolidColorBrush inkBrush = OverlayDrawUtil.CreateBrush(_inkDark);
            SolidColorBrush glassBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(175, 204, 224, 242));
            SolidColorBrush goldBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(234, 188, 56));
            SolidColorBrush barrelBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(28, 32, 48));

            double wobble = Math.Sin(_penBobPhase) * 10.0;

            // 1. Little overflowing glass inkwell pot sloshing beside Clippy
            dc.PushTransform(new TranslateTransform(handPt.X - 24.0, handPt.Y + 26.0));
            dc.PushTransform(new RotateTransform(wobble * 0.8));
            dc.DrawRoundedRectangle(glassBrush, outline, new Rect(-11.0, -4.0, 22.0, 18.0), 4.0, 4.0);
            dc.DrawRoundedRectangle(inkBrush, null, new Rect(-9.5, 1.0, 19.0, 11.5), 2.5, 2.5);
            dc.DrawRoundedRectangle(glassBrush, outline, new Rect(-6.5, -10.0, 13.0, 7.0), 2.0, 2.0);
            dc.DrawEllipse(inkBrush, null, new Point(0.0, -9.5), 5.5, 2.2);
            dc.Pop();
            dc.Pop();

            // 2. Vintage black-and-gold fountain pen dripping from its gleaming gold nib
            dc.PushTransform(new TranslateTransform(handPt.X + 4.0, handPt.Y - 2.0));
            dc.PushTransform(new RotateTransform(32.0 + wobble));

            dc.DrawRoundedRectangle(barrelBrush, outline, new Rect(-26.0, -4.0, 36.0, 8.0), 3.5, 3.5);
            dc.DrawRectangle(goldBrush, null, new Rect(5.0, -4.0, 4.0, 8.0));

            StreamGeometry nib = new StreamGeometry();
            using (StreamGeometryContext ctx = nib.Open())
            {
                ctx.BeginFigure(new Point(9.0, -3.5), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(25.0, 0.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(9.0, 3.5), isStroked: true, isSmoothJoin: false);
            }
            nib.Freeze();
            dc.DrawGeometry(goldBrush, outline, nib);
            dc.DrawLine(outline, new Point(12.0, 0.0), new Point(23.5, 0.0));

            // Glossy dark ink drop hanging right off the nib tip!
            double dropStretch = 0.7 + 0.3 * Math.Abs(Math.Sin(_penBobPhase * 1.4));
            dc.DrawEllipse(inkBrush, null, new Point(25.5, 3.5 * dropStretch), 3.0, 4.2 * dropStretch);

            dc.Pop();
            dc.Pop();
        }
    }
}
