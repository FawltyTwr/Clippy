using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Clippy sprouts lush long dramatic cartoon eyelashes and bats them innocently at the user.
    /// </summary>
    public sealed class EyelashesBatHabit : IAmbientHabit
    {
        public string Id => "EyelashesBat";
        public double DurationSeconds => 4.3;

        private static readonly Point BaseLeftEye = new Point(69.0, 74.0);
        private static readonly Point BaseRightEye = new Point(105.0, 81.0);
        private static readonly Pen LashPen;
        private static readonly Pen FlutterArcPen;

        private Pen _lashPen = LashPen;
        private double _lashScale = 1.0;
        private double _coyDir = 1.0;
        private double _growth;
        private double _blinkAmount;
        private double _elapsed;

        static EyelashesBatHabit()
        {
            SolidColorBrush jetBlack = new SolidColorBrush(Color.FromRgb(18, 20, 26));
            jetBlack.Freeze();
            LashPen = new Pen(jetBlack, 2.15)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            LashPen.Freeze();

            SolidColorBrush arc = new SolidColorBrush(Color.FromArgb(140, 96, 108, 128));
            arc.Freeze();
            FlutterArcPen = new Pen(arc, 1.3)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            FlutterArcPen.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            // Classic jet black, extra-long diva black, or retro 80s electric blue/plum mascara!
            int style = rng.Next(4);
            Color c = style == 2 ? Color.FromRgb(28, 76, 178) : (style == 3 ? Color.FromRgb(118, 28, 122) : Color.FromRgb(18, 20, 26));
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            _lashPen = new Pen(b, style == 1 ? 2.55 : 2.15) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            _lashPen.Freeze();

            _lashScale = style == 1 ? 1.32 : (0.92 + rng.NextDouble() * 0.25);
            _coyDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _growth = 0.0;
            _blinkAmount = 0.0;
            _elapsed = 0.0;
            canvas.AmbientForegroundDrawer = DrawCartoonEyelashes;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            if (elapsedSeconds < 0.55)
            {
                _growth = SmoothStep(elapsedSeconds / 0.55);
            }
            else if (elapsedSeconds > 3.70)
            {
                _growth = 1.0 - SmoothStep((elapsedSeconds - 3.70) / 0.60);
            }
            else
            {
                _growth = 1.0;
            }

            // 4 dramatic fluttery innocent eyelash-bats!
            double blink = 0.0;
            double[] batTimes = { 0.85, 1.30, 2.25, 2.70 };
            for (int i = 0; i < batTimes.Length; i++)
            {
                double dtBat = elapsedSeconds - batTimes[i];
                if (dtBat >= 0.0 && dtBat < 0.24)
                {
                    blink = Math.Max(blink, Math.Sin((dtBat / 0.24) * Math.PI));
                }
            }

            _blinkAmount = blink;
            canvas.AmbientSquintAmount = blink * 0.92;

            double coy = _growth;
            double sideShift = (elapsedSeconds < 1.95 ? -1.0 : 1.0) * _coyDir;
            canvas.AmbientTiltOffsetDeg = sideShift * 9.5 * coy;
            canvas.OverrideLeftPupil = new Vector(sideShift * 3.4 * coy, -2.4 * coy);
            canvas.OverrideRightPupil = new Vector(sideShift * 3.4 * coy, -2.4 * coy);
            canvas.OverrideLeftBrowLift = (-5.5 - blink * 2.5) * coy;
            canvas.OverrideRightBrowLift = (-5.5 - blink * 2.5) * coy;
            canvas.OverrideLeftBrowTilt = -6.0 * coy;
            canvas.OverrideRightBrowTilt = 6.0 * coy;
        }

        public void Stop(ClippyCanvas canvas)
        {
            _growth = 0.0;
            _blinkAmount = 0.0;
            canvas.AmbientForegroundDrawer = null;
        }

        private void DrawCartoonEyelashes(DrawingContext dc, Point armTip)
        {
            if (_growth <= 0.02)
            {
                return;
            }

            DrawEyeLashFan(dc, BaseLeftEye, eyeRx: 14.2, eyeRy: 13.8, tiltDeg: -7.0, isRight: false);
            DrawEyeLashFan(dc, BaseRightEye, eyeRx: 14.0, eyeRy: 13.6, tiltDeg: -5.0, isRight: true);
        }

        private void DrawEyeLashFan(DrawingContext dc, Point center, double eyeRx, double eyeRy, double tiltDeg, bool isRight)
        {
            dc.PushTransform(new RotateTransform(tiltDeg, center.X, center.Y));

            double closedFraction = 0.30 + 0.70 * _blinkAmount;
            double lidY = (center.Y - eyeRy) + (2.0 * eyeRy * closedFraction);
            double lashLen = 10.5 * _lashScale * _growth;
            double sweepDir = 1.0 - _blinkAmount * 1.75;

            for (int i = 0; i < 5; i++)
            {
                double frac = -0.55 + i * 0.30;
                if (isRight) frac = -frac;
                double rootX = center.X - frac * eyeRx * 0.92;
                double rootY = lidY - (1.0 - frac * frac) * 2.5;

                double outDir = isRight ? 1.0 : -1.0;
                double dx = outDir * (2.5 + i * 2.4) * _lashScale * _growth;
                double dy = -lashLen * (0.72 + i * 0.09) * sweepDir;

                StreamGeometry lash = new StreamGeometry();
                using (StreamGeometryContext ctx = lash.Open())
                {
                    ctx.BeginFigure(new Point(rootX, rootY), isFilled: false, isClosed: false);
                    ctx.QuadraticBezierTo(
                        new Point(rootX + dx * 0.45, rootY + dy * 0.85),
                        new Point(rootX + dx, rootY + dy),
                        isStroked: true,
                        isSmoothJoin: true);
                }
                lash.Freeze();
                dc.DrawGeometry(null, _lashPen, lash);
            }

            // Tiny cartoon flutter-whoosh arcs right as the lashes bat!
            if (_blinkAmount > 0.35)
            {
                double outSide = isRight ? center.X + eyeRx + 8.0 : center.X - eyeRx - 8.0;
                dc.PushOpacity(_blinkAmount * 0.8);
                dc.DrawLine(FlutterArcPen, new Point(outSide, center.Y - 8.0), new Point(outSide + (isRight ? 4.0 : -4.0), center.Y - 12.0));
                dc.DrawLine(FlutterArcPen, new Point(outSide, center.Y - 1.0), new Point(outSide + (isRight ? 5.0 : -5.0), center.Y - 3.0));
                dc.Pop();
            }

            dc.Pop();
        }

        private static double SmoothStep(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
