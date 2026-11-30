using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Clippy pulls out a random-shade lipstick (classic ruby red, hot Barbie pink, goth plum, or coral)
    /// and applies it directly onto the tip of his inner wire prong, blowing 1–3 floating kiss hearts.
    /// </summary>
    public sealed class LipstickProngHabit : IAmbientHabit
    {
        private static readonly (Color Main, Color Rim)[] LipstickShades =
        {
            (Color.FromRgb(226, 22, 54), Color.FromRgb(128, 12, 32)),   // Classic Ruby Red
            (Color.FromRgb(255, 58, 158), Color.FromRgb(162, 18, 92)),  // Hot Barbie Pink
            (Color.FromRgb(128, 22, 108), Color.FromRgb(64, 8, 56)),    // Goth Plum
            (Color.FromRgb(252, 92, 68), Color.FromRgb(166, 38, 22))    // Glossy Coral
        };

        public string Id => "LipstickProng";
        public double DurationSeconds => 5.3;

        private static readonly Point InnerProngTip = new Point(85.0, 112.0);
        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly SolidColorBrush LipGlossBrush;
        private static readonly LinearGradientBrush GoldTubeBrush;
        private static readonly SolidColorBrush BlackBaseBrush;
        private static readonly Pen TubeOutlinePen;

        private SolidColorBrush _lipBrush = null!;
        private Pen _lipOutlinePen = null!;
        private int _heartCount = 1;
        private double _poseDir = 1.0;
        private double _elapsed;
        private double _tubeAlpha;
        private double _lipsAlpha;
        private double _kissHeartProgress = -1.0;

        static LipstickProngHabit()
        {
            LipGlossBrush = new SolidColorBrush(Color.FromArgb(220, 255, 224, 232));
            LipGlossBrush.Freeze();

            GoldTubeBrush = new LinearGradientBrush(
                Color.FromRgb(248, 218, 112),
                Color.FromRgb(186, 136, 32),
                new Point(0.0, 0.0),
                new Point(1.0, 0.0));
            GoldTubeBrush.Freeze();

            BlackBaseBrush = new SolidColorBrush(Color.FromRgb(32, 34, 42));
            BlackBaseBrush.Freeze();

            SolidColorBrush outline = new SolidColorBrush(Color.FromRgb(24, 24, 30));
            outline.Freeze();
            TubeOutlinePen = new Pen(outline, 1.1);
            TubeOutlinePen.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            var shade = LipstickShades[rng.Next(LipstickShades.Length)];
            _lipBrush = new SolidColorBrush(shade.Main);
            _lipBrush.Freeze();
            SolidColorBrush rimBrush = new SolidColorBrush(shade.Rim);
            rimBrush.Freeze();
            _lipOutlinePen = new Pen(rimBrush, 1.15);
            _lipOutlinePen.Freeze();

            _heartCount = rng.Next(1, 4);
            _poseDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _elapsed = 0.0;
            _tubeAlpha = 0.0;
            _lipsAlpha = 0.0;
            _kissHeartProgress = -1.0;
            canvas.AmbientForegroundDrawer = DrawLipstickAndProngLips;
            canvas.AmbientWorldForegroundDrawer = DrawKissHearts;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            if (elapsedSeconds < 2.25)
            {
                double reach = SmoothStep(elapsedSeconds / 0.45);
                double exitTube = elapsedSeconds > 1.85 ? 1.0 - SmoothStep((elapsedSeconds - 1.85) / 0.40) : 1.0;
                _tubeAlpha = reach * exitTube;

                double stroke = elapsedSeconds > 0.50 && elapsedSeconds < 1.85
                    ? Math.Sin((elapsedSeconds - 0.50) * 11.0)
                    : 0.0;
                Point applyTip = new Point(InnerProngTip.X + 18.0 + stroke * 4.0, InnerProngTip.Y + 4.0 + Math.Cos(elapsedSeconds * 10.0) * 2.0);
                canvas.OverrideArmTipPoint = Lerp(RestArmTip, applyTip, _tubeAlpha);

                if (elapsedSeconds > 0.65)
                {
                    _lipsAlpha = Math.Min(1.0, (elapsedSeconds - 0.65) / 1.05);
                }

                canvas.OverrideLeftPupil = new Vector(3.8 * reach, 5.4 * reach);
                canvas.OverrideRightPupil = new Vector(-4.5 * reach, 5.0 * reach);
                canvas.OverrideLeftBrowLift = -3.0 * reach;
                canvas.OverrideRightBrowLift = -3.0 * reach;
                canvas.AmbientTiltOffsetDeg = -4.0 * reach;
            }
            else if (elapsedSeconds < 4.25)
            {
                double local = elapsedSeconds - 2.25;
                _tubeAlpha = 0.0;
                _lipsAlpha = 1.0;
                canvas.OverrideArmTipPoint = null;

                double poseSway = Math.Sin(local * 3.4) * 9.0 * _poseDir;
                canvas.AmbientTiltOffsetDeg = poseSway;
                canvas.OverrideLeftPupil = new Vector(Math.Sin(local * 2.5) * 2.8 * _poseDir, -1.5);
                canvas.OverrideRightPupil = new Vector(Math.Sin(local * 2.5) * 2.8 * _poseDir, -1.5);
                canvas.OverrideLeftBrowLift = -5.5;
                canvas.OverrideRightBrowLift = -2.5;
                canvas.OverrideLeftBrowTilt = -8.0;
                canvas.OverrideRightBrowTilt = 6.0;
                canvas.AmbientSquintAmount = (local > 0.70 && local < 0.95) ? Math.Sin(((local - 0.70) / 0.25) * Math.PI) * 0.85 : 0.0;

                if (local >= 0.75 && _kissHeartProgress < 0.0)
                {
                    _kissHeartProgress = 0.0;
                }
            }
            else
            {
                double local = elapsedSeconds - 4.25;
                _tubeAlpha = 0.0;
                double swipe = Math.Sin(Math.Min(1.0, local / 0.65) * Math.PI);
                Point wipePos = new Point(InnerProngTip.X - 4.0 + Math.Sin(local * 18.0) * 6.0, InnerProngTip.Y);
                canvas.OverrideArmTipPoint = swipe > 0.02 ? Lerp(RestArmTip, wipePos, swipe) : (Point?)null;
                _lipsAlpha = Math.Max(0.0, 1.0 - Math.Max(0.0, (local - 0.15) / 0.35));
                canvas.AmbientTiltOffsetDeg = 0.0;
                canvas.AmbientSquintAmount = 0.0;
                canvas.OverrideLeftPupil = null;
                canvas.OverrideRightPupil = null;
                canvas.OverrideLeftBrowLift = null;
                canvas.OverrideRightBrowLift = null;
                canvas.OverrideLeftBrowTilt = null;
                canvas.OverrideRightBrowTilt = null;
            }

            if (_kissHeartProgress >= 0.0)
            {
                _kissHeartProgress += dt * 0.82;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _tubeAlpha = 0.0;
            _lipsAlpha = 0.0;
            _kissHeartProgress = -1.0;
            canvas.AmbientForegroundDrawer = null;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawLipstickAndProngLips(DrawingContext dc, Point armTip)
        {
            if (_lipBrush == null) return;

            if (_lipsAlpha > 0.02)
            {
                double poutPulse = (_elapsed > 2.85 && _elapsed < 3.40)
                    ? 1.0 + Math.Sin(((_elapsed - 2.85) / 0.55) * Math.PI) * 0.22
                    : 1.0;

                dc.PushOpacity(_lipsAlpha);
                dc.PushTransform(new ScaleTransform(poutPulse, poutPulse, InnerProngTip.X, InnerProngTip.Y));

                Point c = InnerProngTip;
                StreamGeometry upperLip = new StreamGeometry();
                using (StreamGeometryContext ctx = upperLip.Open())
                {
                    ctx.BeginFigure(new Point(c.X - 8.8, c.Y + 0.5), isFilled: true, isClosed: true);
                    ctx.BezierTo(new Point(c.X - 5.2, c.Y - 6.2), new Point(c.X - 1.6, c.Y - 5.2), new Point(c.X, c.Y - 2.6), isStroked: true, isSmoothJoin: true);
                    ctx.BezierTo(new Point(c.X + 1.6, c.Y - 5.2), new Point(c.X + 5.2, c.Y - 6.2), new Point(c.X + 8.8, c.Y + 0.5), isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(c.X, c.Y + 1.8), new Point(c.X - 8.8, c.Y + 0.5), isStroked: true, isSmoothJoin: true);
                }
                upperLip.Freeze();

                StreamGeometry lowerLip = new StreamGeometry();
                using (StreamGeometryContext ctx = lowerLip.Open())
                {
                    ctx.BeginFigure(new Point(c.X - 8.2, c.Y + 0.6), isFilled: true, isClosed: true);
                    ctx.QuadraticBezierTo(new Point(c.X, c.Y + 1.8), new Point(c.X + 8.2, c.Y + 0.6), isStroked: true, isSmoothJoin: true);
                    ctx.BezierTo(new Point(c.X + 5.5, c.Y + 7.2), new Point(c.X - 5.5, c.Y + 7.2), new Point(c.X - 8.2, c.Y + 0.6), isStroked: true, isSmoothJoin: true);
                }
                lowerLip.Freeze();

                dc.DrawGeometry(_lipBrush, _lipOutlinePen, lowerLip);
                dc.DrawGeometry(_lipBrush, _lipOutlinePen, upperLip);
                dc.DrawEllipse(LipGlossBrush, null, new Point(c.X - 2.4, c.Y + 3.4), 2.2, 1.0);

                dc.Pop();
                dc.Pop();
            }

            if (_tubeAlpha > 0.02)
            {
                dc.PushOpacity(_tubeAlpha);
                dc.PushTransform(new TranslateTransform(armTip.X, armTip.Y));
                dc.PushTransform(new RotateTransform(-112.0));

                dc.DrawRoundedRectangle(BlackBaseBrush, TubeOutlinePen, new Rect(-4.5, 4.0, 9.0, 14.0), 1.6, 1.6);
                dc.DrawRoundedRectangle(GoldTubeBrush, TubeOutlinePen, new Rect(-4.0, -5.0, 8.0, 9.5), 1.0, 1.0);
                StreamGeometry bullet = new StreamGeometry();
                using (StreamGeometryContext ctx = bullet.Open())
                {
                    ctx.BeginFigure(new Point(-3.2, -5.0), isFilled: true, isClosed: true);
                    ctx.LineTo(new Point(-3.2, -12.5), isStroked: true, isSmoothJoin: true);
                    ctx.LineTo(new Point(3.2, -15.5), isStroked: true, isSmoothJoin: true);
                    ctx.LineTo(new Point(3.2, -5.0), isStroked: true, isSmoothJoin: true);
                }
                bullet.Freeze();
                dc.DrawGeometry(_lipBrush, _lipOutlinePen, bullet);

                dc.Pop();
                dc.Pop();
            }
        }

        private void DrawKissHearts(DrawingContext dc)
        {
            if (_kissHeartProgress < 0.0 || _lipBrush == null)
            {
                return;
            }

            for (int i = 0; i < _heartCount; i++)
            {
                double p = _kissHeartProgress - i * 0.18;
                if (p < 0.0 || p > 1.0) continue;

                double alpha = Math.Sin(p * Math.PI);
                if (alpha <= 0.02) continue;

                double x = 76.0 - p * (22.0 + i * 10.0) + Math.Sin(p * Math.PI * 2.5 + i) * 6.0;
                double y = 108.0 - p * (40.0 + i * 12.0);
                double s = 5.0 + p * 3.2 - i * 0.5;

                dc.PushOpacity(alpha * 0.9);
                StreamGeometry heart = new StreamGeometry();
                using (StreamGeometryContext ctx = heart.Open())
                {
                    ctx.BeginFigure(new Point(x, y + s * 0.75), isFilled: true, isClosed: true);
                    ctx.BezierTo(new Point(x - s * 1.25, y - s * 0.10), new Point(x - s * 0.65, y - s * 1.05), new Point(x, y - s * 0.30), isStroked: false, isSmoothJoin: true);
                    ctx.BezierTo(new Point(x + s * 0.65, y - s * 1.05), new Point(x + s * 1.25, y - s * 0.10), new Point(x, y + s * 0.75), isStroked: false, isSmoothJoin: true);
                }
                heart.Freeze();
                dc.DrawGeometry(_lipBrush, null, heart);
                dc.Pop();
            }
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
