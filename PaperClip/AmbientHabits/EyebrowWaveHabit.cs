using System;
using System.Windows;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Obnoxiously ripples and waggles eyebrows in randomized routines: classic caterpillar wave,
    /// alternating "People's Eyebrow" hold (left or right), or hyper-speed jitter waggle.
    /// </summary>
    public sealed class EyebrowWaveHabit : IAmbientHabit
    {
        public string Id => "EyebrowWave";
        public double DurationSeconds => 3.8;

        private int _routine;
        private double _sideFlip = 1.0;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _routine = rng.Next(3);
            _sideFlip = rng.Next(2) == 0 ? 1.0 : -1.0;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            double envelope = 1.0;
            if (elapsedSeconds < 0.25) envelope = SmoothStep(elapsedSeconds / 0.25);
            else if (elapsedSeconds > 3.35) envelope = 1.0 - SmoothStep((elapsedSeconds - 3.35) / 0.45);

            double leftLift, rightLift, leftTilt, rightTilt;

            if (_routine == 0)
            {
                if (elapsedSeconds < 1.35)
                {
                    double w = Math.Sin(elapsedSeconds * 11.5);
                    leftLift = -4.5 + w * 6.0;
                    rightLift = -4.5 + w * 6.0;
                    leftTilt = w * 10.0;
                    rightTilt = -w * 10.0;
                }
                else if (elapsedSeconds < 2.85)
                {
                    double t = elapsedSeconds - 1.35;
                    leftLift = -3.5 + Math.Sin(t * 21.0) * 7.5;
                    rightLift = -3.5 + Math.Sin(t * 21.0 - 1.45 * _sideFlip) * 7.5;
                    leftTilt = Math.Cos(t * 21.0) * 20.0;
                    rightTilt = Math.Cos(t * 21.0 - 1.45 * _sideFlip) * 20.0;
                }
                else
                {
                    leftLift = _sideFlip > 0 ? -9.5 : 3.0;
                    leftTilt = _sideFlip > 0 ? -14.0 : 10.0;
                    rightLift = _sideFlip > 0 ? 3.0 : -9.5;
                    rightTilt = _sideFlip > 0 ? 10.0 : -14.0;
                }
            }
            else if (_routine == 1)
            {
                // Alternating left/right smug single-brow pops!
                bool leftUp = ((int)(elapsedSeconds * 2.2) % 2 == 0) == (_sideFlip > 0);
                leftLift = leftUp ? -9.5 : 2.8;
                rightLift = leftUp ? 2.8 : -9.5;
                leftTilt = leftUp ? -14.0 : 12.0;
                rightTilt = leftUp ? 12.0 : -14.0;
            }
            else
            {
                // Non-stop hypnotic rapid caterpillar wave!
                leftLift = -4.0 + Math.Sin(elapsedSeconds * 24.0) * 7.5;
                rightLift = -4.0 + Math.Sin(elapsedSeconds * 24.0 + Math.PI * 0.65 * _sideFlip) * 7.5;
                leftTilt = Math.Cos(elapsedSeconds * 24.0) * 22.0;
                rightTilt = Math.Cos(elapsedSeconds * 24.0 + Math.PI * 0.65 * _sideFlip) * 22.0;
            }

            canvas.OverrideLeftBrowLift = leftLift * envelope;
            canvas.OverrideRightBrowLift = rightLift * envelope;
            canvas.OverrideLeftBrowTilt = leftTilt * envelope;
            canvas.OverrideRightBrowTilt = rightTilt * envelope;

            canvas.OverrideLeftPupil = new Vector(0.0, 0.5 * envelope);
            canvas.OverrideRightPupil = new Vector(0.0, 0.5 * envelope);
            canvas.AmbientSquintAmount = 0.14 * envelope;
            canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 3.8) * 4.5 * _sideFlip * envelope;
        }

        public void Stop(ClippyCanvas canvas) { }

        private static double SmoothStep(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
