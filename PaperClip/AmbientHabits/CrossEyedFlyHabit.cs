using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// A tiny buzzing cartoon fly enters from a random side, orbits teasingly in a figure-8 or spiral
    /// right between Clippy's eyes, and occasionally gets comically bonked dizzy by Clippy's wire swat!
    /// </summary>
    public sealed class CrossEyedFlyHabit : IAmbientHabit
    {
        public string Id => "CrossEyedFly";
        public double DurationSeconds => 4.7;

        private static readonly Point BaseLeftEye = new Point(69.0, 74.0);
        private static readonly Point BaseRightEye = new Point(105.0, 81.0);
        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point SwatTip = new Point(78.0, 76.0);

        private static readonly SolidColorBrush FlyBodyBrush;
        private static readonly SolidColorBrush WingBrush;
        private static readonly Pen WingOutlinePen;
        private static readonly Pen TrailPen;

        private Point _entryPoint = new Point(182.0, 32.0);
        private double _exitDirX = -1.0;
        private bool _spiralPattern;
        private bool _bonkHit; // 1-in-5 rare Easter egg: Clippy's swat actually bonks the fly tumbling down!
        private Point _flyPos = new Point(185.0, 35.0);
        private double _flyAlpha;
        private double _elapsed;
        private readonly Point[] _trail = new Point[8];
        private int _trailCount;

        static CrossEyedFlyHabit()
        {
            FlyBodyBrush = new SolidColorBrush(Color.FromRgb(28, 32, 38));
            FlyBodyBrush.Freeze();

            WingBrush = new SolidColorBrush(Color.FromArgb(180, 224, 240, 255));
            WingBrush.Freeze();

            SolidColorBrush wingEdge = new SolidColorBrush(Color.FromArgb(150, 96, 112, 132));
            wingEdge.Freeze();
            WingOutlinePen = new Pen(wingEdge, 0.9);
            WingOutlinePen.Freeze();

            SolidColorBrush trailBrush = new SolidColorBrush(Color.FromArgb(90, 90, 98, 114));
            trailBrush.Freeze();
            TrailPen = new Pen(trailBrush, 1.1) { DashStyle = DashStyles.Dot };
            TrailPen.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            bool enterFromLeft = rng.Next(2) == 0;
            _entryPoint = new Point(enterFromLeft ? 12.0 : 184.0, 20.0 + rng.NextDouble() * 55.0);
            _exitDirX = enterFromLeft ? 1.0 : -1.0;
            _spiralPattern = rng.Next(2) == 0;
            _bonkHit = rng.Next(5) == 0;

            _elapsed = 0.0;
            _flyAlpha = 0.0;
            _trailCount = 0;
            _flyPos = _entryPoint;
            canvas.AmbientWorldForegroundDrawer = DrawBuzzingFly;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            Point prevPos = _flyPos;

            if (elapsedSeconds < 1.35)
            {
                double p = SmoothStep(elapsedSeconds / 1.35);
                _flyAlpha = Math.Min(1.0, elapsedSeconds / 0.25);
                double x = _entryPoint.X + (87.0 - _entryPoint.X) * p + Math.Sin(elapsedSeconds * 9.0) * 18.0 * (1.0 - p * 0.6);
                double y = _entryPoint.Y + (78.0 - _entryPoint.Y) * p + Math.Cos(elapsedSeconds * 11.0) * 14.0 * (1.0 - p * 0.6);
                _flyPos = new Point(x, y);
            }
            else if (elapsedSeconds < 3.45)
            {
                double local = elapsedSeconds - 1.35;
                _flyAlpha = 1.0;
                double damp = local < 1.2 ? 1.0 : 0.25;
                double ox = _spiralPattern ? Math.Cos(local * 6.5) * 13.0 * damp : Math.Sin(local * 4.2) * 12.0 * damp;
                double oy = _spiralPattern ? Math.Sin(local * 6.5) * 9.0 * damp : Math.Sin(local * 8.4) * 5.0 * damp;
                _flyPos = new Point(87.0 + ox + Math.Sin(local * 46.0) * 1.4, 78.0 + oy + Math.Cos(local * 52.0) * 1.4);
            }
            else
            {
                double local = elapsedSeconds - 3.45;
                double p = SmoothStep(local / 0.85);
                _flyAlpha = Math.Max(0.0, 1.0 - Math.Max(0.0, (local - 0.55) / 0.50));
                if (_bonkHit)
                {
                    // Rare comedic bonk: fly tumbles spirally downward!
                    _flyPos = new Point(87.0 + Math.Sin(local * 20.0) * 14.0, 78.0 + local * local * 140.0);
                }
                else
                {
                    _flyPos = new Point(
                        87.0 + _exitDirX * p * 98.0 + Math.Sin(local * 18.0) * 5.0,
                        78.0 - p * 68.0 - Math.Sin(p * Math.PI) * 18.0);
                }
            }

            if ((_flyPos - prevPos).Length > 2.2)
            {
                if (_trailCount < _trail.Length)
                {
                    _trail[_trailCount++] = _flyPos;
                }
                else
                {
                    Array.Copy(_trail, 1, _trail, 0, _trail.Length - 1);
                    _trail[_trail.Length - 1] = _flyPos;
                }
            }

            double eyeFade = elapsedSeconds > 4.15 ? 1.0 - SmoothStep((elapsedSeconds - 4.15) / 0.55) : 1.0;
            canvas.OverrideLeftPupil = ComputeConvergedPupil(BaseLeftEye, _flyPos) * eyeFade;
            canvas.OverrideRightPupil = ComputeConvergedPupil(BaseRightEye, _flyPos) * eyeFade;

            double focus = elapsedSeconds > 0.6 && elapsedSeconds < 4.0 ? 1.0 : 0.0;
            canvas.OverrideLeftBrowLift = 1.6 * focus * eyeFade;
            canvas.OverrideRightBrowLift = 1.6 * focus * eyeFade;
            canvas.OverrideLeftBrowTilt = 11.0 * focus * eyeFade;
            canvas.OverrideRightBrowTilt = -11.0 * focus * eyeFade;

            if (elapsedSeconds >= 3.30 && elapsedSeconds < 3.52)
            {
                double p = SmoothStep((elapsedSeconds - 3.30) / 0.22);
                canvas.OverrideArmTipPoint = Lerp(RestArmTip, SwatTip, p);
                canvas.AmbientTiltOffsetDeg = -7.0 * p;
            }
            else if (elapsedSeconds >= 3.52 && elapsedSeconds < 4.05)
            {
                double p = SmoothStep((elapsedSeconds - 3.52) / 0.53);
                canvas.OverrideArmTipPoint = Lerp(SwatTip, RestArmTip, p);
                canvas.AmbientTiltOffsetDeg = -7.0 * (1.0 - p);
            }
            else
            {
                canvas.OverrideArmTipPoint = null;
                canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 3.0) * 2.5 * eyeFade;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _flyAlpha = 0.0;
            _trailCount = 0;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawBuzzingFly(DrawingContext dc)
        {
            if (_flyAlpha <= 0.02) return;

            dc.PushOpacity(_flyAlpha);

            if (_trailCount >= 2)
            {
                StreamGeometry trailGeom = new StreamGeometry();
                using (StreamGeometryContext ctx = trailGeom.Open())
                {
                    ctx.BeginFigure(_trail[0], isFilled: false, isClosed: false);
                    for (int i = 1; i < _trailCount; i++)
                    {
                        ctx.LineTo(_trail[i], isStroked: true, isSmoothJoin: true);
                    }
                }
                trailGeom.Freeze();
                dc.DrawGeometry(null, TrailPen, trailGeom);
            }

            double wingFlap = Math.Sin(_elapsed * 95.0) * 22.0;

            dc.PushTransform(new RotateTransform(-30.0 + wingFlap, _flyPos.X, _flyPos.Y));
            dc.DrawEllipse(WingBrush, WingOutlinePen, new Point(_flyPos.X - 2.6, _flyPos.Y - 3.2), 3.6, 1.9);
            dc.Pop();

            dc.PushTransform(new RotateTransform(30.0 - wingFlap, _flyPos.X, _flyPos.Y));
            dc.DrawEllipse(WingBrush, WingOutlinePen, new Point(_flyPos.X + 2.6, _flyPos.Y - 3.2), 3.6, 1.9);
            dc.Pop();

            dc.DrawEllipse(FlyBodyBrush, null, _flyPos, 3.1, 2.3);
            dc.Pop();
        }

        private static Vector ComputeConvergedPupil(Point eyeCenter, Point target)
        {
            double dx = target.X - eyeCenter.X;
            double dy = target.Y - eyeCenter.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < 0.001) return new Vector(0.0, 0.0);

            double strength = Math.Min(1.0, dist / 14.0);
            return new Vector((dx / dist) * 6.8 * strength, (dy / dist) * 6.4 * strength);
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
