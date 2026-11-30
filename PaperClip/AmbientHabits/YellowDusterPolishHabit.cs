using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Clippy pulls out a random-colored fluffy duster cloth (classic yellow, sky blue, pastel pink,
    /// or mint) and vigorously polishes randomized spots on his steel wire or even his own googly eyeball!
    /// </summary>
    public sealed class YellowDusterPolishHabit : IAmbientHabit
    {
        private static readonly (Color Main, Color Fold, Color Hem)[] ClothPalettes =
        {
            (Color.FromRgb(255, 224, 54), Color.FromRgb(234, 188, 24), Color.FromRgb(186, 128, 12)),  // Classic Yellow
            (Color.FromRgb(255, 224, 54), Color.FromRgb(234, 188, 24), Color.FromRgb(186, 128, 12)),  // Classic Yellow (weighted!)
            (Color.FromRgb(136, 212, 255), Color.FromRgb(86, 174, 232), Color.FromRgb(42, 114, 168)), // Sky Blue
            (Color.FromRgb(255, 168, 212), Color.FromRgb(232, 122, 178), Color.FromRgb(166, 68, 118)),// Pastel Pink
            (Color.FromRgb(138, 238, 188), Color.FromRgb(84, 198, 142), Color.FromRgb(42, 134, 88))   // Mint Duster
        };

        public string Id => "YellowDusterPolish";
        public double DurationSeconds => 4.6;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly SolidColorBrush SparkleBrush;
        private static readonly Pen SparkleRimPen;

        private SolidColorBrush _dusterMainBrush = null!;
        private SolidColorBrush _dusterFoldBrush = null!;
        private Pen _dusterHemPen = null!;
        private int _polishRoutine; // 0 = arch + left leg, 1 = eyeball buff + arch, 2 = bottom loop + right leg
        private double _elapsed;
        private double _alpha;
        private Point _dusterPos = RestArmTip;

        static YellowDusterPolishHabit()
        {
            SparkleBrush = new SolidColorBrush(Color.FromRgb(255, 252, 210));
            SparkleBrush.Freeze();

            SolidColorBrush rim = new SolidColorBrush(Color.FromRgb(245, 198, 42));
            rim.Freeze();
            SparkleRimPen = new Pen(rim, 0.9);
            SparkleRimPen.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            var pal = ClothPalettes[rng.Next(ClothPalettes.Length)];
            _dusterMainBrush = new SolidColorBrush(pal.Main);
            _dusterMainBrush.Freeze();
            _dusterFoldBrush = new SolidColorBrush(pal.Fold);
            _dusterFoldBrush.Freeze();
            SolidColorBrush hem = new SolidColorBrush(pal.Hem);
            hem.Freeze();
            _dusterHemPen = new Pen(hem, 1.3) { DashStyle = DashStyles.Dash };
            _dusterHemPen.Freeze();

            _polishRoutine = rng.Next(3);
            _elapsed = 0.0;
            _alpha = 0.0;
            _dusterPos = RestArmTip;
            canvas.AmbientForegroundDrawer = DrawYellowDusterAndSparkles;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            double enter = SmoothStep(elapsedSeconds / 0.35);
            double exit = elapsedSeconds > 4.05 ? 1.0 - SmoothStep((elapsedSeconds - 4.05) / 0.55) : 1.0;
            _alpha = enter * exit;

            Point polishTarget;
            double rub = Math.Sin(elapsedSeconds * 18.0);
            if (elapsedSeconds < 2.15)
            {
                if (_polishRoutine == 1)
                {
                    // Buffing his own left googly eye until it squeaks!
                    polishTarget = new Point(70.0 + rub * 8.0, 74.0 + Math.Cos(elapsedSeconds * 18.0) * 6.0);
                    canvas.OverrideLeftPupil = new Vector(0.0, 0.0);
                    canvas.OverrideRightPupil = new Vector(-5.8 * _alpha, -1.0 * _alpha);
                }
                else
                {
                    polishTarget = new Point(88.0 + rub * 16.0, 38.0 + Math.Abs(rub) * 5.0);
                    canvas.OverrideLeftPupil = new Vector(rub * 3.5 * _alpha, -5.5 * _alpha);
                    canvas.OverrideRightPupil = new Vector(rub * 3.5 * _alpha, -5.5 * _alpha);
                }
            }
            else if (elapsedSeconds < 3.85)
            {
                if (_polishRoutine == 2)
                {
                    // Buffing his bottom metallic U-turn loop!
                    polishTarget = new Point(98.0 + rub * 16.0, 178.0 + Math.Cos(elapsedSeconds * 16.0) * 5.0);
                    canvas.OverrideLeftPupil = new Vector(1.5 * _alpha, 6.0 * _alpha);
                    canvas.OverrideRightPupil = new Vector(-1.5 * _alpha, 6.0 * _alpha);
                }
                else
                {
                    polishTarget = new Point(74.0 + Math.Cos(elapsedSeconds * 16.0) * 6.0, 134.0 + rub * 16.0);
                    canvas.OverrideLeftPupil = new Vector(-2.5 * _alpha, 5.2 * _alpha);
                    canvas.OverrideRightPupil = new Vector(-4.5 * _alpha, 5.2 * _alpha);
                }
            }
            else
            {
                polishTarget = RestArmTip;
                canvas.OverrideLeftPupil = new Vector(0.0, -2.0 * _alpha);
                canvas.OverrideRightPupil = new Vector(0.0, -2.0 * _alpha);
            }

            _dusterPos = Lerp(RestArmTip, polishTarget, _alpha);
            canvas.OverrideArmTipPoint = _alpha > 0.03 ? _dusterPos : (Point?)null;

            canvas.AmbientSquintAmount = (_polishRoutine == 1 && elapsedSeconds < 2.15 ? 0.55 : 0.28) * _alpha;
            canvas.OverrideLeftBrowLift = -3.8 * _alpha;
            canvas.OverrideRightBrowLift = -3.8 * _alpha;
            canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 9.0) * 4.2 * _alpha;
        }

        public void Stop(ClippyCanvas canvas)
        {
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = null;
        }

        private void DrawYellowDusterAndSparkles(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02 || _dusterMainBrush == null)
            {
                return;
            }

            dc.PushOpacity(_alpha);

            if (_elapsed < 4.10)
            {
                double clothTilt = Math.Sin(_elapsed * 18.0) * 14.0;
                dc.PushTransform(new RotateTransform(clothTilt, _dusterPos.X, _dusterPos.Y));

                StreamGeometry cloth = new StreamGeometry();
                using (StreamGeometryContext ctx = cloth.Open())
                {
                    Point c = _dusterPos;
                    ctx.BeginFigure(new Point(c.X - 15.0, c.Y - 8.0), isFilled: true, isClosed: true);
                    ctx.QuadraticBezierTo(new Point(c.X, c.Y - 15.0), new Point(c.X + 15.0, c.Y - 6.0), isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(c.X + 19.0, c.Y + 6.0), new Point(c.X + 11.0, c.Y + 13.0), isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(c.X - 2.0, c.Y + 16.0), new Point(c.X - 14.0, c.Y + 11.0), isStroked: true, isSmoothJoin: true);
                    ctx.QuadraticBezierTo(new Point(c.X - 19.0, c.Y + 1.0), new Point(c.X - 15.0, c.Y - 8.0), isStroked: true, isSmoothJoin: true);
                }
                cloth.Freeze();

                dc.DrawGeometry(_dusterMainBrush, _dusterHemPen, cloth);
                dc.DrawEllipse(_dusterFoldBrush, null, new Point(_dusterPos.X + 3.0, _dusterPos.Y + 2.0), 7.5, 4.2);

                dc.Pop();
            }

            if (_elapsed > 1.25)
            {
                DrawGleamStar(dc, _polishRoutine == 1 ? new Point(69.0, 68.0) : new Point(86.0, 34.0), phaseOffset: 0.0, startAfter: 1.25);
                DrawGleamStar(dc, new Point(102.0, 48.0), phaseOffset: 1.3, startAfter: 1.65);
                DrawGleamStar(dc, new Point(71.0, 128.0), phaseOffset: 2.5, startAfter: 2.65);
                DrawGleamStar(dc, new Point(98.0, 186.0), phaseOffset: 3.7, startAfter: 3.10);
            }

            dc.Pop();
        }

        private void DrawGleamStar(DrawingContext dc, Point center, double phaseOffset, double startAfter)
        {
            if (_elapsed < startAfter) return;
            double cycle = Math.Sin((_elapsed - startAfter) * 5.2 + phaseOffset);
            if (cycle <= 0.05) return;

            double r = 3.5 + cycle * 6.8;
            double inner = r * 0.24;

            StreamGeometry star = new StreamGeometry();
            using (StreamGeometryContext ctx = star.Open())
            {
                ctx.BeginFigure(new Point(center.X, center.Y - r), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(center.X + inner, center.Y - inner), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(center.X + r, center.Y), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(center.X + inner, center.Y + inner), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(center.X, center.Y + r), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(center.X - inner, center.Y + inner), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(center.X - r, center.Y), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(center.X - inner, center.Y - inner), isStroked: true, isSmoothJoin: false);
            }
            star.Freeze();
            dc.DrawGeometry(SparkleBrush, SparkleRimPen, star);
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
