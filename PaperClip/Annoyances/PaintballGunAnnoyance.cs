using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class PaintballOverlayEffect : IOverlayEffect
    {
        private sealed class FlyingPaintball
        {
            public Point Start, Target, Current, Prev;
            public Color Color;
            public double Elapsed, FlightDuration;
        }

        private readonly List<FlyingPaintball> _flying = new List<FlyingPaintball>(16);
        private readonly List<DrawingGroup> _splats = new List<DrawingGroup>(32);
        private readonly List<WetPaintDrip> _drips = new List<WetPaintDrip>(48);
        private readonly Random _rng = new Random();
        private readonly Action _onSplatSound;
        private double _squeegeeWipeFraction;

        public PaintballOverlayEffect(Action onSplatSound)
        {
            _onSplatSound = onSplatSound;
        }

        public string EffectId => "PaintballSplats";
        public bool IsActive => _flying.Count > 0 || _splats.Count > 0;
        public bool IsFlying => _flying.Count > 0;
        public bool CountsAsPaint => _splats.Count > 0;
        public bool WantsCursorTracking => false;
        public int ZOrder => 22;

        public void Launch(Point muzzleOverlayPt, Point targetOverlayPt, double width, double height, Color paintColor)
        {
            Point clampedTarget = new Point(
                Math.Max(34.0, Math.Min(width - 34.0, targetOverlayPt.X)),
                Math.Max(34.0, Math.Min(height - 34.0, targetOverlayPt.Y)));
            double dist = (clampedTarget - muzzleOverlayPt).Length;
            double duration = Math.Max(0.09, Math.Min(0.32, dist / 2150.0));

            _flying.Add(new FlyingPaintball
            {
                Start = muzzleOverlayPt,
                Target = clampedTarget,
                Current = muzzleOverlayPt,
                Prev = muzzleOverlayPt,
                Color = paintColor,
                Elapsed = 0.0,
                FlightDuration = duration
            });
        }

        public void SetSqueegeeWipeFraction(double fraction) => _squeegeeWipeFraction = fraction;

        public bool Step(double dt, double width, double height)
        {
            bool changed = false;

            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                FlyingPaintball b = _flying[i];
                b.Prev = b.Current;
                b.Elapsed += dt;
                double p = b.FlightDuration > 0.0 ? Math.Min(1.0, b.Elapsed / b.FlightDuration) : 1.0;
                double arcLift = Math.Sin(Math.PI * p) * 28.0;
                b.Current = new Point(
                    b.Start.X + (b.Target.X - b.Start.X) * p,
                    b.Start.Y + (b.Target.Y - b.Start.Y) * p - arcLift);

                if (p >= 1.0)
                {
                    _flying.RemoveAt(i);
                    double splatRadius = 24.0 + _rng.NextDouble() * 20.0;
                    _splats.Add(BuildSplatVisual(b.Target, b.Color, splatRadius));

                    int dripCount = _rng.Next(1, 3);
                    for (int d = 0; d < dripCount; d++)
                    {
                        Point dripOrigin = new Point(
                            b.Target.X + (_rng.NextDouble() - 0.5) * splatRadius * 1.1,
                            b.Target.Y + splatRadius * 0.45);
                        _drips.Add(new WetPaintDrip(dripOrigin, b.Color, 32.0 + _rng.NextDouble() * 68.0, 12.0 + _rng.NextDouble() * 14.0, 1.05, 0.92));
                    }

                    _onSplatSound();
                }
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
                dc.DrawEllipse(drip.BeadBrush, null, tip, 3.2, 3.8);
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

            for (int i = 0; i < _flying.Count; i++)
            {
                FlyingPaintball b = _flying[i];
                dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromArgb(140, b.Color.R, b.Color.G, b.Color.B), 7.5), b.Prev, b.Current);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(b.Color), OverlayDrawUtil.CreatePen(Color.FromArgb(200, 20, 22, 28), 1.4), b.Current, 6.2, 6.2);
                dc.DrawEllipse(Brushes.White, null, new Point(b.Current.X - 2.0, b.Current.Y - 2.0), 1.8, 1.8);
            }
        }

        private DrawingGroup BuildSplatVisual(Point center, Color color, double baseRadius)
        {
            DrawingGroup group = new DrawingGroup();
            using (DrawingContext dc = group.Open())
            {
                SolidColorBrush shadowBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(95, 14, 16, 22));
                SolidColorBrush mainBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(232, color.R, color.G, color.B));
                Pen rimPen = OverlayDrawUtil.CreatePen(Color.FromArgb(180, (byte)(color.R * 0.65), (byte)(color.G * 0.65), (byte)(color.B * 0.65)), 1.6);

                const int lobes = 18;
                Point[] ringPts = new Point[lobes];
                for (int i = 0; i < lobes; i++)
                {
                    double ang = (Math.PI * 2.0 * i / lobes) + (_rng.NextDouble() - 0.5) * 0.14;
                    double rad = i % 2 == 0 ? baseRadius * (0.95 + _rng.NextDouble() * 0.58) : baseRadius * (0.48 + _rng.NextDouble() * 0.28);
                    ringPts[i] = new Point(center.X + Math.Cos(ang) * rad, center.Y + Math.Sin(ang) * rad);
                }

                StreamGeometry blob = new StreamGeometry();
                using (StreamGeometryContext ctx = blob.Open())
                {
                    Point startMid = new Point((ringPts[lobes - 1].X + ringPts[0].X) * 0.5, (ringPts[lobes - 1].Y + ringPts[0].Y) * 0.5);
                    ctx.BeginFigure(startMid, isFilled: true, isClosed: true);
                    for (int i = 0; i < lobes; i++)
                    {
                        Point cur = ringPts[i];
                        Point next = ringPts[(i + 1) % lobes];
                        ctx.QuadraticBezierTo(cur, new Point((cur.X + next.X) * 0.5, (cur.Y + next.Y) * 0.5), isStroked: true, isSmoothJoin: true);
                    }
                }
                blob.Freeze();

                dc.PushTransform(new TranslateTransform(2.5, 3.5));
                dc.DrawGeometry(shadowBrush, null, blob);
                dc.Pop();
                dc.DrawGeometry(mainBrush, rimPen, blob);

                int droplets = 10 + _rng.Next(6);
                for (int d = 0; d < droplets; d++)
                {
                    double ang = _rng.NextDouble() * Math.PI * 2.0;
                    double dist = baseRadius * (1.05 + _rng.NextDouble() * 1.15);
                    double rx = 2.2 + _rng.NextDouble() * 5.2;
                    double ry = rx * (0.65 + _rng.NextDouble() * 0.55);
                    Point pt = new Point(center.X + Math.Cos(ang) * dist, center.Y + Math.Sin(ang) * dist);
                    dc.PushTransform(new RotateTransform(ang * 180.0 / Math.PI, pt.X, pt.Y));
                    dc.DrawEllipse(mainBrush, null, pt, rx, ry);
                    dc.Pop();
                }

                SolidColorBrush glossBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(145, 255, 255, 255));
                dc.PushTransform(new RotateTransform(-28.0, center.X - baseRadius * 0.25, center.Y - baseRadius * 0.25));
                dc.DrawEllipse(glossBrush, null, new Point(center.X - baseRadius * 0.25, center.Y - baseRadius * 0.25), baseRadius * 0.28, baseRadius * 0.14);
                dc.Pop();
            }
            group.Freeze();
            return group;
        }

        public void Clear()
        {
            _flying.Clear();
            _splats.Clear();
            _drips.Clear();
            _squeegeeWipeFraction = 0.0;
        }
    }

    internal sealed class PaintballGunAnnoyance : IAnnoyanceModule
    {
        private static readonly Color[] Palette =
        {
            Color.FromRgb(255, 36, 136),
            Color.FromRgb(48, 232, 74),
            Color.FromRgb(0, 214, 255),
            Color.FromRgb(255, 140, 16),
            Color.FromRgb(255, 224, 24),
            Color.FromRgb(176, 68, 255)
        };

        private PaintballOverlayEffect? _effect;
        private int _shotsRemaining;
        private double _shotCooldown;
        private double _aimAngleDeg;
        private double _recoil;
        private Color _chamberColor = Palette[0];

        public string Id => "PaintballGun";
        public string MenuTitle => "Paintball Gun Rampage";
        public string ToggleTitle => "Paintball Gun Rampage";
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

            _effect = ctx.Overlay.Canvas.GetEffect<PaintballOverlayEffect>();
            if (_effect == null)
            {
                _effect = new PaintballOverlayEffect(() => ctx.Sounds.PlayPaintballSplat());
                ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);
            }

            _shotsRemaining = ctx.Rng.Next(10, 14);
            _shotCooldown = 0.30;
            _recoil = 0.0;
            _chamberColor = Palette[ctx.Rng.Next(Palette.Length)];

            ctx.Clippy.SetTapPose(1.06, 0.88, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawPaintballGunProp;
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

            if (_recoil > 0.0)
            {
                _recoil = Math.Max(0.0, _recoil - dt * 5.8);
            }

            Point handScreenPx = ctx.Clippy.PointToScreen(new Point(142.0, 108.0));
            Point handOverlayPt = ctx.Overlay.Canvas.PointFromScreen(handScreenPx);
            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            Point aimPoint = new Point(overlayW * 0.5, overlayH * 0.45);
            if (NativeMethods.TryGetCursorPosition(out int cx, out int cy))
            {
                Point cursorOverlayPt = ctx.Overlay.Canvas.PointFromScreen(new Point(cx, cy));
                if (cursorOverlayPt.X >= -60.0 && cursorOverlayPt.X <= overlayW + 60.0 &&
                    cursorOverlayPt.Y >= -60.0 && cursorOverlayPt.Y <= overlayH + 60.0)
                {
                    aimPoint = new Point(
                        Math.Max(40.0, Math.Min(overlayW - 40.0, cursorOverlayPt.X)),
                        Math.Max(40.0, Math.Min(overlayH - 40.0, cursorOverlayPt.Y)));
                }
            }

            _aimAngleDeg = Math.Atan2(aimPoint.Y - handOverlayPt.Y, aimPoint.X - handOverlayPt.X) * 180.0 / Math.PI;

            if (_shotsRemaining > 0)
            {
                _shotCooldown -= dt;
                if (_shotCooldown <= 0.0)
                {
                    _shotsRemaining--;
                    _shotCooldown = 0.21 + ctx.Rng.NextDouble() * 0.16;

                    Point targetPt = new Point(
                        Math.Max(36.0, Math.Min(overlayW - 36.0, aimPoint.X + (ctx.Rng.NextDouble() - 0.5) * 290.0)),
                        Math.Max(36.0, Math.Min(overlayH - 36.0, aimPoint.Y + (ctx.Rng.NextDouble() - 0.5) * 230.0)));

                    double shotRad = Math.Atan2(targetPt.Y - handOverlayPt.Y, targetPt.X - handOverlayPt.X);
                    _aimAngleDeg = shotRad * 180.0 / Math.PI;

                    Point muzzlePt = new Point(handOverlayPt.X + Math.Cos(shotRad) * 46.0, handOverlayPt.Y + Math.Sin(shotRad) * 46.0);
                    Color paintColor = _chamberColor;
                    _chamberColor = Palette[ctx.Rng.Next(Palette.Length)];
                    _recoil = 1.0;
                    ctx.Clippy.ApplyDragImpulse(new Vector(-Math.Cos(shotRad) * 12.0, -Math.Sin(shotRad) * 8.0));

                    ctx.Sounds.PlayPaintballPop();
                    _effect.Launch(muzzlePt, targetPt, overlayW, overlayH, paintColor);
                    ctx.Overlay.Canvas.InvalidateVisual();
                }
                return true;
            }

            if (!_effect.IsFlying)
            {
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "SUPPRESSING FIRE!! Nice mouse dodging — don't worry, it's 100% washable virtual gelatin and clicks still go right through it!",
                    "Ceasefire, Clippy!",
                    autoWipePaintSeconds: 9.5);
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx) => _effect = null;

        private void DrawPaintballGunProp(DrawingContext dc, Point handPt)
        {
            double recoil = Math.Max(0.0, Math.Min(1.0, _recoil));
            bool aimingLeft = _aimAngleDeg > 90.0 || _aimAngleDeg < -90.0;

            TransformGroup tg = new TransformGroup();
            if (aimingLeft) tg.Children.Add(new ScaleTransform(1.0, -1.0));
            tg.Children.Add(new TranslateTransform(-recoil * 9.5, 0.0));
            tg.Children.Add(new RotateTransform(_aimAngleDeg));
            tg.Children.Add(new TranslateTransform(handPt.X, handPt.Y));
            dc.PushTransform(tg);

            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(20, 22, 28), 1.6);
            SolidColorBrush receiverBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(42, 46, 56));
            SolidColorBrush barrelBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(166, 174, 188));
            SolidColorBrush tankBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(58, 126, 208));
            SolidColorBrush hopperBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(200, 34, 38, 46));

            dc.PushTransform(new RotateTransform(22.0, -4.0, 14.0));
            dc.DrawRoundedRectangle(tankBrush, outlinePen, new Rect(-26.0, 10.0, 24.0, 10.5), 5.0, 5.0);
            dc.Pop();

            dc.DrawRoundedRectangle(receiverBrush, outlinePen, new Rect(-8.0, 2.0, 10.0, 17.0), 3.0, 3.0);
            dc.DrawRoundedRectangle(null, outlinePen, new Rect(1.0, 4.0, 8.0, 7.5), 2.5, 2.5);

            dc.DrawRectangle(receiverBrush, outlinePen, new Rect(2.0, -13.0, 6.0, 8.0));
            dc.DrawEllipse(hopperBrush, outlinePen, new Point(2.0, -21.0), 14.5, 10.0);

            Color[] hopperColors = { Palette[0], Palette[1], Palette[2], Palette[3], _chamberColor };
            Point[] ballOffsets = { new Point(-5.0, -20.0), new Point(1.0, -23.0), new Point(7.5, -20.0), new Point(-1.5, -16.5), new Point(5.0, -16.0) };
            for (int i = 0; i < ballOffsets.Length; i++)
            {
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(hopperColors[i]), null, ballOffsets[i], 3.1, 3.1);
            }

            dc.DrawRoundedRectangle(receiverBrush, outlinePen, new Rect(-10.0, -6.5, 28.0, 11.5), 3.0, 3.0);
            dc.DrawRoundedRectangle(barrelBrush, outlinePen, new Rect(17.0, -4.5, 28.0, 6.8), 2.0, 2.0);
            for (int v = 0; v < 3; v++)
            {
                dc.DrawEllipse(Brushes.Black, null, new Point(31.0 + v * 4.0, -1.1), 1.0, 1.0);
            }

            if (recoil > 0.22)
            {
                double flashScale = (recoil - 0.22) / 0.78;
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(175 * flashScale), 232, 246, 255)), null, new Point(51.0 + (1.0 - flashScale) * 8.0, -1.0), 11.0 * flashScale + 4.0, 7.5 * flashScale + 3.0);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb((byte)(220 * flashScale), _chamberColor.R, _chamberColor.G, _chamberColor.B)), null, new Point(47.0, -1.0), 5.5 * flashScale + 2.0, 4.5 * flashScale + 1.5);
            }

            dc.Pop();
        }
    }
}
