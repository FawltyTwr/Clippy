using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Silent-but-deadly gas cloud with randomized lean side, puff magnitude (discreet squeaker to
    /// billowing catastrophe), and cloud shade (toxic chartreuse, swamp olive, or a rare 1-in-10 pink sparkle puff!).
    /// </summary>
    public sealed class SilentGasCloudHabit : IAmbientHabit
    {
        public string Id => "SilentGasCloud";
        public double DurationSeconds => 5.5;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point FanLeftTip = new Point(66.0, 104.0);
        private static readonly Point FanRightTip = new Point(132.0, 92.0);

        private RadialGradientBrush _cloudOuterBrush = null!;
        private RadialGradientBrush _cloudCoreBrush = null!;
        private Pen _stinkLinePen = null!;
        private double _cloudAge = -1.0;
        private double _cloudScale = 1.0;
        private double _leanDir = 1.0; // +1 leans right (puff goes left), -1 leans left (puff goes right)

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _cloudAge = -1.0;
            _leanDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _cloudScale = 0.78 + rng.NextDouble() * 0.56;

            // Classic toxic chartreuse / swamp olive, with a rare 1-in-10 "definitely-just-roses" pink puff!
            int roll = rng.Next(10);
            Color cCore, cOuter, cLine;
            if (roll == 0)
            {
                cCore = Color.FromArgb(180, 248, 152, 214);
                cOuter = Color.FromArgb(150, 232, 118, 192);
                cLine = Color.FromArgb(165, 212, 86, 168);
            }
            else if (roll < 5)
            {
                cCore = Color.FromArgb(185, 158, 214, 72);
                cOuter = Color.FromArgb(155, 134, 198, 56);
                cLine = Color.FromArgb(165, 96, 156, 36);
            }
            else
            {
                cCore = Color.FromArgb(185, 138, 178, 54);
                cOuter = Color.FromArgb(155, 106, 148, 38);
                cLine = Color.FromArgb(165, 84, 122, 28);
            }

            _cloudOuterBrush = new RadialGradientBrush(cOuter, Color.FromArgb(0, cOuter.R, cOuter.G, cOuter.B));
            _cloudOuterBrush.Freeze();
            _cloudCoreBrush = new RadialGradientBrush(cCore, Color.FromArgb(20, cOuter.R, cOuter.G, cOuter.B));
            _cloudCoreBrush.Freeze();

            SolidColorBrush lineBrush = new SolidColorBrush(cLine);
            lineBrush.Freeze();
            _stinkLinePen = new Pen(lineBrush, 2.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            _stinkLinePen.Freeze();

            canvas.AmbientBackdropDrawer = DrawGasCloudBackdrop;
            canvas.AmbientWorldForegroundDrawer = DrawStinkWisps;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            if (elapsedSeconds < 1.05)
            {
                double p = SmoothStep(elapsedSeconds / 0.55);
                double tremor = elapsedSeconds > 0.45 ? Math.Sin(elapsedSeconds * 44.0) * 1.1 : 0.0;

                canvas.AmbientTiltOffsetDeg = 11.5 * _leanDir * p;
                canvas.AmbientOffsetX = 6.5 * _leanDir * p + tremor;
                canvas.AmbientOffsetY = -2.0 * p;
                canvas.AmbientSquintAmount = 0.72 * p;
                canvas.OverrideLeftBrowLift = 2.0 * p;
                canvas.OverrideRightBrowLift = 2.0 * p;
                canvas.OverrideLeftBrowTilt = 14.0 * p;
                canvas.OverrideRightBrowTilt = -14.0 * p;
                _cloudAge = -1.0;
            }
            else if (elapsedSeconds < 2.25)
            {
                double local = elapsedSeconds - 1.05;
                _cloudAge = local;

                double settle = SmoothStep(local / 0.35);
                canvas.AmbientTiltOffsetDeg = 11.5 * _leanDir * (1.0 - settle);
                canvas.AmbientOffsetX = 6.5 * _leanDir * (1.0 - settle);
                canvas.AmbientOffsetY = -2.0 * (1.0 - settle);
                canvas.AmbientSquintAmount = 0.72 * Math.Max(0.0, 1.0 - local * 4.0);

                double look = local < 0.65 ? -_leanDir : _leanDir;
                canvas.OverrideLeftPupil = new Vector(look * 5.2, local < 0.65 ? 4.8 : -2.2);
                canvas.OverrideRightPupil = new Vector(look * 5.2, local < 0.65 ? 4.8 : -2.2);
                canvas.OverrideLeftBrowLift = -6.5 * settle;
                canvas.OverrideRightBrowLift = -6.5 * settle;
                canvas.OverrideLeftBrowTilt = -10.0 * settle;
                canvas.OverrideRightBrowTilt = 10.0 * settle;
            }
            else if (elapsedSeconds < 4.75)
            {
                double local = elapsedSeconds - 2.25;
                _cloudAge = 1.20 + local;

                double enter = SmoothStep(local / 0.30);
                double exit = local > 2.05 ? 1.0 - SmoothStep((local - 2.05) / 0.45) : 1.0;
                double env = enter * exit;

                double wave = Math.Sin(local * 14.0) * 0.5 + 0.5;
                Point fanPos = Lerp(FanLeftTip, FanRightTip, wave);
                canvas.OverrideArmTipPoint = env > 0.02 ? Lerp(RestArmTip, fanPos, env) : (Point?)null;

                canvas.OverrideLeftPupil = new Vector(5.5 * _leanDir * env, -3.5 * env);
                canvas.OverrideRightPupil = new Vector(5.5 * _leanDir * env, -3.5 * env);
                canvas.OverrideLeftBrowLift = -3.5 * env;
                canvas.OverrideRightBrowLift = -3.5 * env;
                canvas.OverrideLeftBrowTilt = -12.0 * env;
                canvas.OverrideRightBrowTilt = 12.0 * env;
                canvas.AmbientTiltOffsetDeg = (Math.Sin(local * 14.0) * 3.5 + 3.0 * _leanDir) * env;
            }
            else
            {
                double local = elapsedSeconds - 4.75;
                _cloudAge = 3.70 + local;
                canvas.OverrideArmTipPoint = null;
                canvas.AmbientTiltOffsetDeg = 0.0;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _cloudAge = -1.0;
            canvas.AmbientBackdropDrawer = null;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawGasCloudBackdrop(DrawingContext dc)
        {
            if (_cloudAge < 0.0 || _cloudAge > 4.2 || _cloudOuterBrush == null)
            {
                return;
            }

            double puffIn = SmoothStep(_cloudAge / 0.45);
            double fadeOut = _cloudAge > 1.85 ? Math.Max(0.0, 1.0 - (_cloudAge - 1.85) / 2.25) : 1.0;
            double alpha = puffIn * fadeOut;
            if (alpha <= 0.02) return;

            double puffDir = -_leanDir;
            double driftX = puffDir * _cloudAge * 12.5;
            double driftY = -_cloudAge * 21.0;
            double growth = (0.45 + Math.Min(1.0, _cloudAge * 0.55) * 0.85) * _cloudScale;

            dc.PushOpacity(alpha);

            Point origin = new Point((puffDir < 0 ? 66.0 : 126.0) + driftX, 166.0 + driftY);
            dc.DrawEllipse(_cloudOuterBrush, null, origin, 32.0 * growth, 24.0 * growth);
            dc.DrawEllipse(_cloudCoreBrush, null, new Point(origin.X - 10.0 * growth, origin.Y - 4.0 * growth), 19.0 * growth, 16.0 * growth);
            dc.DrawEllipse(_cloudCoreBrush, null, new Point(origin.X + 10.0 * growth, origin.Y - 9.0 * growth), 17.0 * growth, 15.0 * growth);
            dc.DrawEllipse(_cloudOuterBrush, null, new Point(origin.X - 2.0 * growth, origin.Y - 16.0 * growth), 20.0 * growth, 16.0 * growth);

            dc.Pop();
        }

        private void DrawStinkWisps(DrawingContext dc)
        {
            if (_cloudAge < 0.15 || _cloudAge > 3.9 || _stinkLinePen == null)
            {
                return;
            }

            double puffIn = SmoothStep((_cloudAge - 0.15) / 0.35);
            double fadeOut = _cloudAge > 1.75 ? Math.Max(0.0, 1.0 - (_cloudAge - 1.75) / 2.10) : 1.0;
            double alpha = puffIn * fadeOut;
            if (alpha <= 0.02) return;

            dc.PushOpacity(alpha * 0.85);

            double puffDir = -_leanDir;
            double baseX = puffDir < 0 ? 44.0 : 108.0;
            double driftX = puffDir * _cloudAge * 10.5;
            double driftY = -_cloudAge * 23.0;
            for (int i = 0; i < 3; i++)
            {
                double x0 = baseX + i * 16.0 + driftX;
                double y0 = 152.0 + (i % 2) * 8.0 + driftY;
                double phase = _cloudAge * 7.5 + i * 1.9;

                StreamGeometry wisp = new StreamGeometry();
                using (StreamGeometryContext ctx = wisp.Open())
                {
                    ctx.BeginFigure(new Point(x0, y0), isFilled: false, isClosed: false);
                    ctx.BezierTo(
                        new Point(x0 - 8.0 * Math.Sin(phase), y0 - 11.0),
                        new Point(x0 + 8.0 * Math.Sin(phase + 1.2), y0 - 22.0),
                        new Point(x0 - 3.0 * Math.Cos(phase), y0 - 34.0),
                        isStroked: true,
                        isSmoothJoin: true);
                }
                wisp.Freeze();
                dc.DrawGeometry(null, _stinkLinePen, wisp);
            }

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
