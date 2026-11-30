using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class ScreenShatterEffect : IOverlayEffect
    {
        private sealed class GlassShard
        {
            public Point[] Vertices = Array.Empty<Point>();
            public Point Centroid;
            public double ReleaseDelay;
            public bool IsDetached;
            public double OffsetX, OffsetY, Vx, Vy, AngleDeg, AngularVelDeg;
            public byte GlintAlpha;
        }

        private const double CrackDuration = 1.48;
        private const double AutoRepairStart = 7.45;
        private const double RepairDuration = 0.85;

        private readonly List<GlassShard> _shards = new List<GlassShard>(96);
        private readonly Point[][] _spiderRays;
        private readonly Point _impactPoint;
        private readonly double _maxRadius;
        private readonly SoundEffects _sounds;
        private double _elapsed;
        private bool _crack2Fired;
        private bool _crack3Fired;
        private bool _fallFired;

        public ScreenShatterEffect(Point impactPoint, double w, double h, SoundEffects sounds)
        {
            _sounds = sounds;
            Random rng = new Random();
            _impactPoint = new Point(Math.Max(20.0, Math.Min(w - 20.0, impactPoint.X)), Math.Max(20.0, Math.Min(h - 20.0, impactPoint.Y)));

            double dTL = (_impactPoint - new Point(0, 0)).Length;
            double dTR = (_impactPoint - new Point(w, 0)).Length;
            double dBL = (_impactPoint - new Point(0, h)).Length;
            double dBR = (_impactPoint - new Point(w, h)).Length;
            _maxRadius = Math.Max(Math.Max(dTL, dTR), Math.Max(dBL, dBR)) * 1.12;

            const int rayCount = 14;
            double[] ringRadii = { 54.0, 128.0, 240.0, 410.0, 670.0, _maxRadius };
            int ringCount = ringRadii.Length;

            _spiderRays = new Point[rayCount][];
            for (int r = 0; r < rayCount; r++)
            {
                double curAngle = (Math.PI * 2.0 * r / rayCount) + (rng.NextDouble() - 0.5) * 0.16;
                Point[] pts = new Point[ringCount + 1];
                pts[0] = _impactPoint;
                for (int k = 0; k < ringCount; k++)
                {
                    curAngle += (rng.NextDouble() - 0.5) * 0.14;
                    double rad = k == ringCount - 1 ? _maxRadius : ringRadii[k] * (0.88 + rng.NextDouble() * 0.24);
                    pts[k + 1] = new Point(_impactPoint.X + Math.Cos(curAngle) * rad, _impactPoint.Y + Math.Sin(curAngle) * rad);
                }
                _spiderRays[r] = pts;
            }

            for (int r = 0; r < rayCount; r++)
            {
                Point[] rayA = _spiderRays[r];
                Point[] rayB = _spiderRays[(r + 1) % rayCount];
                for (int k = 0; k < ringCount; k++)
                {
                    Point[] verts = k == 0
                        ? new Point[] { _impactPoint, rayA[1], rayB[1] }
                        : new Point[] { rayA[k], rayA[k + 1], rayB[k + 1], rayB[k] };

                    double cx = 0.0, cy = 0.0;
                    for (int v = 0; v < verts.Length; v++) { cx += verts[v].X; cy += verts[v].Y; }
                    Point centroid = new Point(cx / verts.Length, cy / verts.Length);
                    double dist = (centroid - _impactPoint).Length;
                    double normDist = Math.Min(1.0, dist / Math.Max(1.0, _maxRadius * 0.85));

                    _shards.Add(new GlassShard
                    {
                        Vertices = verts,
                        Centroid = centroid,
                        ReleaseDelay = normDist * 0.58 + rng.NextDouble() * 0.16,
                        Vx = (centroid.X - _impactPoint.X) * (0.08 + rng.NextDouble() * 0.12) + (rng.NextDouble() - 0.5) * 90.0,
                        Vy = -40.0 + rng.NextDouble() * 140.0,
                        AngularVelDeg = (rng.NextDouble() - 0.5) * 210.0,
                        GlintAlpha = (byte)(42 + rng.Next(48))
                    });
                }
            }
        }

        public string EffectId => "ScreenShatter";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < AutoRepairStart + RepairDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 10;

        public void TriggerImmediateRepair()
        {
            if (_elapsed >= 0.0 && _elapsed < AutoRepairStart)
            {
                _elapsed = AutoRepairStart;
            }
        }

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            if (!_crack2Fired && _elapsed >= 0.48) { _crack2Fired = true; _sounds.PlayGlassCrack(); }
            if (!_crack3Fired && _elapsed >= 0.96) { _crack3Fired = true; _sounds.PlayGlassCrack(); }

            if (_elapsed >= CrackDuration)
            {
                if (!_fallFired) { _fallFired = true; _sounds.PlayGlassShatterFall(); }
                double fallElapsed = _elapsed - CrackDuration;
                for (int i = 0; i < _shards.Count; i++)
                {
                    GlassShard shard = _shards[i];
                    if (!shard.IsDetached && fallElapsed >= shard.ReleaseDelay)
                    {
                        shard.IsDetached = true;
                    }
                    if (shard.IsDetached)
                    {
                        shard.Vy += 2150.0 * dt;
                        shard.OffsetX += shard.Vx * dt;
                        shard.OffsetY += shard.Vy * dt;
                        shard.AngleDeg += shard.AngularVelDeg * dt;
                    }
                }
            }

            if (_elapsed >= AutoRepairStart + RepairDuration)
            {
                Clear();
            }

            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            Pen crackShadowPen = OverlayDrawUtil.CreatePen(Color.FromArgb(200, 12, 16, 24), 3.4);
            Pen crackBrightPen = OverlayDrawUtil.CreatePen(Color.FromArgb(245, 242, 250, 255), 1.5);
            Pen shardEdgePen = OverlayDrawUtil.CreatePen(Color.FromArgb(215, 232, 248, 255), 1.25);

            if (t < CrackDuration)
            {
                double growP = Math.Min(1.0, t / (CrackDuration * 0.92));
                double currentRadius = _maxRadius * (0.12 + 0.88 * Math.Pow(growP, 0.72));
                dc.PushClip(new EllipseGeometry(_impactPoint, currentRadius, currentRadius));
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(230, 245, 252, 255)), crackShadowPen, _impactPoint, 11.0, 11.0);

                for (int r = 0; r < _spiderRays.Length; r++)
                {
                    Point[] pts = _spiderRays[r];
                    StreamGeometry ray = new StreamGeometry();
                    using (StreamGeometryContext ctx = ray.Open())
                    {
                        ctx.BeginFigure(pts[0], isFilled: false, isClosed: false);
                        for (int k = 1; k < pts.Length; k++) ctx.LineTo(pts[k], isStroked: true, isSmoothJoin: false);
                    }
                    ray.Freeze();
                    dc.DrawGeometry(null, crackShadowPen, ray);
                    dc.DrawGeometry(null, crackBrightPen, ray);
                }

                int ringCount = _spiderRays[0].Length - 1;
                for (int k = 1; k < ringCount; k++)
                {
                    StreamGeometry ring = new StreamGeometry();
                    using (StreamGeometryContext ctx = ring.Open())
                    {
                        ctx.BeginFigure(_spiderRays[0][k], isFilled: false, isClosed: true);
                        for (int r = 1; r < _spiderRays.Length; r++) ctx.LineTo(_spiderRays[r][k], isStroked: true, isSmoothJoin: false);
                    }
                    ring.Freeze();
                    dc.DrawGeometry(null, crackShadowPen, ring);
                    dc.DrawGeometry(null, crackBrightPen, ring);
                }

                dc.Pop();
                return;
            }

            double repairFrac = t >= AutoRepairStart ? Math.Min(1.0, (t - AutoRepairStart) / RepairDuration) : 0.0;
            double repairLineY = height * repairFrac;

            if (repairFrac < 0.999)
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, repairLineY, width, Math.Max(0.0, height - repairLineY))));
                for (int i = 0; i < _shards.Count; i++)
                {
                    GlassShard shard = _shards[i];
                    if (shard.IsDetached)
                    {
                        dc.DrawGeometry(Brushes.Black, null, BuildPolygon(shard.Vertices));
                    }
                }
                dc.Pop();

                if (repairFrac > 0.005)
                {
                    dc.DrawLine(OverlayDrawUtil.CreatePen(Color.FromArgb(220, 210, 240, 255), 5.0), new Point(0, repairLineY), new Point(width, repairLineY));
                }
            }

            if (repairFrac <= 0.001)
            {
                for (int i = 0; i < _shards.Count; i++)
                {
                    if (!_shards[i].IsDetached)
                    {
                        StreamGeometry poly = BuildPolygon(_shards[i].Vertices);
                        dc.DrawGeometry(null, crackShadowPen, poly);
                        dc.DrawGeometry(null, crackBrightPen, poly);
                    }
                }
            }

            for (int i = 0; i < _shards.Count; i++)
            {
                GlassShard shard = _shards[i];
                if (!shard.IsDetached || shard.Centroid.Y + shard.OffsetY > height + 450.0)
                {
                    continue;
                }

                TransformGroup tg = new TransformGroup();
                tg.Children.Add(new RotateTransform(shard.AngleDeg, shard.Centroid.X, shard.Centroid.Y));
                tg.Children.Add(new TranslateTransform(shard.OffsetX, shard.OffsetY));
                dc.PushTransform(tg);
                dc.DrawGeometry(OverlayDrawUtil.CreateBrush(Color.FromArgb(shard.GlintAlpha, 200, 234, 255)), shardEdgePen, BuildPolygon(shard.Vertices));
                dc.Pop();
            }
        }

        private static StreamGeometry BuildPolygon(Point[] verts)
        {
            StreamGeometry geom = new StreamGeometry();
            using (StreamGeometryContext ctx = geom.Open())
            {
                ctx.BeginFigure(verts[0], isFilled: true, isClosed: true);
                for (int i = 1; i < verts.Length; i++) ctx.LineTo(verts[i], isStroked: true, isSmoothJoin: false);
            }
            geom.Freeze();
            return geom;
        }

        public void Clear()
        {
            _elapsed = AutoRepairStart + RepairDuration + 1.0;
            _shards.Clear();
        }
    }

    internal sealed class ShatterScreenAnnoyance : IAnnoyanceModule
    {
        private ScreenShatterEffect? _effect;
        private double _elapsed;
        private int _tapCount;
        private bool _impactTriggered;
        private bool _voidBubbleShown;

        public string Id => "ShatterScreen";
        public string MenuTitle => "Tap Too Hard (Shatter Screen Glass)";
        public string ToggleTitle => "Tap Too Hard (Shatter Screen Glass)";
        public AnnoyanceCategory Category => AnnoyanceCategory.Retro90s;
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
            ctx.Clippy.SetBouncePose(0.0, 1.0);
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            _effect = null;
            _elapsed = 0.0;
            _tapCount = 0;
            _impactTriggered = false;
            _voidBubbleShown = false;
            ctx.Clippy.Expression = ClippyExpression.ImpatientTap;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_elapsed < 0.90)
            {
                double lean = 1.0 + 0.24 * OverlayDrawUtil.SmoothStep(Math.Min(1.0, _elapsed / 0.22));
                double armExt = OverlayDrawUtil.SmoothStep(Math.Min(1.0, _elapsed / 0.22));
                double strike = 0.0;

                double[] tapTimes = { 0.24, 0.52, 0.80 };
                for (int i = 0; i < tapTimes.Length; i++)
                {
                    double dist = _elapsed - tapTimes[i];
                    if (_tapCount == i && dist >= 0.0)
                    {
                        _tapCount = i + 1;
                        ctx.Clippy.TriggerGlassKnockRipple();

                        if (i < 2)
                        {
                            ctx.Sounds.PlayGlassTap();
                        }
                        else if (!_impactTriggered)
                        {
                            _impactTriggered = true;
                            ctx.Sounds.PlayGlassCrack();
                            ctx.PrepareOverlayOnCurrentMonitor();
                            Point tapScreenPx = ctx.Clippy.PointToScreen(new Point(142.0, 108.0));
                            Point impactOnGlass = ctx.Overlay.Canvas.PointFromScreen(tapScreenPx);
                            double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
                            double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
                            _effect = new ScreenShatterEffect(impactOnGlass, w, h, ctx.Sounds);
                            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

                            ctx.Clippy.Expression = ClippyExpression.Surprised;
                            ctx.EnsureBubbleOnScreen();
                            ctx.Bubble.ShowQuip(
                                "OOPS!! Uh... did I just tap a LITTLE too hard?! Don't move—nobody breathe!!",
                                showButton: false);
                        }
                    }

                    if (dist >= -0.05 && dist <= 0.10)
                    {
                        double mult = i == 2 ? 1.45 : 1.0;
                        strike = Math.Max(strike, (1.0 - Math.Abs(dist) / 0.10) * mult);
                    }
                }

                ctx.Clippy.SetTapPose(lean, armExt, strike);
                return true;
            }

            double recoilP = OverlayDrawUtil.SmoothStep(Math.Min(1.0, (_elapsed - 0.90) / 0.25));
            ctx.Clippy.SetTapPose(1.24 - 0.24 * recoilP, 1.0 - recoilP, 0.0);

            if (!_voidBubbleShown && _elapsed >= 2.85)
            {
                _voidBubbleShown = true;
                ctx.EnsureBubbleOnScreen();
                ctx.Clippy.Expression = ClippyExpression.Surprised;
                ctx.Sounds.PlayBubblePop();
                ctx.Bubble.ShowQuip(
                    "OH NO!! Your entire monitor glass just fell out!! Good thing I keep a spare pane behind my yellow notepad...",
                    "Put the glass back!");
            }

            if (_impactTriggered && (_effect == null || !_effect.IsActive))
            {
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Good as new!! Not a single scratch! Please don't report that to IT Support...",
                    "Careful next time!");
                return false;
            }

            return true;
        }

        public bool OnBubbleChoice(BubbleResponseChoice choice, AnnoyanceContext ctx)
        {
            _effect?.TriggerImmediateRepair();
            ctx.Overlay.Canvas.InvalidateVisual();
            ctx.Bubble.ShowQuip(
                "Phew!! Sliding a brand-new spare pane of 1997 Trinitron glass into your monitor right now...",
                showButton: false);
            return true;
        }

        public void Stop(AnnoyanceContext ctx) => _effect = null;
    }
}
