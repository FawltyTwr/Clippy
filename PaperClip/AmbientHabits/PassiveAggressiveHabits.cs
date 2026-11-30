using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    internal static class HabitDrawHelper
    {
        public static readonly Pen DarkOutlinePen = FreezePen(Color.FromRgb(26, 28, 36), 1.4);
        public static readonly Pen ThinOutlinePen = FreezePen(Color.FromRgb(26, 28, 36), 1.0);
        public static readonly SolidColorBrush WhiteBrush = FreezeBrush(Colors.White);
        public static readonly SolidColorBrush DarkInkBrush = FreezeBrush(Color.FromRgb(26, 28, 36));
        public static readonly Point RestArmTip = new Point(118.5, 102.0);
        public static readonly Point LeftEye = new Point(69.0, 74.0);
        public static readonly Point RightEye = new Point(105.0, 81.0);
        public static readonly Typeface BoldLabelTypeface = new Typeface(new FontFamily("Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        public static SolidColorBrush FreezeBrush(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static Pen FreezePen(Color c, double thickness)
        {
            Pen p = new Pen(FreezeBrush(c), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            p.Freeze();
            return p;
        }

        public static double SmoothStep(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return t * t * (3.0 - 2.0 * t);
        }

        public static Point Lerp(Point a, Point b, double t)
        {
            return new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        public static void DrawFourPointStar(DrawingContext dc, Point center, double r, Brush fill, Pen? pen = null)
        {
            double inner = r * 0.28;
            StreamGeometry geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(center.X, center.Y - r), true, true);
                ctx.LineTo(new Point(center.X + inner, center.Y - inner), true, false);
                ctx.LineTo(new Point(center.X + r, center.Y), true, false);
                ctx.LineTo(new Point(center.X + inner, center.Y + inner), true, false);
                ctx.LineTo(new Point(center.X, center.Y + r), true, false);
                ctx.LineTo(new Point(center.X - inner, center.Y + inner), true, false);
                ctx.LineTo(new Point(center.X - r, center.Y), true, false);
                ctx.LineTo(new Point(center.X - inner, center.Y - inner), true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(fill, pen, geo);
        }

        public static void DrawSmallText(DrawingContext dc, string text, Point center, double fontSize, Brush brush, double rotateDeg = 0.0)
        {
            FormattedText ft = new FormattedText(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                BoldLabelTypeface,
                fontSize,
                brush,
                1.0);
            if (Math.Abs(rotateDeg) > 0.01)
            {
                dc.PushTransform(new RotateTransform(rotateDeg, center.X, center.Y));
                dc.DrawText(ft, new Point(center.X - ft.Width * 0.5, center.Y - ft.Height * 0.5));
                dc.Pop();
            }
            else
            {
                dc.DrawText(ft, new Point(center.X - ft.Width * 0.5, center.Y - ft.Height * 0.5));
            }
        }
    }

    // =========================================================================
    // 1. IMPATIENT WATCH-TAP (Passive-Aggressive Waiting)
    // =========================================================================
    public sealed class WatchTapHabit : IAmbientHabit
    {
        private int _watchStyle; // 0 = gold wristwatch, 1 = silver wristwatch, 2 = retro digital, 3 = brass pocket watch
        private double _tapFreq = 5.5;
        private bool _shakesWatch;
        private double _elapsed;
        private double _alpha;

        public string Id => "WatchTap";
        public double DurationSeconds => 4.8;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _watchStyle = rng.Next(4);
            _tapFreq = 4.6 + rng.NextDouble() * 3.0;
            _shakesWatch = rng.NextDouble() < 0.72;
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawWatch;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.40);
            double exit = elapsedSeconds > 4.25 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.25) / 0.55) : 1.0;
            _alpha = enter * exit;

            bool shaking = _shakesWatch && elapsedSeconds > 2.25 && elapsedSeconds < 3.25;
            double shakeX = shaking ? Math.Sin(elapsedSeconds * 44.0) * 5.0 : 0.0;
            double shakeY = shaking ? Math.Cos(elapsedSeconds * 38.0) * 3.5 : 0.0;

            Point watchHold = new Point(126.0 + shakeX, 96.0 + shakeY);
            canvas.OverrideArmTipPoint = _alpha > 0.04 ? HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, watchHold, _alpha) : (Point?)null;

            // Impatient base-wire tap bounce
            double tap = Math.Pow(Math.Max(0.0, Math.Sin(elapsedSeconds * _tapFreq * Math.PI)), 2.0);
            canvas.AmbientOffsetY = -tap * 3.8 * _alpha;
            canvas.AmbientTiltOffsetDeg = (-5.5 + (shaking ? Math.Sin(elapsedSeconds * 28.0) * 3.0 : 0.0)) * _alpha;

            // Alternate staring deadpan at watch vs judging the user
            bool lookAtWatch = (elapsedSeconds < 1.35) || shaking;
            Vector gaze = lookAtWatch ? new Vector(5.5, 2.5) : new Vector(-1.5, -1.0);
            canvas.OverrideLeftPupil = gaze;
            canvas.OverrideRightPupil = gaze;
            canvas.AmbientSquintAmount = (lookAtWatch ? 0.25 : 0.52) * _alpha;
            canvas.OverrideLeftBrowLift = (lookAtWatch ? -2.0 : -4.2) * _alpha;
            canvas.OverrideRightBrowLift = (lookAtWatch ? 2.5 : -4.2) * _alpha;
            canvas.OverrideLeftBrowTilt = -6.0 * _alpha;
            canvas.OverrideRightBrowTilt = 8.0 * _alpha;
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawWatch(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            Point c = new Point(armTip.X + 4.0, armTip.Y - 4.0);
            if (_watchStyle == 3)
            {
                // Brass pocket watch dangling on a short gold chain
                Pen chainPen = HabitDrawHelper.FreezePen(Color.FromRgb(214, 172, 48), 1.8);
                dc.DrawLine(chainPen, new Point(armTip.X - 2.0, armTip.Y - 12.0), new Point(c.X, c.Y - 13.0));
                dc.DrawEllipse(HabitDrawHelper.FreezeBrush(Color.FromRgb(228, 184, 58)), HabitDrawHelper.DarkOutlinePen, new Point(c.X, c.Y - 14.0), 3.2, 3.2);
                dc.DrawEllipse(HabitDrawHelper.FreezeBrush(Color.FromRgb(236, 194, 68)), HabitDrawHelper.DarkOutlinePen, c, 12.5, 12.5);
                dc.DrawEllipse(HabitDrawHelper.FreezeBrush(Color.FromRgb(255, 250, 232)), HabitDrawHelper.ThinOutlinePen, c, 9.5, 9.5);
            }
            else if (_watchStyle == 2)
            {
                // Retro 90s black digital Casio-style watch
                Brush band = HabitDrawHelper.FreezeBrush(Color.FromRgb(42, 45, 54));
                dc.DrawRoundedRectangle(band, HabitDrawHelper.ThinOutlinePen, new Rect(c.X - 5.5, c.Y - 19.0, 11.0, 38.0), 2.5, 2.5);
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(56, 60, 72)), HabitDrawHelper.DarkOutlinePen, new Rect(c.X - 11.5, c.Y - 10.0, 23.0, 20.0), 3.5, 3.5);
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(168, 198, 152)), HabitDrawHelper.ThinOutlinePen, new Rect(c.X - 8.5, c.Y - 6.0, 17.0, 12.0), 1.5, 1.5);
                string digits = ((int)(_elapsed * 2.0) % 2 == 0) ? "12:00" : "LATE!";
                HabitDrawHelper.DrawSmallText(dc, digits, c, 6.2, HabitDrawHelper.DarkInkBrush);
                dc.Pop();
                return;
            }
            else
            {
                // Gold or Silver classic wristwatch with leather strap
                Color strapCol = _watchStyle == 0 ? Color.FromRgb(112, 64, 34) : Color.FromRgb(46, 56, 78);
                Color caseCol = _watchStyle == 0 ? Color.FromRgb(242, 202, 74) : Color.FromRgb(208, 216, 228);
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(strapCol), HabitDrawHelper.ThinOutlinePen, new Rect(c.X - 5.0, c.Y - 19.0, 10.0, 38.0), 2.5, 2.5);
                dc.DrawEllipse(HabitDrawHelper.FreezeBrush(caseCol), HabitDrawHelper.DarkOutlinePen, c, 11.5, 11.5);
                dc.DrawEllipse(HabitDrawHelper.WhiteBrush, HabitDrawHelper.ThinOutlinePen, c, 8.8, 8.8);
            }

            // Spinning/ticking watch hands
            double secAngle = _elapsed * 8.0;
            double minAngle = _elapsed * 1.4;
            Pen handPen = HabitDrawHelper.FreezePen(Color.FromRgb(28, 30, 38), 1.4);
            Pen secPen = HabitDrawHelper.FreezePen(Color.FromRgb(218, 42, 42), 0.95);
            dc.DrawLine(handPen, c, new Point(c.X + Math.Cos(minAngle) * 5.2, c.Y + Math.Sin(minAngle) * 5.2));
            dc.DrawLine(secPen, c, new Point(c.X + Math.Cos(secAngle) * 7.2, c.Y + Math.Sin(secAngle) * 7.2));
            dc.DrawEllipse(HabitDrawHelper.DarkInkBrush, null, c, 1.5, 1.5);

            // Tiny impatient sigh puff near the end
            if (_elapsed > 3.15 && _elapsed < 4.15)
            {
                double pt = (_elapsed - 3.15) / 1.0;
                double puffAlpha = (1.0 - pt) * 0.65;
                Brush puff = HabitDrawHelper.FreezeBrush(Color.FromArgb((byte)(puffAlpha * 255), 225, 234, 245));
                dc.DrawEllipse(puff, null, new Point(82.0 - pt * 18.0, 108.0 - pt * 8.0), 4.0 + pt * 7.0, 3.0 + pt * 5.0);
            }

            dc.Pop();
        }
    }

    // =========================================================================
    // 2. SNEAKY BINOCULARS / SPYGLASS (Spying on Your Screen)
    // =========================================================================
    public sealed class BinocularsSpyHabit : IAmbientHabit
    {
        private bool _isSpyglass;
        private Color _bodyColor;
        private double _scanDir = 1.0;
        private double _elapsed;
        private double _propAlpha;
        private bool _hiding;

        public string Id => "BinocularsSpy";
        public double DurationSeconds => 5.0;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _isSpyglass = rng.NextDouble() < 0.42;
            Color[] colors = { Color.FromRgb(52, 58, 70), Color.FromRgb(64, 92, 62), Color.FromRgb(186, 138, 44), Color.FromRgb(58, 74, 118) };
            _bodyColor = _isSpyglass ? Color.FromRgb(218, 174, 54) : colors[rng.Next(colors.Length)];
            _scanDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _elapsed = 0.0;
            _propAlpha = 0.0;
            _hiding = false;
            canvas.AmbientForegroundDrawer = DrawOptics;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            _hiding = elapsedSeconds > 3.75;

            if (!_hiding)
            {
                double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.35);
                _propAlpha = enter;
                double pan = Math.Sin(elapsedSeconds * 2.1) * _scanDir;
                bool startled = elapsedSeconds > 3.05 && elapsedSeconds <= 3.75;

                canvas.AmbientTiltOffsetDeg = (startled ? -9.0 * _scanDir : pan * 12.0) * enter;
                canvas.AmbientOffsetX = pan * 5.0 * enter;
                canvas.AmbientOffsetY = (startled ? -7.0 : -2.0) * enter;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(112.0, 86.0), enter);
                canvas.OverrideLeftBrowLift = (startled ? -8.5 : -2.5) * enter;
                canvas.OverrideRightBrowLift = (startled ? -8.5 : -2.5) * enter;
            }
            else
            {
                // Panic-hide optics and whistle innocently looking straight up
                double hideT = HabitDrawHelper.SmoothStep((elapsedSeconds - 3.75) / 0.22);
                _propAlpha = 1.0 - hideT;
                double fadeOut = elapsedSeconds > 4.55 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.55) / 0.45) : 1.0;
                canvas.AmbientTiltOffsetDeg = 4.0 * fadeOut;
                canvas.AmbientOffsetY = 0.0;
                canvas.OverrideArmTipPoint = null;
                canvas.OverrideLeftPupil = new Vector(-3.5 * _scanDir, -5.2);
                canvas.OverrideRightPupil = new Vector(-3.5 * _scanDir, -5.2);
                canvas.OverrideLeftBrowLift = -3.0 * fadeOut;
                canvas.OverrideRightBrowLift = -3.0 * fadeOut;
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawOptics(DrawingContext dc, Point armTip)
        {
            if (_propAlpha <= 0.02) return;
            dc.PushOpacity(_propAlpha);

            Brush body = HabitDrawHelper.FreezeBrush(_bodyColor);
            Brush rim = HabitDrawHelper.FreezeBrush(Color.FromRgb(32, 36, 44));
            Brush lens = HabitDrawHelper.FreezeBrush(Color.FromRgb(132, 206, 250));
            Brush glint = HabitDrawHelper.FreezeBrush(Color.FromArgb(185, 255, 255, 255));
            bool startled = _elapsed > 3.05 && _elapsed <= 3.75;

            if (_isSpyglass)
            {
                // Telescoping brass spyglass held to right eye
                Point eye = HabitDrawHelper.RightEye;
                dc.PushTransform(new RotateTransform(-16.0 + Math.Sin(_elapsed * 2.1) * 8.0 * _scanDir, eye.X, eye.Y));
                dc.DrawRoundedRectangle(body, HabitDrawHelper.DarkOutlinePen, new Rect(eye.X - 6.0, eye.Y - 8.0, 22.0, 16.0), 3.0, 3.0);
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(186, 142, 38)), HabitDrawHelper.DarkOutlinePen, new Rect(eye.X + 12.0, eye.Y - 10.5, 20.0, 21.0), 3.0, 3.0);
                dc.DrawEllipse(lens, HabitDrawHelper.DarkOutlinePen, new Point(eye.X + 32.0, eye.Y), 5.0, 10.5);
                dc.DrawEllipse(glint, null, new Point(eye.X + 30.5, eye.Y - 4.0), 1.8, 3.6);
                dc.Pop();
            }
            else
            {
                // Twin cartoon binoculars over Clippy's eyes with giant magnified bug-eyes inside!
                Point le = HabitDrawHelper.LeftEye;
                Point re = HabitDrawHelper.RightEye;
                dc.DrawLine(new Pen(rim, 6.0), new Point(le.X + 10.0, le.Y + 1.0), new Point(re.X - 10.0, re.Y - 1.0));

                foreach (Point e in new[] { le, re })
                {
                    dc.DrawEllipse(body, HabitDrawHelper.DarkOutlinePen, new Point(e.X - 2.0, e.Y + 2.0), 16.5, 16.0);
                    dc.DrawEllipse(rim, HabitDrawHelper.DarkOutlinePen, e, 14.5, 14.5);
                    dc.DrawEllipse(lens, HabitDrawHelper.ThinOutlinePen, e, 11.5, 11.5);
                    // Giant magnified pupil inside the lens
                    double px = Math.Sin(_elapsed * 3.1) * 3.5 * _scanDir;
                    double py = Math.Cos(_elapsed * 2.2) * 2.5;
                    double pr = startled ? 6.8 : 4.6;
                    dc.DrawEllipse(HabitDrawHelper.DarkInkBrush, null, new Point(e.X + px, e.Y + py), pr, pr);
                    dc.DrawEllipse(glint, null, new Point(e.X - 4.0, e.Y - 4.5), 3.2, 2.0);
                }
            }

            if (startled)
            {
                HabitDrawHelper.DrawSmallText(dc, "!!", new Point(88.0, 34.0), 15.0, HabitDrawHelper.FreezeBrush(Color.FromRgb(236, 46, 56)));
            }

            dc.Pop();
        }
    }

    // =========================================================================
    // 3. JUDGMENTAL CLIPBOARD (Scribbling & Stamping an F- / NOPE)
    // =========================================================================
    public sealed class JudgmentalClipboardHabit : IAmbientHabit
    {
        private static readonly string[] Verdicts = { "F-", "NOPE", "HMM", "C-", "MEH" };
        private Color _boardColor;
        private Color _penColor;
        private string _verdict = "F-";
        private double _elapsed;
        private double _alpha;

        public string Id => "JudgmentalClipboard";
        public double DurationSeconds => 5.1;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            Color[] boards = { Color.FromRgb(166, 112, 62), Color.FromRgb(124, 82, 46), Color.FromRgb(76, 94, 124) };
            Color[] pens = { Color.FromRgb(218, 42, 52), Color.FromRgb(38, 108, 224), Color.FromRgb(142, 56, 206) };
            _boardColor = boards[rng.Next(boards.Length)];
            _penColor = pens[rng.Next(pens.Length)];
            _verdict = Verdicts[rng.Next(Verdicts.Length)];
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawClipboard;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.40);
            double exit = elapsedSeconds > 4.55 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.55) / 0.55) : 1.0;
            _alpha = enter * exit;

            bool squinting = elapsedSeconds < 1.35;
            bool scribbling = elapsedSeconds >= 1.35 && elapsedSeconds < 3.10;
            bool stamped = elapsedSeconds >= 3.10;

            if (squinting)
            {
                // Squints up at user's screen and shakes head disapprovingly
                canvas.AmbientSquintAmount = 0.65 * _alpha;
                canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 9.0) * 8.0 * _alpha;
                canvas.OverrideLeftPupil = new Vector(-3.5, -4.5);
                canvas.OverrideRightPupil = new Vector(-3.5, -4.5);
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(112.0, 122.0), _alpha);
            }
            else if (scribbling)
            {
                // Furiously scribbling notes on the clipboard
                double scribX = Math.Sin(elapsedSeconds * 30.0) * 6.5;
                double scribY = ((elapsedSeconds - 1.35) / 1.75) * 14.0;
                canvas.OverrideArmTipPoint = new Point(108.0 + scribX, 114.0 + scribY);
                canvas.AmbientTiltOffsetDeg = 6.0 * _alpha;
                canvas.OverrideLeftPupil = new Vector(3.8, 4.8);
                canvas.OverrideRightPupil = new Vector(3.8, 4.8);
                canvas.AmbientSquintAmount = 0.35 * _alpha;
            }
            else
            {
                // Holds clipboard up showing off the stamped red verdict
                double pop = stamped && elapsedSeconds < 3.35 ? Math.Sin((elapsedSeconds - 3.10) / 0.25 * Math.PI) * 5.0 : 0.0;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(122.0, 108.0 - pop), _alpha);
                canvas.AmbientTiltOffsetDeg = -6.0 * _alpha;
                canvas.OverrideLeftPupil = new Vector(-1.0, -1.0);
                canvas.OverrideRightPupil = new Vector(-1.0, -1.0);
                canvas.AmbientSquintAmount = 0.20 * _alpha;
            }

            canvas.OverrideLeftBrowLift = -3.8 * _alpha;
            canvas.OverrideRightBrowLift = (stamped ? 3.5 : -3.8) * _alpha;
            canvas.OverrideLeftBrowTilt = -10.0 * _alpha;
            canvas.OverrideRightBrowTilt = 10.0 * _alpha;
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawClipboard(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            Rect board = new Rect(90.0, 104.0, 34.0, 44.0);
            dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(_boardColor), HabitDrawHelper.DarkOutlinePen, board, 3.5, 3.5);
            dc.DrawRectangle(HabitDrawHelper.WhiteBrush, HabitDrawHelper.ThinOutlinePen, new Rect(board.X + 3.5, board.Y + 6.0, board.Width - 7.0, board.Height - 9.5));
            // Metal spring clip at top
            dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(186, 194, 208)), HabitDrawHelper.ThinOutlinePen, new Rect(board.X + 9.0, board.Y - 2.0, 16.0, 7.0), 2.0, 2.0);

            // Scribbled lines appearing as Clippy writes
            double writeProg = Math.Max(0.0, Math.Min(1.0, (_elapsed - 1.35) / 1.65));
            Pen inkPen = HabitDrawHelper.FreezePen(_penColor, 1.15);
            int lines = (int)(writeProg * 4.99);
            for (int l = 0; l < lines; l++)
            {
                double ly = board.Y + 12.0 + l * 5.2;
                dc.DrawLine(inkPen, new Point(board.X + 7.0, ly), new Point(board.X + 24.5 - (l % 2) * 3.0, ly + ((l % 2 == 0) ? 0.8 : -0.6)));
            }

            // Red rubber verdict stamp after 3.10s!
            if (_elapsed >= 3.10)
            {
                double stampPop = Math.Min(1.0, (_elapsed - 3.10) / 0.16);
                double scale = 1.45 - 0.45 * stampPop;
                Point sc = new Point(board.X + board.Width * 0.5, board.Y + 27.0);
                dc.PushTransform(new ScaleTransform(scale, scale, sc.X, sc.Y));
                dc.PushTransform(new RotateTransform(-14.0, sc.X, sc.Y));
                Pen stampPen = HabitDrawHelper.FreezePen(Color.FromRgb(218, 28, 36), 1.6);
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromArgb(35, 232, 32, 42)), stampPen, new Rect(sc.X - 13.0, sc.Y - 7.5, 26.0, 15.0), 2.0, 2.0);
                HabitDrawHelper.DrawSmallText(dc, _verdict, sc, 8.8, HabitDrawHelper.FreezeBrush(Color.FromRgb(218, 28, 36)));
                dc.Pop();
                dc.Pop();
            }

            // Tiny pen held at armTip while scribbling
            if (_elapsed < 3.15)
            {
                Pen penBody = HabitDrawHelper.FreezePen(_penColor, 2.6);
                dc.DrawLine(penBody, new Point(armTip.X - 4.0, armTip.Y + 2.0), new Point(armTip.X + 12.0, armTip.Y - 12.0));
                dc.DrawEllipse(HabitDrawHelper.DarkInkBrush, null, new Point(armTip.X - 4.5, armTip.Y + 2.5), 1.3, 1.3);
            }

            dc.Pop();
        }
    }

    // =========================================================================
    // 4. OVER-CAFFEINATED COFFEE JITTERS
    // =========================================================================
    public sealed class CoffeeJittersHabit : IAmbientHabit
    {
        private static readonly string[] MugLabels = { "CLIP", "97", "HELP", "JAVA", "BOSS" };
        private Color _mugColor;
        private string _label = "CLIP";
        private double _jitterAmp = 4.2;
        private double _elapsed;
        private double _alpha;

        public string Id => "CoffeeJitters";
        public double DurationSeconds => 5.0;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            Color[] colors = { Color.FromRgb(242, 242, 238), Color.FromRgb(236, 72, 68), Color.FromRgb(56, 156, 238), Color.FromRgb(248, 206, 52), Color.FromRgb(72, 192, 134) };
            _mugColor = colors[rng.Next(colors.Length)];
            _label = MugLabels[rng.Next(MugLabels.Length)];
            _jitterAmp = 3.6 + rng.NextDouble() * 2.4;
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawCoffeeMug;
            canvas.AmbientWorldForegroundDrawer = DrawCaffeineSparks;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.35);
            double exit = elapsedSeconds > 4.45 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.45) / 0.55) : 1.0;
            _alpha = enter * exit;

            if (elapsedSeconds < 1.85)
            {
                // Sipping coffee eagerly (2 gulps)
                double gulp = Math.Max(0.0, Math.Sin(elapsedSeconds * Math.PI * 1.1));
                Point sipPos = new Point(108.0 - gulp * 12.0, 116.0 - gulp * 18.0);
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, sipPos, _alpha);
                canvas.AmbientTiltOffsetDeg = (-gulp * 10.0) * _alpha;
                canvas.AmbientSquintAmount = gulp * 0.45;
            }
            else if (elapsedSeconds < 3.95)
            {
                // CAFFEINE OVERLOAD!! High-frequency vibrating wire + wide bug eyes!
                double buzz = HabitDrawHelper.SmoothStep((elapsedSeconds - 1.85) / 0.25);
                double jx = Math.Sin(elapsedSeconds * 92.0) * _jitterAmp * buzz;
                double jy = Math.Cos(elapsedSeconds * 108.0) * (_jitterAmp * 0.75) * buzz;
                canvas.AmbientOffsetX = jx;
                canvas.AmbientOffsetY = jy - 4.0 * buzz;
                canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 76.0) * 6.5 * buzz;
                canvas.AmbientHorizontalScale = 1.0 + Math.Sin(elapsedSeconds * 84.0) * 0.04 * buzz;
                canvas.AmbientVerticalScale = 1.0 + Math.Cos(elapsedSeconds * 84.0) * 0.05 * buzz;
                canvas.OverrideArmTipPoint = new Point(124.0 + jx * 0.8, 108.0 + jy);
                canvas.OverrideLeftPupil = new Vector(Math.Sin(elapsedSeconds * 65.0) * 2.5, Math.Cos(elapsedSeconds * 58.0) * 2.5);
                canvas.OverrideRightPupil = new Vector(Math.Cos(elapsedSeconds * 61.0) * 2.5, Math.Sin(elapsedSeconds * 55.0) * 2.5);
                canvas.OverrideLeftBrowLift = -9.0 * buzz;
                canvas.OverrideRightBrowLift = -9.0 * buzz;
                canvas.AmbientSquintAmount = 0.0;
            }
            else
            {
                // Brief exhausted slump after crash
                double slump = Math.Sin(Math.Min(1.0, (elapsedSeconds - 3.95) / 1.05) * Math.PI);
                canvas.AmbientOffsetY = slump * 6.0;
                canvas.AmbientVerticalScale = 1.0 - slump * 0.08;
                canvas.AmbientSquintAmount = slump * 0.55;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(122.0, 126.0), _alpha);
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawCoffeeMug(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            double tilt = _elapsed < 1.85 ? -Math.Max(0.0, Math.Sin(_elapsed * Math.PI * 1.1)) * 28.0 : 0.0;
            Point c = new Point(armTip.X + 4.0, armTip.Y + 2.0);
            dc.PushTransform(new RotateTransform(tilt, c.X, c.Y));

            // Handle
            dc.DrawEllipse(null, HabitDrawHelper.FreezePen(_mugColor, 3.0), new Point(c.X + 10.5, c.Y + 1.0), 5.0, 6.2);
            dc.DrawEllipse(null, HabitDrawHelper.ThinOutlinePen, new Point(c.X + 10.5, c.Y + 1.0), 6.2, 7.2);
            // Mug body
            dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(_mugColor), HabitDrawHelper.DarkOutlinePen, new Rect(c.X - 10.0, c.Y - 10.0, 20.0, 22.0), 3.0, 3.0);
            // Dark coffee top rim
            dc.DrawEllipse(HabitDrawHelper.FreezeBrush(Color.FromRgb(78, 44, 22)), HabitDrawHelper.ThinOutlinePen, new Point(c.X, c.Y - 9.0), 9.0, 2.8);
            // Novelty label
            Color inkCol = (_mugColor.R + _mugColor.G + _mugColor.B) > 420 ? Color.FromRgb(32, 34, 42) : Colors.White;
            HabitDrawHelper.DrawSmallText(dc, _label, new Point(c.X, c.Y + 2.0), 6.2, HabitDrawHelper.FreezeBrush(inkCol));

            // Steam wisps while hot
            if (_elapsed < 2.2)
            {
                Pen steamPen = HabitDrawHelper.FreezePen(Color.FromArgb(145, 240, 245, 255), 1.35);
                for (int s = 0; s < 2; s++)
                {
                    double sx = c.X - 3.5 + s * 7.0;
                    double wave = Math.Sin(_elapsed * 6.0 + s * 2.1) * 3.0;
                    dc.DrawLine(steamPen, new Point(sx, c.Y - 13.0), new Point(sx + wave, c.Y - 22.0));
                }
            }

            dc.Pop();
            dc.Pop();
        }

        private void DrawCaffeineSparks(DrawingContext dc)
        {
            if (_elapsed < 1.95 || _elapsed > 3.95) return;
            Pen sparkPen = HabitDrawHelper.FreezePen(Color.FromRgb(255, 214, 36), 1.8);
            Pen outlinePen = HabitDrawHelper.FreezePen(Color.FromRgb(180, 102, 12), 2.8);
            for (int i = 0; i < 4; i++)
            {
                double ang = (i * Math.PI * 0.5) + Math.Sin(_elapsed * 18.0 + i) * 0.35;
                double r1 = 44.0 + (i % 2) * 8.0;
                Point p0 = new Point(88.0 + Math.Cos(ang) * r1, 86.0 + Math.Sin(ang) * r1);
                Point p1 = new Point(p0.X + Math.Cos(ang + 0.4) * 8.0, p0.Y + Math.Sin(ang + 0.4) * 8.0);
                Point p2 = new Point(p1.X + Math.Cos(ang - 0.35) * 9.0, p1.Y + Math.Sin(ang - 0.35) * 9.0);
                dc.DrawLine(outlinePen, p0, p1);
                dc.DrawLine(outlinePen, p1, p2);
                dc.DrawLine(sparkPen, p0, p1);
                dc.DrawLine(sparkPen, p1, p2);
            }
        }
    }

    // =========================================================================
    // 5. SNEAKY DOOMSCROLLING (Scrolling Phone & Panic-Hiding It)
    // =========================================================================
    public sealed class DoomscrollPhoneHabit : IAmbientHabit
    {
        private Color[] _feedColors = Array.Empty<Color>();
        private double _scrollSpeed = 4.2;
        private double _elapsed;
        private double _phoneAlpha;

        public string Id => "DoomscrollPhone";
        public double DurationSeconds => 5.2;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            Color[][] palettes =
            {
                new[] { Color.FromRgb(74, 198, 255), Color.FromRgb(255, 76, 152), Color.FromRgb(168, 112, 255) },
                new[] { Color.FromRgb(82, 236, 156), Color.FromRgb(255, 214, 64), Color.FromRgb(74, 178, 255) },
                new[] { Color.FromRgb(255, 134, 72), Color.FromRgb(255, 86, 118), Color.FromRgb(112, 214, 255) }
            };
            _feedColors = palettes[rng.Next(palettes.Length)];
            _scrollSpeed = 3.5 + rng.NextDouble() * 2.8;
            _elapsed = 0.0;
            _phoneAlpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawPhoneAndGlow;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            bool panicHide = elapsedSeconds >= 3.85;

            if (!panicHide)
            {
                double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.35);
                _phoneAlpha = enter;

                // Slouch lazily while scrolling, with a silent snort-laugh bounce mid-way!
                bool snortLaugh = elapsedSeconds > 2.20 && elapsedSeconds < 3.05;
                double laughBounce = snortLaugh ? Math.Abs(Math.Sin(elapsedSeconds * 18.0)) * 4.5 : 0.0;
                double thumbFlick = Math.Sin(elapsedSeconds * _scrollSpeed * Math.PI) * 3.5;

                canvas.AmbientTiltOffsetDeg = (11.0 + (snortLaugh ? -3.0 : 0.0)) * enter;
                canvas.AmbientOffsetY = (5.0 - laughBounce) * enter;
                canvas.AmbientVerticalScale = 1.0 - 0.04 * enter;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(112.0, 118.0 + thumbFlick), enter);
                canvas.OverrideLeftPupil = new Vector(4.2, 4.8);
                canvas.OverrideRightPupil = new Vector(3.8, 4.8);
                canvas.AmbientSquintAmount = (snortLaugh ? 0.58 : 0.22) * enter;
                canvas.OverrideLeftBrowLift = (snortLaugh ? -5.0 : 1.5) * enter;
                canvas.OverrideRightBrowLift = (snortLaugh ? -5.0 : 1.5) * enter;
            }
            else
            {
                // Suddenly panics as if caught slacking off, snaps bolt upright & hides phone!
                double hideT = HabitDrawHelper.SmoothStep((elapsedSeconds - 3.85) / 0.16);
                _phoneAlpha = 1.0 - hideT;
                double settle = elapsedSeconds > 4.65 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.65) / 0.55) : 1.0;

                canvas.AmbientTiltOffsetDeg = -3.0 * settle;
                canvas.AmbientOffsetY = -4.0 * Math.Sin(Math.Min(1.0, (elapsedSeconds - 3.85) / 0.30) * Math.PI);
                canvas.AmbientVerticalScale = 1.0 + 0.05 * settle;
                canvas.OverrideArmTipPoint = null;
                canvas.OverrideLeftPupil = new Vector(-2.5, -2.0);
                canvas.OverrideRightPupil = new Vector(-2.5, -2.0);
                canvas.AmbientSquintAmount = 0.0;
                canvas.OverrideLeftBrowLift = -7.0 * settle;
                canvas.OverrideRightBrowLift = -7.0 * settle;
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawPhoneAndGlow(DrawingContext dc, Point armTip)
        {
            if (_phoneAlpha <= 0.02) return;
            dc.PushOpacity(_phoneAlpha);

            int idx = ((int)(_elapsed * _scrollSpeed * 0.5)) % _feedColors.Length;
            Color glowCol = _feedColors[idx];

            // Subtle colored screen glow cast onto Clippy's face!
            RadialGradientBrush glow = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(95, glowCol.R, glowCol.G, glowCol.B), 0.0),
                    new GradientStop(Color.FromArgb(0, glowCol.R, glowCol.G, glowCol.B), 1.0)
                }
            };
            glow.Freeze();
            dc.DrawEllipse(glow, null, new Point(102.0, 96.0), 42.0, 38.0);

            // Sleek miniature smartphone tilted toward Clippy
            Point p = new Point(116.0, 120.0);
            dc.PushTransform(new RotateTransform(-20.0, p.X, p.Y));
            dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(26, 28, 34)), HabitDrawHelper.DarkOutlinePen, new Rect(p.X - 10.0, p.Y - 17.0, 20.0, 34.0), 3.5, 3.5);
            dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(glowCol), null, new Rect(p.X - 8.2, p.Y - 14.5, 16.4, 29.0), 2.0, 2.0);

            // Scrolling tiny feed cards inside screen
            double scrollOffset = (_elapsed * 32.0) % 14.0;
            Brush cardBrush = HabitDrawHelper.FreezeBrush(Color.FromArgb(185, 255, 255, 255));
            dc.DrawRoundedRectangle(cardBrush, null, new Rect(p.X - 6.5, p.Y - 12.0 + scrollOffset * 0.6, 13.0, 7.5), 1.5, 1.5);
            dc.DrawRoundedRectangle(cardBrush, null, new Rect(p.X - 6.5, p.Y - 2.0 + scrollOffset * 0.6, 13.0, 6.5), 1.5, 1.5);
            dc.Pop();

            dc.Pop();
        }
    }
}
