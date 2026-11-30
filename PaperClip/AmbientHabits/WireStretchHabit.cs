using System;
using System.Windows;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Big, dramatic vertical wire stretch & arch with blissful squinted eyes, followed by a springy snap-back.
    /// </summary>
    public sealed class WireStretchHabit : IAmbientHabit
    {
        public string Id => "WireStretch";
        public double DurationSeconds => 3.5;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point StretchedArmTip = new Point(140.0, 58.0);
        private double _archDir = 1.0;
        private double _stretchHeight = 0.39;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _archDir = rng.Next(3) - 1; // -1 = arch left, 0 = skyscraper straight up, +1 = banana-curve right
            _stretchHeight = 0.32 + rng.NextDouble() * 0.18;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            if (elapsedSeconds < 0.45)
            {
                double p = SmoothStep(elapsedSeconds / 0.45);
                canvas.AmbientVerticalScale = 1.0 - 0.12 * p;
                canvas.AmbientHorizontalScale = 1.0 + 0.09 * p;
                canvas.AmbientOffsetY = 6.0 * p;
                canvas.AmbientTiltOffsetDeg = -3.0 * _archDir * p;
                canvas.AmbientSquintAmount = 0.25 * p;
            }
            else if (elapsedSeconds < 1.85)
            {
                double p = SmoothStep((elapsedSeconds - 0.45) / 1.40);
                canvas.AmbientVerticalScale = 0.88 + _stretchHeight * p;
                canvas.AmbientHorizontalScale = 1.09 - 0.24 * p;
                canvas.AmbientOffsetY = 6.0 - 18.0 * p;
                canvas.AmbientTiltOffsetDeg = (-3.0 + Math.Sin(p * Math.PI) * -7.5 + p * 8.5) * (_archDir == 0 ? 0.35 : _archDir);
                canvas.AmbientSquintAmount = 0.25 + 0.65 * p;
                canvas.OverrideLeftBrowLift = -7.5 * p;
                canvas.OverrideRightBrowLift = -7.5 * p;
                canvas.OverrideLeftBrowTilt = -10.0 * p;
                canvas.OverrideRightBrowTilt = 10.0 * p;
                canvas.OverrideArmTipPoint = Lerp(RestArmTip, StretchedArmTip, p);
            }
            else if (elapsedSeconds < 2.55)
            {
                // Hold peak stretch with a tiny satisfied tension quiver
                double t = elapsedSeconds - 1.85;
                double quiver = Math.Sin(t * 32.0) * 1.3;
                canvas.AmbientVerticalScale = 1.27 + Math.Sin(t * 18.0) * 0.015;
                canvas.AmbientHorizontalScale = 0.85;
                canvas.AmbientOffsetY = -12.0;
                canvas.AmbientOffsetX = quiver;
                canvas.AmbientTiltOffsetDeg = 3.5 + Math.Sin(t * 8.0) * 3.5;
                canvas.AmbientSquintAmount = 0.90;
                canvas.OverrideLeftBrowLift = -7.5;
                canvas.OverrideRightBrowLift = -7.5;
                canvas.OverrideLeftBrowTilt = -10.0;
                canvas.OverrideRightBrowTilt = 10.0;
                canvas.OverrideArmTipPoint = new Point(StretchedArmTip.X + quiver, StretchedArmTip.Y);
            }
            else
            {
                // Elastic snap-back bounce to relaxed neutral
                double p = (elapsedSeconds - 2.55) / 0.95;
                double clamped = Math.Max(0.0, Math.Min(1.0, p));
                double spring = Math.Exp(-clamped * 5.2) * Math.Cos(clamped * Math.PI * 2.5);
                double fade = 1.0 - SmoothStep(clamped);

                canvas.AmbientVerticalScale = 1.0 + 0.27 * spring;
                canvas.AmbientHorizontalScale = 1.0 - 0.15 * spring;
                canvas.AmbientOffsetY = -12.0 * spring;
                canvas.AmbientOffsetX = 0.0;
                canvas.AmbientTiltOffsetDeg = 3.5 * fade;
                canvas.AmbientSquintAmount = 0.90 * Math.Max(0.0, 1.0 - clamped * 2.2);
                canvas.OverrideLeftBrowLift = -7.5 * fade;
                canvas.OverrideRightBrowLift = -7.5 * fade;
                canvas.OverrideLeftBrowTilt = -10.0 * fade;
                canvas.OverrideRightBrowTilt = 10.0 * fade;
                canvas.OverrideArmTipPoint = clamped < 0.7
                    ? Lerp(StretchedArmTip, RestArmTip, SmoothStep(clamped / 0.7))
                    : (Point?)null;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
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
