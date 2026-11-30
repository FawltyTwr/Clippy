using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Shifty glance left and right, sneaky wire-tip "nose-pick" between the eyes,
    /// flicks a tiny speck away, then stares upward pretending to be completely innocent.
    /// </summary>
    public sealed class NosePickFlickHabit : IAmbientHabit
    {
        public string Id => "NosePickFlick";
        public double DurationSeconds => 4.9;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point NoseSpot = new Point(88.0, 84.0);
        private static readonly Point FlickWindup = new Point(118.0, 86.0);
        private static readonly Point FlickRelease = new Point(150.0, 72.0);

        private static readonly SolidColorBrush SpeckBrush;
        private static readonly Pen FlickLinePen;

        private double _flickProgress = -1.0;
        private double _glanceOrder = 1.0;
        private double _flickLift = 36.0;
        private double _flickSpeedX = 52.0;

        static NosePickFlickHabit()
        {
            SpeckBrush = new SolidColorBrush(Color.FromRgb(146, 178, 102));
            SpeckBrush.Freeze();

            SolidColorBrush lineBrush = new SolidColorBrush(Color.FromArgb(190, 92, 102, 118));
            lineBrush.Freeze();
            FlickLinePen = new Pen(lineBrush, 1.5)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            FlickLinePen.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _flickProgress = -1.0;
            _glanceOrder = rng.Next(2) == 0 ? 1.0 : -1.0;
            _flickLift = 24.0 + rng.NextDouble() * 34.0;
            _flickSpeedX = 40.0 + rng.NextDouble() * 32.0;
            canvas.AmbientWorldForegroundDrawer = DrawFlickedSpeck;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            if (elapsedSeconds < 0.60)
            {
                double p = SmoothStep(elapsedSeconds / 0.30);
                canvas.OverrideLeftPupil = new Vector(-6.5 * _glanceOrder * p, 0.5);
                canvas.OverrideRightPupil = new Vector(-6.5 * _glanceOrder * p, 0.5);
                canvas.AmbientTiltOffsetDeg = -5.0 * _glanceOrder * p;
                canvas.OverrideLeftBrowLift = -2.0 * p;
                canvas.OverrideRightBrowLift = 1.0 * p;
            }
            else if (elapsedSeconds < 1.25)
            {
                double p = SmoothStep((elapsedSeconds - 0.60) / 0.30);
                double lookX = (-6.5 + 13.0 * p) * _glanceOrder;
                canvas.OverrideLeftPupil = new Vector(lookX, 0.5);
                canvas.OverrideRightPupil = new Vector(lookX, 0.5);
                canvas.AmbientTiltOffsetDeg = (-5.0 + 10.0 * p) * _glanceOrder;
                canvas.OverrideLeftBrowLift = 1.0 * p;
                canvas.OverrideRightBrowLift = -2.0 * p;
            }
            else if (elapsedSeconds < 2.75)
            {
                // Wire tip sneaks up between eyes and enthusiastically digs/wiggles
                double local = elapsedSeconds - 1.25;
                double reach = SmoothStep(local / 0.35);
                double wiggle = local > 0.35 ? Math.Sin((local - 0.35) * 18.0) : 0.0;
                double wiggleY = local > 0.35 ? Math.Cos((local - 0.35) * 14.0) : 0.0;

                Point tip = Lerp(RestArmTip, NoseSpot, reach);
                tip = new Point(tip.X + wiggle * 3.0, tip.Y + wiggleY * 3.2);
                canvas.OverrideArmTipPoint = tip;

                // Cross-eyed concentration staring at the wire tip
                canvas.OverrideLeftPupil = new Vector(5.2 * reach, 3.6 * reach);
                canvas.OverrideRightPupil = new Vector(-5.2 * reach, 2.8 * reach);
                canvas.AmbientSquintAmount = 0.32 * reach;
                canvas.OverrideLeftBrowLift = 1.8 * reach;
                canvas.OverrideRightBrowLift = 1.8 * reach;
                canvas.OverrideLeftBrowTilt = 10.0 * reach;
                canvas.OverrideRightBrowTilt = -10.0 * reach;
                canvas.AmbientTiltOffsetDeg = 5.0 * (1.0 - reach) + wiggle * 2.2;
            }
            else if (elapsedSeconds < 3.45)
            {
                // Pull back and FLICK!
                double local = elapsedSeconds - 2.75;
                if (local < 0.18)
                {
                    double p = SmoothStep(local / 0.18);
                    canvas.OverrideArmTipPoint = Lerp(NoseSpot, FlickWindup, p);
                    canvas.OverrideLeftPupil = new Vector(4.0, 2.0);
                    canvas.OverrideRightPupil = new Vector(3.0, 2.0);
                    canvas.AmbientTiltOffsetDeg = -4.0 * p;
                }
                else
                {
                    double p = Math.Min(1.0, (local - 0.18) / 0.14);
                    canvas.OverrideArmTipPoint = Lerp(FlickWindup, FlickRelease, SmoothStep(p));
                    _flickProgress = (local - 0.18) / 0.65;

                    // Pupils follow the flying speck off to the right
                    canvas.OverrideLeftPupil = new Vector(6.5, -1.5);
                    canvas.OverrideRightPupil = new Vector(6.5, -1.5);
                    canvas.AmbientSquintAmount = 0.0;
                    canvas.OverrideLeftBrowLift = -4.0;
                    canvas.OverrideRightBrowLift = -4.0;
                    canvas.OverrideLeftBrowTilt = 0.0;
                    canvas.OverrideRightBrowTilt = 0.0;
                    canvas.AmbientTiltOffsetDeg = 6.0 * Math.Min(1.0, p);
                }
            }
            else
            {
                // Act 100% innocent — arm returns smoothly, eyes gaze serenely up at the ceiling
                double local = elapsedSeconds - 3.45;
                double armBack = SmoothStep(local / 0.35);
                double fadeOut = local > 1.0 ? SmoothStep((local - 1.0) / 0.45) : 0.0;
                double keep = 1.0 - fadeOut;

                _flickProgress = Math.Min(1.5, _flickProgress + dt * 1.4);
                canvas.OverrideArmTipPoint = armBack < 0.98
                    ? Lerp(FlickRelease, RestArmTip, armBack)
                    : (Point?)null;

                double whistleSway = Math.Sin(local * 4.5) * 3.0 * keep;
                canvas.OverrideLeftPupil = new Vector(Math.Sin(local * 2.5) * 1.8 * keep, -5.8 * keep);
                canvas.OverrideRightPupil = new Vector(Math.Sin(local * 2.5) * 1.8 * keep, -5.8 * keep);
                canvas.OverrideLeftBrowLift = -5.5 * keep;
                canvas.OverrideRightBrowLift = -5.5 * keep;
                canvas.OverrideLeftBrowTilt = -6.0 * keep;
                canvas.OverrideRightBrowTilt = 6.0 * keep;
                canvas.AmbientTiltOffsetDeg = (6.0 * (1.0 - armBack)) + whistleSway;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _flickProgress = -1.0;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawFlickedSpeck(DrawingContext dc)
        {
            if (_flickProgress < 0.0 || _flickProgress > 1.15)
            {
                return;
            }

            double t = _flickProgress;
            // Launch from FlickRelease (150, 72) in a snappy parabolic arc off to the right
            double x = 152.0 + t * _flickSpeedX;
            double y = 70.0 - t * _flickLift + t * t * 76.0;
            double alpha = t < 0.8 ? 1.0 : Math.Max(0.0, 1.0 - (t - 0.8) / 0.35);

            if (alpha <= 0.02)
            {
                return;
            }

            dc.PushOpacity(alpha);

            // Crisp cartoon snap/flick motion lines near the finger tip at launch
            if (t < 0.30)
            {
                dc.DrawLine(FlickLinePen, new Point(144.0, 62.0), new Point(153.0, 56.0));
                dc.DrawLine(FlickLinePen, new Point(149.0, 71.0), new Point(159.0, 69.0));
                dc.DrawLine(FlickLinePen, new Point(145.0, 80.0), new Point(154.0, 83.0));
            }

            // Tiny flying green-gray speck
            dc.DrawEllipse(SpeckBrush, null, new Point(x, y), 2.7, 2.3);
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
