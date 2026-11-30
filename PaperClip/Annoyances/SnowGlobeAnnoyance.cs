using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class SnowGlobeOverlayEffect : IOverlayEffect
    {
        private sealed class SnowFlake
        {
            public double X, Y, Vy, DriftAmp, DriftPhase, Radius;
            public byte Alpha;
        }

        private const double TotalDuration = 13.0;
        private readonly List<SnowFlake> _flakes = new List<SnowFlake>(150);
        private readonly Random _rng = new Random();
        private readonly double _windBias;
        private readonly double _gustAmp;
        private double _elapsed;

        public SnowGlobeOverlayEffect(double width, double height)
        {
            // Random snowfall personality: gentle Christmas drift vs blustery sideways blizzard!
            int dir = _rng.Next(2) == 0 ? 1 : -1;
            _windBias = dir * (_rng.Next(3) == 0 ? 78.0 : 12.0 + _rng.NextDouble() * 34.0);
            _gustAmp = 32.0 + _rng.NextDouble() * 48.0;

            for (int i = 0; i < 145; i++)
            {
                double rad = 2.0 + _rng.NextDouble() * 4.6;
                _flakes.Add(new SnowFlake
                {
                    X = _rng.NextDouble() * width,
                    Y = -_rng.NextDouble() * (height * 0.75),
                    Vy = 55.0 + rad * 18.0 + _rng.NextDouble() * 45.0,
                    DriftAmp = 18.0 + _rng.NextDouble() * 42.0,
                    DriftPhase = _rng.NextDouble() * Math.PI * 2.0,
                    Radius = rad,
                    Alpha = (byte)(155 + _rng.Next(95))
                });
            }
        }

        public string EffectId => "SnowGlobe";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 90;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            bool keepRespawning = _elapsed < TotalDuration - 3.0;
            double gust = _windBias + Math.Sin(_elapsed * 0.95) * _gustAmp;

            for (int i = 0; i < _flakes.Count; i++)
            {
                SnowFlake f = _flakes[i];
                f.Y += f.Vy * dt;
                f.X += (gust + Math.Sin(_elapsed * 2.1 + f.DriftPhase) * f.DriftAmp) * dt;
                if (f.X < -12.0) f.X = width + 10.0;
                if (f.X > width + 12.0) f.X = -10.0;
                if (f.Y > height + 8.0 && keepRespawning)
                {
                    f.Y = -10.0 - _rng.NextDouble() * 35.0;
                    f.X = _rng.NextDouble() * width;
                }
            }

            if (_elapsed >= TotalDuration) Clear();
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            double intro = Math.Min(1.0, t / 0.7);
            double melt = t > TotalDuration - 2.4 ? Math.Max(0.0, (TotalDuration - t) / 2.4) : 1.0;
            double opacity = intro * melt;
            if (opacity <= 0.01) return;

            dc.PushOpacity(opacity);

            dc.DrawRoundedRectangle(null, OverlayDrawUtil.CreatePen(Color.FromArgb(85, 215, 240, 255), 14.0), new Rect(4, 4, Math.Max(10, width - 8), Math.Max(10, height - 8)), 22.0, 22.0);

            SolidColorBrush flakeShadow = OverlayDrawUtil.CreateBrush(Color.FromArgb(70, 130, 165, 205));
            for (int i = 0; i < _flakes.Count; i++)
            {
                SnowFlake f = _flakes[i];
                if (f.Y < -14.0 || f.Y > height + 12.0) continue;
                dc.DrawEllipse(flakeShadow, null, new Point(f.X + 1.0, f.Y + 1.2), f.Radius + 0.6, f.Radius + 0.6);
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(f.Alpha, 255, 255, 255)), null, new Point(f.X, f.Y), f.Radius, f.Radius);
            }

            double bankHeight = 36.0 * Math.Min(1.0, t / 6.5) * melt;
            if (bankHeight > 1.5)
            {
                StreamGeometry drift = new StreamGeometry();
                using (StreamGeometryContext ctx = drift.Open())
                {
                    ctx.BeginFigure(new Point(0.0, height), isFilled: true, isClosed: true);
                    ctx.LineTo(new Point(0.0, height - bankHeight * 0.72), isStroked: true, isSmoothJoin: true);
                    const int hills = 8;
                    for (int k = 1; k <= hills; k++)
                    {
                        double x0 = width * (k - 1) / hills;
                        double x1 = width * k / hills;
                        double xm = (x0 + x1) * 0.5;
                        double hillAmp = 0.65 + 0.52 * Math.Abs(Math.Sin(k * 1.45));
                        ctx.QuadraticBezierTo(new Point(xm, height - bankHeight * hillAmp), new Point(x1, height - bankHeight * (0.62 + 0.25 * Math.Cos(k * 1.9))), isStroked: true, isSmoothJoin: true);
                    }
                    ctx.LineTo(new Point(width, height), isStroked: true, isSmoothJoin: true);
                }
                drift.Freeze();

                LinearGradientBrush snowBankBrush = new LinearGradientBrush(Color.FromArgb(238, 252, 254, 255), Color.FromArgb(245, 214, 232, 248), new Point(0.5, 0.0), new Point(0.5, 1.0));
                snowBankBrush.Freeze();
                dc.DrawGeometry(snowBankBrush, OverlayDrawUtil.CreatePen(Color.FromArgb(160, 175, 206, 235), 2.0), drift);
            }

            dc.Pop();
        }

        public void Clear()
        {
            _elapsed = TotalDuration + 1.0;
            _flakes.Clear();
        }
    }

    internal sealed class SnowGlobeAnnoyance : IAnnoyanceModule
    {
        private double _elapsed;
        private bool _blizzardStarted;

        public string Id => "SnowGlobe";
        public string MenuTitle => "Monitor Snow Globe";
        public string ToggleTitle => "Monitor Snow Globe";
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

            _elapsed = 0.0;
            _blizzardStarted = false;
            ctx.Clippy.CustomPropDrawer = DrawWinterBeanie;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Sounds.PlaySnowGlobeJingle();
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_elapsed < 0.85)
            {
                double shake = Math.Sin(_elapsed * 44.0) * 14.0;
                ctx.Clippy.SetBouncePose(Math.Abs(shake) * 0.4, 1.0);
                ctx.Clippy.ApplyDragImpulse(new Vector(shake * 0.8, 0.0));
                return true;
            }

            if (!_blizzardStarted)
            {
                _blizzardStarted = true;
                ctx.Clippy.SetBouncePose(0.0, 1.0);
                double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
                double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
                ctx.Overlay.Canvas.AddOrReplaceEffect(new SnowGlobeOverlayEffect(w, h));

                ctx.EnsureBubbleOnScreen();
                ctx.Sounds.PlayBubblePop();
                ctx.Clippy.Expression = ClippyExpression.Curious;
                ctx.Bubble.ShowQuip(
                    "Brrr!! Shook your monitor like a 1997 gift-shop snow globe! Don't worry — the snowbank along the bottom will melt in a few seconds!",
                    "Cozy, Clippy!");
            }

            if (_elapsed >= 7.2)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }
            return true;
        }

        public void Stop(AnnoyanceContext ctx) { }

        private static void DrawWinterBeanie(DrawingContext dc, Point handPt)
        {
            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(30, 32, 40), 1.6);
            SolidColorBrush redKnit = OverlayDrawUtil.CreateBrush(Color.FromRgb(208, 34, 48));
            SolidColorBrush creamKnit = OverlayDrawUtil.CreateBrush(Color.FromRgb(246, 244, 236));

            dc.PushTransform(new RotateTransform(-8.0, 86.0, 36.0));
            StreamGeometry dome = new StreamGeometry();
            using (StreamGeometryContext ctx = dome.Open())
            {
                ctx.BeginFigure(new Point(64.0, 42.0), isFilled: true, isClosed: true);
                ctx.ArcTo(new Point(108.0, 42.0), new Size(22.0, 26.0), 0.0, false, SweepDirection.Clockwise, true, true);
            }
            dome.Freeze();
            dc.DrawGeometry(redKnit, outlinePen, dome);
            dc.DrawLine(ClippyCanvas.CreateFrozenPen(Color.FromRgb(246, 244, 236), 4.0), new Point(68.0, 31.0), new Point(104.0, 31.0));
            dc.DrawRoundedRectangle(creamKnit, outlinePen, new Rect(61.0, 37.0, 50.0, 11.0), 5.0, 5.0);
            dc.DrawEllipse(creamKnit, outlinePen, new Point(86.0, 13.0), 7.5, 7.5);
            dc.Pop();
        }
    }
}
