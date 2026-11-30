using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Huddles tight and vibrates dramatically with cartoon cold-shiver lines around his wire.
    /// </summary>
    public sealed class ColdShiverHabit : IAmbientHabit
    {
        public string Id => "ColdShiver";
        public double DurationSeconds => 3.5;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point HuddledArmTip = new Point(92.0, 126.0);

        private static readonly Pen ShiverLinePen;
        private static readonly SolidColorBrush FrostBreathBrush;

        private double _intensity;
        private double _elapsed;
        private double _burstFreq = 3.4;
        private double _shakeScale = 1.0;
        private double _puffSize = 1.0;

        static ColdShiverHabit()
        {
            SolidColorBrush iceBrush = new SolidColorBrush(Color.FromArgb(185, 118, 198, 245));
            iceBrush.Freeze();
            ShiverLinePen = new Pen(iceBrush, 2.0)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            ShiverLinePen.Freeze();

            FrostBreathBrush = new SolidColorBrush(Color.FromArgb(95, 205, 238, 255));
            FrostBreathBrush.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _intensity = 0.0;
            _elapsed = 0.0;
            _burstFreq = 2.6 + rng.NextDouble() * 2.4;
            _shakeScale = 0.85 + rng.NextDouble() * 0.48;
            _puffSize = 0.85 + rng.NextDouble() * 0.65;
            canvas.AmbientWorldForegroundDrawer = DrawShiverLines;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            double envelope;
            if (elapsedSeconds < 0.35)
            {
                envelope = SmoothStep(elapsedSeconds / 0.35);
            }
            else if (elapsedSeconds > 2.95)
            {
                envelope = 1.0 - SmoothStep((elapsedSeconds - 2.95) / 0.55);
            }
            else
            {
                envelope = 1.0;
            }

            double burst = 0.55 + 0.45 * Math.Abs(Math.Sin(elapsedSeconds * _burstFreq));
            _intensity = envelope * burst;

            double shakeX = Math.Sin(elapsedSeconds * 62.0) * 3.8 * _shakeScale * _intensity;
            double shakeY = Math.Cos(elapsedSeconds * 54.0) * 1.4 * _shakeScale * _intensity;

            canvas.AmbientHorizontalScale = 1.0 - 0.10 * envelope;
            canvas.AmbientVerticalScale = 1.0 - 0.06 * envelope;
            canvas.AmbientOffsetX = shakeX;
            canvas.AmbientOffsetY = 5.0 * envelope + shakeY;
            canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 48.0) * 2.8 * _intensity;

            canvas.AmbientSquintAmount = 0.52 * envelope;
            canvas.OverrideLeftPupil = new Vector(Math.Sin(elapsedSeconds * 42.0) * 1.2 * _intensity, 1.5 * envelope);
            canvas.OverrideRightPupil = new Vector(Math.Sin(elapsedSeconds * 42.0) * 1.2 * _intensity, 1.5 * envelope);
            canvas.OverrideLeftBrowLift = -2.5 * envelope;
            canvas.OverrideRightBrowLift = -2.5 * envelope;
            canvas.OverrideLeftBrowTilt = -16.0 * envelope;
            canvas.OverrideRightBrowTilt = 16.0 * envelope;

            canvas.OverrideArmTipPoint = envelope > 0.02
                ? Lerp(RestArmTip, HuddledArmTip, envelope)
                : (Point?)null;
        }

        public void Stop(ClippyCanvas canvas)
        {
            _intensity = 0.0;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawShiverLines(DrawingContext dc)
        {
            if (_intensity < 0.15)
            {
                return;
            }

            dc.PushOpacity(Math.Min(1.0, _intensity * 0.95));

            double jitter = Math.Sin(_elapsed * 50.0) * 2.0;

            // Left-side curved vibration arcs
            DrawVibrationArc(dc, new Point(42.0 + jitter, 66.0), new Point(36.0 + jitter, 86.0), new Point(43.0 + jitter, 106.0));
            DrawVibrationArc(dc, new Point(34.0 - jitter, 72.0), new Point(28.0 - jitter, 88.0), new Point(35.0 - jitter, 102.0));

            // Right-side curved vibration arcs
            DrawVibrationArc(dc, new Point(144.0 - jitter, 70.0), new Point(150.0 - jitter, 90.0), new Point(143.0 - jitter, 110.0));
            DrawVibrationArc(dc, new Point(152.0 + jitter, 76.0), new Point(158.0 + jitter, 92.0), new Point(151.0 + jitter, 106.0));

            // Subtle cold breath puff drifting out midway through the shiver
            double puffCycle = (_elapsed % 1.45) / 1.45;
            if (_elapsed > 0.45 && _elapsed < 2.95)
            {
                double puffAlpha = Math.Sin(puffCycle * Math.PI) * 0.75;
                dc.PushOpacity(puffAlpha);
                double px = 114.0 + puffCycle * 22.0;
                double py = 104.0 - puffCycle * 10.0;
                double r = (3.5 + puffCycle * 7.5) * _puffSize;
                dc.DrawEllipse(FrostBreathBrush, null, new Point(px, py), r, r * 0.72);
                dc.DrawEllipse(FrostBreathBrush, null, new Point(px + 5.0, py - 3.0), r * 0.7, r * 0.55);
                dc.Pop();
            }

            dc.Pop();
        }

        private static void DrawVibrationArc(DrawingContext dc, Point p0, Point ctrl, Point p1)
        {
            StreamGeometry geom = new StreamGeometry();
            using (StreamGeometryContext ctx = geom.Open())
            {
                ctx.BeginFigure(p0, isFilled: false, isClosed: false);
                ctx.QuadraticBezierTo(ctrl, p1, isStroked: true, isSmoothJoin: true);
            }
            geom.Freeze();
            dc.DrawGeometry(null, ShiverLinePen, geom);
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
