using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class CrtDegaussEffect : IOverlayEffect
    {
        private const double TotalDuration = 2.15;
        private readonly double _phaseOffset;
        private readonly double _warpScale;
        private double _elapsed;

        public CrtDegaussEffect()
        {
            Random r = new Random();
            _phaseOffset = r.NextDouble() * Math.PI * 2.0;
            _warpScale = 0.78 + r.NextDouble() * 0.62;
        }

        public string EffectId => "CrtDegauss";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 120;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            double decay = Math.Exp(-t * 2.25);
            if (decay < 0.015)
            {
                return;
            }

            if (t < 0.18)
            {
                byte flashAlpha = (byte)(95 * (1.0 - t / 0.18));
                dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(flashAlpha, 235, 248, 255)), null, new Rect(0, 0, width, height));
            }

            Color[] phosphorColors =
            {
                Color.FromRgb(255, 38, 78),
                Color.FromRgb(42, 255, 110),
                Color.FromRgb(56, 148, 255),
                Color.FromRgb(0, 245, 255),
                Color.FromRgb(255, 64, 235)
            };

            byte baseAlpha = (byte)Math.Min(230, 225 * decay);

            for (int c = 0; c < phosphorColors.Length; c++)
            {
                Color col = phosphorColors[c];
                Pen phosphorPen = OverlayDrawUtil.CreatePen(Color.FromArgb(baseAlpha, col.R, col.G, col.B), 4.5 - c * 0.45);

                double phase = t * 34.0 + c * 1.18 + _phaseOffset;
                double bowX = Math.Sin(phase) * 92.0 * _warpScale * decay;
                double bowY = Math.Cos(phase * 1.13) * 68.0 * _warpScale * decay;
                double inset = 18.0 + c * 22.0;

                Point tl = new Point(inset + bowX * 0.35, inset + bowY * 0.35);
                Point tr = new Point(width - inset - bowX * 0.35, inset - bowY * 0.35);
                Point br = new Point(width - inset + bowX * 0.35, height - inset + bowY * 0.35);
                Point bl = new Point(inset - bowX * 0.35, height - inset - bowY * 0.35);

                StreamGeometry pincushion = new StreamGeometry();
                using (StreamGeometryContext ctx = pincushion.Open())
                {
                    ctx.BeginFigure(tl, isFilled: false, isClosed: true);
                    ctx.QuadraticBezierTo(new Point(width * 0.5, inset + bowY), tr, isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(width - inset - bowX, height * 0.5), br, isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(width * 0.5, height - inset - bowY), bl, isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(inset + bowX, height * 0.5), tl, isStroked: true, isSmoothJoin: true);
                }
                pincushion.Freeze();
                dc.DrawGeometry(null, phosphorPen, pincushion);
            }

            byte scanAlpha = (byte)Math.Min(165, 165 * decay * decay);
            if (scanAlpha > 6)
            {
                Pen cyanScanPen = OverlayDrawUtil.CreatePen(Color.FromArgb(scanAlpha, 120, 240, 255), 2.0);
                Pen magScanPen = OverlayDrawUtil.CreatePen(Color.FromArgb(scanAlpha, 255, 110, 220), 2.0);

                for (int row = 1; row <= 9; row++)
                {
                    double baseY = (height / 10.0) * row;
                    double wave = Math.Sin(t * 42.0 + row * 0.9) * 38.0 * decay;
                    StreamGeometry scanline = new StreamGeometry();
                    using (StreamGeometryContext ctx = scanline.Open())
                    {
                        ctx.BeginFigure(new Point(0, baseY - wave * 0.4), isFilled: false, isClosed: false);
                        ctx.QuadraticBezierTo(new Point(width * 0.5, baseY + wave), new Point(width, baseY - wave * 0.4), isStroked: true, isSmoothJoin: true);
                    }
                    scanline.Freeze();
                    dc.DrawGeometry(null, row % 2 == 0 ? cyanScanPen : magScanPen, scanline);
                }
            }
        }

        public void Clear() => _elapsed = TotalDuration + 1.0;
    }

    internal sealed class CrtDegaussAnnoyance : IAnnoyanceModule
    {
        private double _elapsed;
        private double _leverPull;
        private bool _strikeFired;

        public string Id => "CrtDegauss";
        public string MenuTitle => "CRT Monitor \"Degauss\" Lever";
        public string ToggleTitle => "CRT Monitor \"Degauss\" Lever";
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
            ctx.PrepareOverlayOnCurrentMonitor();
            ctx.EnsureBubbleOnScreen();

            _elapsed = 0.0;
            _leverPull = 0.0;
            _strikeFired = false;

            ctx.Clippy.SetTapPose(1.05, 1.0, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawDegaussLeverProp;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Sounds.PlayBubblePop();
            ctx.Bubble.ShowQuip(
                "Whoa!! My sensors detect excessive magnetic posture buildup on your flatscreen! Stand back — pulling the CRT DEGAUSS lever!",
                showButton: false);
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_elapsed < 0.72)
            {
                double p = OverlayDrawUtil.SmoothStep(_elapsed / 0.72);
                _leverPull = p * 0.18;
                ctx.Clippy.SetTapPose(1.05, 1.0, 0.0);
                return true;
            }

            if (_elapsed < 0.94)
            {
                double p = OverlayDrawUtil.SmoothStep((_elapsed - 0.72) / 0.22);
                _leverPull = 0.18 + 0.82 * p;
                ctx.Clippy.SetBouncePose(p * 10.0, 1.0 - p * 0.08);
                return true;
            }

            if (!_strikeFired)
            {
                _strikeFired = true;
                _leverPull = 1.0;
                ctx.Sounds.PlayCrtDegauss();
                ctx.Overlay.Canvas.AddOrReplaceEffect(new CrtDegaussEffect());
                ctx.Clippy.Expression = ClippyExpression.Surprised;
            }

            if (_elapsed < 2.85)
            {
                double wobble = Math.Exp(-(_elapsed - 0.94) * 2.4) * Math.Sin((_elapsed - 0.94) * 44.0) * 14.0;
                ctx.Clippy.ApplyDragImpulse(new Vector(wobble * 0.4, 0.0));
                ctx.Clippy.SetBouncePose(Math.Abs(wobble) * 0.35, 1.0);
                return true;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.SetBouncePose(0.0, 1.0);
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.ShowFollowUpQuip(
                "Ahhh, smell that crisp 1998 Sony Trinitron ozone! Your monitor pixels are 100% demagnetized!",
                "My eyes are still vibrating");
            return false;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _leverPull = 0.0;
        }

        private void DrawDegaussLeverProp(DrawingContext dc, Point handPt)
        {
            Point boxOrigin = new Point(handPt.X + 4.0, handPt.Y - 12.0);
            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(28, 30, 38), 1.6);
            SolidColorBrush boxBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(186, 190, 198));
            SolidColorBrush hazardYellow = OverlayDrawUtil.CreateBrush(Color.FromRgb(245, 200, 36));
            SolidColorBrush knobRed = OverlayDrawUtil.CreateBrush(Color.FromRgb(222, 34, 34));

            dc.DrawRoundedRectangle(boxBrush, outlinePen, new Rect(boxOrigin.X - 10.0, boxOrigin.Y - 14.0, 26.0, 38.0), 3.0, 3.0);
            dc.DrawRectangle(hazardYellow, null, new Rect(boxOrigin.X - 8.0, boxOrigin.Y + 14.0, 22.0, 7.0));
            dc.DrawRectangle(Brushes.Black, null, new Rect(boxOrigin.X + 1.0, boxOrigin.Y - 8.0, 4.0, 20.0));

            double pull = Math.Max(0.0, Math.Min(1.0, _leverPull));
            double angleDeg = -48.0 + pull * 96.0;
            Point pivot = new Point(boxOrigin.X + 3.0, boxOrigin.Y + 2.0);

            dc.PushTransform(new RotateTransform(angleDeg, pivot.X, pivot.Y));
            Pen rodPen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(64, 68, 80), 4.2);
            Point knobCenter = new Point(pivot.X + 24.0, pivot.Y);
            dc.DrawLine(rodPen, pivot, knobCenter);
            dc.DrawEllipse(knobRed, outlinePen, knobCenter, 7.5, 7.5);
            dc.DrawEllipse(Brushes.White, null, new Point(knobCenter.X - 2.2, knobCenter.Y - 2.2), 2.0, 2.0);
            dc.Pop();
        }
    }
}
