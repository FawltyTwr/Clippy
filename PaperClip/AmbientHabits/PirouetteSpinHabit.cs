using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Rapid 3D-scaled pirouette spin with randomized spin count (2, 3, or 5-spin tornado!),
    /// clockwise/counter-clockwise direction, and colorful orbiting cartoon dizzy stars.
    /// </summary>
    public sealed class PirouetteSpinHabit : IAmbientHabit
    {
        private static readonly Color[] StarColors =
        {
            Color.FromRgb(255, 224, 68),
            Color.FromRgb(108, 224, 255),
            Color.FromRgb(255, 134, 206),
            Color.FromRgb(148, 246, 118)
        };

        public string Id => "PirouetteSpin";
        public double DurationSeconds => 3.7;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point SpinArmTip = new Point(146.0, 94.0);
        private static readonly Pen SwooshPen;
        private static readonly Pen StarOutlinePen;

        private int _spinCount = 3;
        private double _spinDir = 1.0;
        private SolidColorBrush _starBrush = null!;
        private double _spinPhase;
        private double _dizzyProgress;

        static PirouetteSpinHabit()
        {
            SolidColorBrush swooshBrush = new SolidColorBrush(Color.FromArgb(140, 128, 162, 215));
            swooshBrush.Freeze();
            SwooshPen = new Pen(swooshBrush, 2.1) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            SwooshPen.Freeze();

            SolidColorBrush outlineBrush = new SolidColorBrush(Color.FromRgb(126, 94, 24));
            outlineBrush.Freeze();
            StarOutlinePen = new Pen(outlineBrush, 1.0);
            StarOutlinePen.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            int[] counts = { 2, 3, 3, 5 };
            _spinCount = counts[rng.Next(counts.Length)];
            _spinDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _starBrush = new SolidColorBrush(StarColors[rng.Next(StarColors.Length)]);
            _starBrush.Freeze();

            _spinPhase = 0.0;
            _dizzyProgress = 0.0;
            canvas.AmbientWorldForegroundDrawer = DrawSpinAndDizzyEffects;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            if (elapsedSeconds < 0.35)
            {
                double p = SmoothStep(elapsedSeconds / 0.35);
                canvas.AmbientTiltOffsetDeg = -11.0 * _spinDir * p;
                canvas.AmbientVerticalScale = 1.0 - 0.06 * p;
                canvas.AmbientOffsetY = 4.0 * p;
                canvas.OverrideArmTipPoint = Lerp(RestArmTip, SpinArmTip, p);
                _spinPhase = 0.0;
                _dizzyProgress = 0.0;
            }
            else if (elapsedSeconds < 2.25)
            {
                double p = (elapsedSeconds - 0.35) / 1.90;
                double eased = SmoothStep(p);
                double angle = eased * Math.PI * 2.0 * _spinCount * _spinDir;

                _spinPhase = p;
                _dizzyProgress = 0.0;

                canvas.AmbientHorizontalScale = Math.Cos(angle);
                canvas.AmbientVerticalScale = 1.0 + Math.Sin(p * Math.PI) * 0.07;
                canvas.AmbientOffsetY = -9.0 * Math.Sin(p * Math.PI);
                canvas.AmbientTiltOffsetDeg = Math.Sin(angle) * 5.0;
                canvas.OverrideArmTipPoint = SpinArmTip;
                canvas.OverrideLeftBrowLift = -5.5;
                canvas.OverrideRightBrowLift = -5.5;
            }
            else
            {
                double local = elapsedSeconds - 2.25;
                double p = Math.Min(1.0, local / 1.45);
                double decay = 1.0 - SmoothStep(p);
                double dizzyAmp = _spinCount >= 5 ? 1.35 : 1.0;

                _spinPhase = 0.0;
                _dizzyProgress = p;

                canvas.AmbientHorizontalScale = 1.0;
                canvas.AmbientVerticalScale = 1.0;
                canvas.AmbientOffsetY = 0.0;
                canvas.AmbientTiltOffsetDeg = Math.Sin(local * 11.0) * 11.0 * dizzyAmp * decay;
                canvas.OverrideArmTipPoint = local < 0.30
                    ? Lerp(SpinArmTip, RestArmTip, SmoothStep(local / 0.30))
                    : (Point?)null;

                double swirl = local * 10.5 * _spinDir;
                canvas.OverrideLeftPupil = new Vector(Math.Cos(swirl) * 5.5 * decay, Math.Sin(swirl) * 5.5 * decay);
                canvas.OverrideRightPupil = new Vector(Math.Cos(-swirl + 1.2) * 5.5 * decay, Math.Sin(-swirl + 1.2) * 5.5 * decay);
                canvas.OverrideLeftBrowLift = (-6.0 + Math.Sin(swirl) * 3.0) * decay;
                canvas.OverrideRightBrowLift = (2.5 - Math.Sin(swirl) * 3.0) * decay;
                canvas.OverrideLeftBrowTilt = -12.0 * decay;
                canvas.OverrideRightBrowTilt = 14.0 * decay;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _spinPhase = 0.0;
            _dizzyProgress = 0.0;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawSpinAndDizzyEffects(DrawingContext dc)
        {
            if (_spinPhase > 0.05 && _spinPhase < 0.95)
            {
                double alpha = Math.Sin(_spinPhase * Math.PI);
                dc.PushOpacity(alpha * 0.75);
                double sweep = _spinPhase * 24.0 * _spinDir;
                for (int i = 0; i < 3; i++)
                {
                    double y = 72.0 + i * 44.0;
                    double rx = 44.0 + (i == 1 ? 8.0 : 0.0);
                    double startX = 94.0 + Math.Cos(sweep + i * 2.1) * rx;
                    double endX = 94.0 + Math.Cos(sweep + i * 2.1 + 1.35) * rx;
                    double midY = y + 8.0;

                    StreamGeometry arc = new StreamGeometry();
                    using (StreamGeometryContext ctx = arc.Open())
                    {
                        ctx.BeginFigure(new Point(startX, y), isFilled: false, isClosed: false);
                        ctx.QuadraticBezierTo(new Point((startX + endX) * 0.5, midY), new Point(endX, y + 1.5), isStroked: true, isSmoothJoin: true);
                    }
                    arc.Freeze();
                    dc.DrawGeometry(null, SwooshPen, arc);
                }
                dc.Pop();
            }

            if (_dizzyProgress > 0.0 && _dizzyProgress < 0.98 && _starBrush != null)
            {
                double fade = _dizzyProgress < 0.7 ? 1.0 : Math.Max(0.0, 1.0 - (_dizzyProgress - 0.7) / 0.28);
                dc.PushOpacity(fade);

                double baseAngle = _dizzyProgress * Math.PI * 5.0 * _spinDir;
                int starCount = _spinCount >= 5 ? 4 : 3;
                for (int i = 0; i < starCount; i++)
                {
                    double a = baseAngle + i * (Math.PI * 2.0 / starCount);
                    double sx = 88.0 + Math.Cos(a) * 30.0;
                    double sy = 24.0 + Math.Sin(a) * 8.5;
                    double scale = 0.75 + 0.30 * (Math.Sin(a) * 0.5 + 0.5);
                    DrawMiniStar(dc, new Point(sx, sy), 5.2 * scale);
                }

                dc.Pop();
            }
        }

        private void DrawMiniStar(DrawingContext dc, Point center, double outerRadius)
        {
            double innerRadius = outerRadius * 0.45;
            StreamGeometry star = new StreamGeometry();
            using (StreamGeometryContext ctx = star.Open())
            {
                for (int i = 0; i < 10; i++)
                {
                    double r = (i % 2 == 0) ? outerRadius : innerRadius;
                    double a = -Math.PI * 0.5 + i * (Math.PI / 5.0);
                    Point pt = new Point(center.X + Math.Cos(a) * r, center.Y + Math.Sin(a) * r);
                    if (i == 0) ctx.BeginFigure(pt, isFilled: true, isClosed: true);
                    else ctx.LineTo(pt, isStroked: true, isSmoothJoin: true);
                }
            }
            star.Freeze();
            dc.DrawGeometry(_starBrush, StarOutlinePen, star);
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
