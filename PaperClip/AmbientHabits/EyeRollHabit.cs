using System;
using System.Windows;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Huge, slow, exasperated 360-degree eye-roll with judgmental eyebrows.
    /// </summary>
    public sealed class EyeRollHabit : IAmbientHabit
    {
        public string Id => "EyeRoll";
        public double DurationSeconds => 3.2;

        private int _direction = 1;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _direction = rng.Next(2) == 0 ? 1 : -1;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            if (elapsedSeconds < 0.45)
            {
                // Wind-up: slide eyes sharply to the side with an unimpressed brow
                double p = SmoothStep(elapsedSeconds / 0.45);
                canvas.OverrideLeftPupil = new Vector(-6.2 * _direction * p, 0.5 * p);
                canvas.OverrideRightPupil = new Vector(-6.2 * _direction * p, 0.5 * p);
                canvas.OverrideLeftBrowLift = -2.5 * p;
                canvas.OverrideRightBrowLift = 1.5 * p;
                canvas.OverrideLeftBrowTilt = -6.0 * p;
                canvas.OverrideRightBrowTilt = 8.0 * p;
                canvas.AmbientTiltOffsetDeg = -5.5 * _direction * p;
                canvas.AmbientSquintAmount = 0.22 * p;
            }
            else if (elapsedSeconds < 2.15)
            {
                // Huge, slow, dramatic 360-degree upward pupil roll
                double p = SmoothStep((elapsedSeconds - 0.45) / 1.70);
                double angle = Math.PI + _direction * (p * Math.PI * 2.0);
                double px = Math.Cos(angle) * 6.6;
                double py = Math.Sin(angle) * 6.5;

                canvas.OverrideLeftPupil = new Vector(px, py);
                canvas.OverrideRightPupil = new Vector(px, py);

                // Eyebrows arch dramatically upward when pupils sweep across the top
                double topEmphasis = Math.Max(0.0, -Math.Sin(angle));
                canvas.OverrideLeftBrowLift = -2.5 - topEmphasis * 6.5;
                canvas.OverrideRightBrowLift = 1.0 - topEmphasis * 7.5;
                canvas.OverrideLeftBrowTilt = -6.0 - topEmphasis * 6.0;
                canvas.OverrideRightBrowTilt = 8.0 + topEmphasis * 6.0;

                canvas.AmbientTiltOffsetDeg = -5.5 * _direction + Math.Sin(p * Math.PI) * 10.5 * _direction;
                canvas.AmbientSquintAmount = 0.22 + (1.0 - topEmphasis) * 0.16;
            }
            else
            {
                // Exasperated side-eye sigh, then ease cleanly back to neutral
                double p = SmoothStep((elapsedSeconds - 2.15) / 1.05);
                double hold = 1.0 - p;
                canvas.OverrideLeftPupil = new Vector(-6.2 * _direction * hold, 0.5 * hold);
                canvas.OverrideRightPupil = new Vector(-6.2 * _direction * hold, 0.5 * hold);
                canvas.OverrideLeftBrowLift = 1.8 * hold;
                canvas.OverrideRightBrowLift = 1.8 * hold;
                canvas.OverrideLeftBrowTilt = 4.0 * hold;
                canvas.OverrideRightBrowTilt = -4.0 * hold;
                canvas.AmbientTiltOffsetDeg = -5.0 * _direction * hold;
                canvas.AmbientSquintAmount = 0.34 * hold;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
        }

        private static double SmoothStep(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
