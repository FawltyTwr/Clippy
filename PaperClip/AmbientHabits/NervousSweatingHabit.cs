using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Clippy looks around nervously while glossy cartoon blue sweat drops bead up and drip down
    /// his metallic wire, before he wipes his top arch with his wire arm.
    /// </summary>
    public sealed class NervousSweatingHabit : IAmbientHabit
    {
        public string Id => "NervousSweating";
        public double DurationSeconds => 4.9;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point ForeheadLeft = new Point(66.0, 44.0);
        private static readonly Point ForeheadRight = new Point(112.0, 46.0);

        private static readonly LinearGradientBrush SweatDropBrush;
        private static readonly Pen SweatOutlinePen;
        private static readonly SolidColorBrush GlintBrush;

        private double _elapsed;
        private double _flickSplashProgress = -1.0;
        private double _glanceDir = 1.0;
        private bool _waterfallMode;

        static NervousSweatingHabit()
        {
            SweatDropBrush = new LinearGradientBrush(
                Color.FromArgb(225, 168, 232, 255),
                Color.FromArgb(235, 58, 168, 238),
                new Point(0.25, 0.1),
                new Point(0.8, 0.95));
            SweatDropBrush.Freeze();

            SolidColorBrush rim = new SolidColorBrush(Color.FromArgb(215, 28, 92, 148));
            rim.Freeze();
            SweatOutlinePen = new Pen(rim, 1.15);
            SweatOutlinePen.Freeze();

            GlintBrush = new SolidColorBrush(Color.FromArgb(235, 255, 255, 255));
            GlintBrush.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _elapsed = 0.0;
            _flickSplashProgress = -1.0;
            _glanceDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _waterfallMode = rng.Next(3) == 0;
            canvas.AmbientWorldForegroundDrawer = DrawSweatDrops;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            double fadeIn = SmoothStep(elapsedSeconds / 0.35);
            double fadeOut = elapsedSeconds > 4.35 ? 1.0 - SmoothStep((elapsedSeconds - 4.35) / 0.55) : 1.0;
            double env = fadeIn * fadeOut;

            // Paranoid darting glances left, right, up, and side-to-side
            double lookX;
            double lookY;
            if (elapsedSeconds < 0.95)
            {
                lookX = -6.2 * _glanceDir;
                lookY = -0.8;
            }
            else if (elapsedSeconds < 1.85)
            {
                lookX = 6.2 * _glanceDir;
                lookY = -0.6;
            }
            else if (elapsedSeconds < 2.65)
            {
                lookX = -5.4 * _glanceDir;
                lookY = 1.4;
            }
            else if (elapsedSeconds < 3.85)
            {
                // Watching himself wipe his brow nervously
                lookX = 1.5;
                lookY = -4.2;
            }
            else
            {
                // Relieved sigh look
                lookX = 0.0;
                lookY = 1.2;
            }

            canvas.OverrideLeftPupil = new Vector(lookX * env, lookY * env);
            canvas.OverrideRightPupil = new Vector(lookX * env, lookY * env);

            // Anxious inverted-V eyebrows + subtle tense quiver before the brow wipe
            double anxiety = elapsedSeconds < 3.65 ? env : env * 0.35;
            canvas.OverrideLeftBrowLift = -4.5 * anxiety;
            canvas.OverrideRightBrowLift = -4.5 * anxiety;
            canvas.OverrideLeftBrowTilt = -16.0 * anxiety;
            canvas.OverrideRightBrowTilt = 16.0 * anxiety;
            canvas.AmbientOffsetX = Math.Sin(elapsedSeconds * 36.0) * 1.1 * anxiety;
            canvas.AmbientTiltOffsetDeg = (lookX * 0.55) * anxiety;

            // Act 2: Wipe sweat off his top wire "forehead" with his outer arm and flick droplets away
            if (elapsedSeconds >= 2.65 && elapsedSeconds < 3.05)
            {
                double p = SmoothStep((elapsedSeconds - 2.65) / 0.40);
                canvas.OverrideArmTipPoint = Lerp(RestArmTip, ForeheadLeft, p);
                canvas.AmbientSquintAmount = 0.35 * p;
            }
            else if (elapsedSeconds >= 3.05 && elapsedSeconds < 3.65)
            {
                double p = SmoothStep((elapsedSeconds - 3.05) / 0.60);
                canvas.OverrideArmTipPoint = Lerp(ForeheadLeft, ForeheadRight, p);
                canvas.AmbientSquintAmount = 0.35;
                if (p > 0.72 && _flickSplashProgress < 0.0)
                {
                    _flickSplashProgress = 0.0;
                }
            }
            else if (elapsedSeconds >= 3.65 && elapsedSeconds < 4.25)
            {
                double p = SmoothStep((elapsedSeconds - 3.65) / 0.60);
                canvas.OverrideArmTipPoint = Lerp(ForeheadRight, RestArmTip, p);
                canvas.AmbientSquintAmount = 0.35 * (1.0 - p);
                // Relieved little exhale dip
                canvas.AmbientOffsetY = Math.Sin(p * Math.PI) * 4.5;
            }
            else
            {
                canvas.OverrideArmTipPoint = null;
                canvas.AmbientSquintAmount = 0.0;
                canvas.AmbientOffsetY = 0.0;
            }

            if (_flickSplashProgress >= 0.0)
            {
                _flickSplashProgress += dt * 1.85;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _flickSplashProgress = -1.0;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawSweatDrops(DrawingContext dc)
        {
            // 3 staggered glossy cartoon sweat beads forming on Clippy's upper wire and sliding down
            DrawSlidingSweatDrop(dc, startTime: 0.20, duration: 1.55, startX: 60.0, startY: 54.0, dropDist: 62.0, scale: 1.05);
            DrawSlidingSweatDrop(dc, startTime: 0.85, duration: 1.50, startX: 112.0, startY: 50.0, dropDist: 58.0, scale: 0.92);
            DrawSlidingSweatDrop(dc, startTime: 1.45, duration: 1.40, startX: 78.0, startY: 38.0, dropDist: 44.0, scale: 0.85);
            DrawSlidingSweatDrop(dc, startTime: 2.05, duration: 1.35, startX: 118.0, startY: 64.0, dropDist: 56.0, scale: 1.00);
            if (_waterfallMode)
            {
                DrawSlidingSweatDrop(dc, startTime: 0.50, duration: 1.35, startX: 92.0, startY: 36.0, dropDist: 66.0, scale: 1.15);
                DrawSlidingSweatDrop(dc, startTime: 1.15, duration: 1.30, startX: 55.0, startY: 74.0, dropDist: 58.0, scale: 0.95);
                DrawSlidingSweatDrop(dc, startTime: 1.75, duration: 1.35, startX: 120.0, startY: 42.0, dropDist: 64.0, scale: 1.10);
            }

            // Little spray of flung sweat droplets when his arm sweeps off his forehead!
            if (_flickSplashProgress >= 0.0 && _flickSplashProgress < 1.0)
            {
                double p = _flickSplashProgress;
                double alpha = 1.0 - p;
                dc.PushOpacity(alpha);
                for (int i = 0; i < 4; i++)
                {
                    double angle = -0.55 + i * 0.32;
                    double x = 118.0 + Math.Cos(angle) * p * (34.0 + i * 7.0);
                    double y = 46.0 + Math.Sin(angle) * p * 26.0 + p * p * 38.0;
                    dc.DrawEllipse(SweatDropBrush, null, new Point(x, y), 2.5 - p * 0.8, 2.0 - p * 0.6);
                }
                dc.Pop();
            }
        }

        private void DrawSlidingSweatDrop(DrawingContext dc, double startTime, double duration, double startX, double startY, double dropDist, double scale)
        {
            if (_elapsed < startTime || _elapsed > startTime + duration)
            {
                return;
            }

            double p = (_elapsed - startTime) / duration;
            // Bead swells in place first, then accelerates downward with gravity
            double swell = Math.Min(1.0, p / 0.28);
            double slide = p < 0.28 ? 0.0 : Math.Pow((p - 0.28) / 0.72, 1.75);
            double fade = p > 0.80 ? Math.Max(0.0, 1.0 - (p - 0.80) / 0.20) : 1.0;
            if (fade <= 0.02) return;

            double r = 4.8 * scale * (0.45 + 0.55 * swell);
            double cx = startX + Math.Sin(p * Math.PI * 2.0) * 1.6;
            double cy = startY + slide * dropDist;

            dc.PushOpacity(fade);

            StreamGeometry drop = new StreamGeometry();
            using (StreamGeometryContext ctx = drop.Open())
            {
                Point tip = new Point(cx, cy - r * 1.95);
                ctx.BeginFigure(tip, isFilled: true, isClosed: true);
                ctx.BezierTo(
                    new Point(cx + r * 0.95, cy - r * 0.4),
                    new Point(cx + r * 1.15, cy + r * 0.95),
                    new Point(cx, cy + r * 1.05),
                    isStroked: true,
                    isSmoothJoin: true);
                ctx.BezierTo(
                    new Point(cx - r * 1.15, cy + r * 0.95),
                    new Point(cx - r * 0.95, cy - r * 0.4),
                    tip,
                    isStroked: true,
                    isSmoothJoin: true);
            }
            drop.Freeze();
            dc.DrawGeometry(SweatDropBrush, SweatOutlinePen, drop);
            dc.DrawEllipse(GlintBrush, null, new Point(cx - r * 0.30, cy + r * 0.08), r * 0.24, r * 0.34);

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
