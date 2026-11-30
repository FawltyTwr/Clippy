using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Clippy pulls out tiny wooden knitting needles and yarn and contentedly knits a growing striped miniature scarf.
    /// </summary>
    public sealed class KnittingHabit : IAmbientHabit
    {
        public string Id => "Knitting";
        public double DurationSeconds => 5.4;

        private static readonly (Color Primary, Color Stripe)[] YarnPalettes =
        {
            (Color.FromRgb(196, 44, 58), Color.FromRgb(245, 224, 172)),
            (Color.FromRgb(32, 138, 134), Color.FromRgb(242, 186, 52)),
            (Color.FromRgb(126, 72, 168), Color.FromRgb(235, 198, 246)),
            (Color.FromRgb(42, 124, 62), Color.FromRgb(236, 206, 98))
        };

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Pen NeedlePen;
        private static readonly SolidColorBrush KnobBrush;
        private static readonly Pen OutlinePen;

        private Color _yarnPrimary = YarnPalettes[0].Primary;
        private Color _yarnStripe = YarnPalettes[0].Stripe;
        private double _elapsed;
        private double _alpha;
        private double _knitProgress;

        static KnittingHabit()
        {
            SolidColorBrush wood = new SolidColorBrush(Color.FromRgb(186, 132, 74));
            wood.Freeze();
            NeedlePen = new Pen(wood, 2.6)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            NeedlePen.Freeze();

            KnobBrush = new SolidColorBrush(Color.FromRgb(118, 72, 34));
            KnobBrush.Freeze();

            SolidColorBrush dark = new SolidColorBrush(Color.FromRgb(42, 28, 18));
            dark.Freeze();
            OutlinePen = new Pen(dark, 1.0);
            OutlinePen.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            var chosen = YarnPalettes[rng.Next(YarnPalettes.Length)];
            _yarnPrimary = chosen.Primary;
            _yarnStripe = chosen.Stripe;
            _elapsed = 0.0;
            _alpha = 0.0;
            _knitProgress = 0.0;
            canvas.AmbientForegroundDrawer = DrawKnittingRig;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            double enter = SmoothStep(elapsedSeconds / 0.45);
            double exit = elapsedSeconds > 4.75 ? 1.0 - SmoothStep((elapsedSeconds - 4.75) / 0.65) : 1.0;
            _alpha = enter * exit;

            if (elapsedSeconds > 0.45 && elapsedSeconds < 4.50)
            {
                _knitProgress = Math.Min(1.0, (elapsedSeconds - 0.45) / 3.85);
            }

            // Cozy rhythmic knitting click-clack motion
            double stitchWave = Math.Sin(elapsedSeconds * 10.5);
            Point knitHand = new Point(116.0 + stitchWave * 5.0, 122.0 + Math.Cos(elapsedSeconds * 10.5) * 3.5);
            canvas.OverrideArmTipPoint = _alpha > 0.04 ? Lerp(RestArmTip, knitHand, _alpha) : (Point?)null;

            // Focused cozy downward gaze at his growing scarf
            canvas.OverrideLeftPupil = new Vector(2.4 * _alpha, 5.4 * _alpha);
            canvas.OverrideRightPupil = new Vector(-1.2 * _alpha, 5.2 * _alpha);
            canvas.AmbientSquintAmount = 0.24 * _alpha;
            canvas.OverrideLeftBrowLift = 0.8 * _alpha;
            canvas.OverrideRightBrowLift = 0.8 * _alpha;
            canvas.AmbientTiltOffsetDeg = (Math.Sin(elapsedSeconds * 5.25) * 3.2 - 2.0) * _alpha;
        }

        public void Stop(ClippyCanvas canvas)
        {
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = null;
        }

        private void DrawKnittingRig(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02)
            {
                return;
            }

            SolidColorBrush primaryBrush = new SolidColorBrush(_yarnPrimary);
            primaryBrush.Freeze();
            SolidColorBrush stripeBrush = new SolidColorBrush(_yarnStripe);
            stripeBrush.Freeze();
            Pen yarnThreadPen = new Pen(primaryBrush, 1.8)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            yarnThreadPen.Freeze();
            Pen yarnRibPen = new Pen(new SolidColorBrush(Color.FromArgb(85, 25, 16, 12)), 1.0);
            yarnRibPen.Freeze();

            dc.PushOpacity(_alpha);

            // 1. Cozy yarn ball sitting beside Clippy's lower-right wire
            Point ballCenter = new Point(144.0, 166.0);
            double ballScale = 1.0 - _knitProgress * 0.22; // ball shrinks subtly as the scarf grows!
            double ballR = 13.5 * ballScale;
            dc.DrawEllipse(primaryBrush, OutlinePen, ballCenter, ballR, ballR * 0.92);

            // Yarn wrap arcs across the ball
            for (int w = -1; w <= 1; w++)
            {
                StreamGeometry wrap = new StreamGeometry();
                using (StreamGeometryContext ctx = wrap.Open())
                {
                    ctx.BeginFigure(new Point(ballCenter.X - ballR * 0.78, ballCenter.Y + w * 4.0), isFilled: false, isClosed: false);
                    ctx.QuadraticBezierTo(
                        new Point(ballCenter.X, ballCenter.Y + w * 4.0 - 4.5),
                        new Point(ballCenter.X + ballR * 0.78, ballCenter.Y + w * 4.0 + 1.5),
                        isStroked: true,
                        isSmoothJoin: true);
                }
                wrap.Freeze();
                dc.DrawGeometry(null, yarnRibPen, wrap);
            }

            // 2. Trailing yarn strand feeding up to the needles
            double clack = Math.Sin(_elapsed * 10.5);
            Point stitchCenter = new Point(98.0, 125.0);
            StreamGeometry feed = new StreamGeometry();
            using (StreamGeometryContext ctx = feed.Open())
            {
                ctx.BeginFigure(new Point(ballCenter.X - ballR * 0.5, ballCenter.Y - ballR * 0.5), isFilled: false, isClosed: false);
                ctx.QuadraticBezierTo(
                    new Point(126.0, 152.0 + clack * 4.0),
                    new Point(stitchCenter.X + 12.0, stitchCenter.Y + 4.0),
                    isStroked: true,
                    isSmoothJoin: true);
            }
            feed.Freeze();
            dc.DrawGeometry(null, yarnThreadPen, feed);

            // 3. Growing miniature striped knitted scarf draping downward from the needles!
            double scarfLen = 10.0 + _knitProgress * 46.0;
            double scarfSway = Math.Sin(_elapsed * 4.2) * 3.0;
            int rows = Math.Max(2, (int)(scarfLen / 5.5));
            double rowH = scarfLen / rows;
            for (int r = 0; r < rows; r++)
            {
                double yTop = stitchCenter.Y + 2.0 + r * rowH;
                double rowDrift = (r / (double)rows) * scarfSway;
                Brush rowBrush = (r % 3 == 1) ? stripeBrush : primaryBrush;
                dc.DrawRoundedRectangle(rowBrush, yarnRibPen, new Rect(stitchCenter.X - 13.0 + rowDrift, yTop, 26.0, rowH + 0.8), 2.0, 2.0);
            }

            // Cute yarn tassels at the bottom hem of the scarf
            double bottomY = stitchCenter.Y + 2.0 + scarfLen;
            for (int t = 0; t < 4; t++)
            {
                double tx = stitchCenter.X - 10.0 + t * 6.6 + scarfSway;
                dc.DrawLine(yarnThreadPen, new Point(tx, bottomY), new Point(tx + Math.Sin(_elapsed * 5.0 + t) * 1.5, bottomY + 6.5));
            }

            // 4. Two crossed wooden knitting needles clicking back and forth!
            double angleOffset = clack * 8.5;

            // Left needle
            dc.PushTransform(new RotateTransform(-26.0 + angleOffset, stitchCenter.X, stitchCenter.Y));
            dc.DrawLine(NeedlePen, new Point(stitchCenter.X - 28.0, stitchCenter.Y + 6.0), new Point(stitchCenter.X + 18.0, stitchCenter.Y - 4.0));
            dc.DrawEllipse(KnobBrush, OutlinePen, new Point(stitchCenter.X - 29.0, stitchCenter.Y + 6.2), 3.4, 3.4);
            dc.Pop();

            // Right needle
            dc.PushTransform(new RotateTransform(26.0 - angleOffset, stitchCenter.X, stitchCenter.Y));
            dc.DrawLine(NeedlePen, new Point(stitchCenter.X + 28.0, stitchCenter.Y + 6.0), new Point(stitchCenter.X - 18.0, stitchCenter.Y - 4.0));
            dc.DrawEllipse(KnobBrush, OutlinePen, new Point(stitchCenter.X + 29.0, stitchCenter.Y + 6.2), 3.4, 3.4);
            dc.Pop();

            dc.Pop();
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
