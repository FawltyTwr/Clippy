using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Clippy pops on a random-colored wig (blonde bob, ginger curls, neon pink punk mohawk,
    /// 70s brown disco afro, or powdered white barrister wig), admires himself with a sassy head flip, and takes it off.
    /// </summary>
    public sealed class RandomWigHabit : IAmbientHabit
    {
        private enum WigStyle
        {
            BlondeBob = 0,
            GingerCurls = 1,
            NeonPinkMohawk = 2,
            DiscoAfro = 3,
            BarristerPowdered = 4
        }

        public string Id => "RandomWig";
        public double DurationSeconds => 5.0;

        private WigStyle _style = WigStyle.BlondeBob;
        private double _elapsed;
        private double _wearAlpha;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _style = (WigStyle)rng.Next(5);
            _elapsed = 0.0;
            _wearAlpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawWig;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            if (elapsedSeconds < 0.50)
            {
                _wearAlpha = SmoothStep(elapsedSeconds / 0.50);
            }
            else if (elapsedSeconds > 4.40)
            {
                _wearAlpha = 1.0 - SmoothStep((elapsedSeconds - 4.40) / 0.60);
            }
            else
            {
                _wearAlpha = 1.0;
            }

            if (elapsedSeconds < 0.50 || elapsedSeconds > 4.40)
            {
                canvas.AmbientTiltOffsetDeg = 0.0;
                canvas.OverrideLeftPupil = null;
                canvas.OverrideRightPupil = null;
                canvas.OverrideLeftBrowLift = null;
                canvas.OverrideRightBrowLift = null;
                return;
            }

            double local = elapsedSeconds - 0.50;
            // Sassy model poses admiring his fabulous new hair: look left, look right, proud hair-flip!
            if (local < 1.30)
            {
                double p = SmoothStep(local / 0.55);
                canvas.AmbientTiltOffsetDeg = -10.5 * p;
                canvas.OverrideLeftPupil = new Vector(-4.5 * p, -3.5 * p);
                canvas.OverrideRightPupil = new Vector(-4.5 * p, -3.5 * p);
                canvas.OverrideLeftBrowLift = -5.5 * p;
                canvas.OverrideRightBrowLift = -2.0 * p;
            }
            else if (local < 2.65)
            {
                double p = SmoothStep((local - 1.30) / 0.55);
                canvas.AmbientTiltOffsetDeg = -10.5 + 22.0 * p;
                canvas.OverrideLeftPupil = new Vector(-4.5 + 9.0 * p, -3.5);
                canvas.OverrideRightPupil = new Vector(-4.5 + 9.0 * p, -3.5);
                canvas.OverrideLeftBrowLift = -2.0;
                canvas.OverrideRightBrowLift = -6.0;
            }
            else
            {
                // Sassy little hair-flip bounce straight toward the user!
                double p = Math.Min(1.0, (local - 2.65) / 1.25);
                double flip = Math.Sin(p * Math.PI * 2.0) * Math.Exp(-p * 1.4);
                canvas.AmbientTiltOffsetDeg = 11.5 * (1.0 - SmoothStep(p / 0.45)) + flip * 14.0;
                canvas.AmbientOffsetY = -Math.Abs(flip) * 5.0;
                canvas.OverrideLeftPupil = new Vector(0.0, -1.5);
                canvas.OverrideRightPupil = new Vector(0.0, -1.5);
                canvas.OverrideLeftBrowLift = -6.0 * (1.0 - p * 0.5);
                canvas.OverrideRightBrowLift = -6.0 * (1.0 - p * 0.5);
                canvas.AmbientSquintAmount = p > 0.3 && p < 0.7 ? 0.22 : 0.0;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _wearAlpha = 0.0;
            canvas.AmbientForegroundDrawer = null;
        }

        private void DrawWig(DrawingContext dc, Point armTip)
        {
            if (_wearAlpha <= 0.02)
            {
                return;
            }

            double dropY = (1.0 - _wearAlpha) * -28.0;
            dc.PushOpacity(_wearAlpha);
            dc.PushTransform(new TranslateTransform(0.0, dropY));

            switch (_style)
            {
                case WigStyle.BlondeBob:
                    DrawBlondeBob(dc);
                    break;
                case WigStyle.GingerCurls:
                    DrawGingerCurls(dc);
                    break;
                case WigStyle.NeonPinkMohawk:
                    DrawNeonPinkMohawk(dc);
                    break;
                case WigStyle.DiscoAfro:
                    DrawDiscoAfro(dc);
                    break;
                case WigStyle.BarristerPowdered:
                    DrawBarristerWig(dc);
                    break;
            }

            dc.Pop();
            dc.Pop();
        }

        private static void DrawBlondeBob(DrawingContext dc)
        {
            LinearGradientBrush blonde = new LinearGradientBrush(
                Color.FromRgb(255, 232, 118),
                Color.FromRgb(212, 162, 42),
                new Point(0.2, 0.0),
                new Point(0.8, 1.0));
            blonde.Freeze();
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(138, 98, 22), 1.5);

            // Sleek side-parted blonde bob framing Clippy's top arch without blocking his eyes!
            StreamGeometry hair = new StreamGeometry();
            using (StreamGeometryContext ctx = hair.Open())
            {
                ctx.BeginFigure(new Point(47.0, 68.0), isFilled: true, isClosed: true);
                ctx.BezierTo(new Point(42.0, 26.0), new Point(70.0, 14.0), new Point(92.0, 16.0), isStroked: true, isSmoothJoin: true);
                ctx.BezierTo(new Point(118.0, 18.0), new Point(132.0, 42.0), new Point(126.0, 74.0), isStroked: true, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(118.0, 56.0), new Point(108.0, 44.0), isStroked: true, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(86.0, 34.0), new Point(62.0, 46.0), isStroked: true, isSmoothJoin: true);
                ctx.QuadraticBezierTo(new Point(54.0, 56.0), new Point(47.0, 68.0), isStroked: true, isSmoothJoin: true);
            }
            hair.Freeze();
            dc.DrawGeometry(blonde, outline, hair);

            // Glossy hair shine streak
            Pen shine = ClippyCanvas.CreateFrozenPen(Color.FromArgb(175, 255, 252, 215), 3.0);
            StreamGeometry glint = new StreamGeometry();
            using (StreamGeometryContext ctx = glint.Open())
            {
                ctx.BeginFigure(new Point(64.0, 28.0), isFilled: false, isClosed: false);
                ctx.QuadraticBezierTo(new Point(86.0, 21.0), new Point(108.0, 29.0), isStroked: true, isSmoothJoin: true);
            }
            glint.Freeze();
            dc.DrawGeometry(null, shine, glint);
        }

        private static void DrawGingerCurls(DrawingContext dc)
        {
            RadialGradientBrush ginger = new RadialGradientBrush(
                Color.FromRgb(244, 128, 42),
                Color.FromRgb(176, 66, 16));
            ginger.Freeze();
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(112, 38, 10), 1.35);

            Point[] puffs =
            {
                new Point(54.0, 44.0), new Point(64.0, 30.0), new Point(80.0, 22.0),
                new Point(97.0, 24.0), new Point(112.0, 34.0), new Point(120.0, 48.0),
                new Point(72.0, 34.0), new Point(92.0, 33.0), new Point(106.0, 41.0)
            };
            double[] radii = { 11.5, 13.0, 14.5, 14.0, 13.0, 11.0, 11.5, 11.5, 10.5 };

            for (int i = 0; i < puffs.Length; i++)
            {
                dc.DrawEllipse(ginger, outline, puffs[i], radii[i], radii[i] * 0.90);
            }
        }

        private static void DrawNeonPinkMohawk(DrawingContext dc)
        {
            LinearGradientBrush pink = new LinearGradientBrush(
                Color.FromRgb(255, 68, 198),
                Color.FromRgb(192, 14, 124),
                new Point(0.5, 0.0),
                new Point(0.5, 1.0));
            pink.Freeze();
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(98, 8, 66), 1.45);

            // Dramatic spiky punk mohawk crest along the top arch!
            StreamGeometry spikes = new StreamGeometry();
            using (StreamGeometryContext ctx = spikes.Open())
            {
                ctx.BeginFigure(new Point(64.0, 42.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(52.0, 22.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(71.0, 31.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(72.0, 8.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(86.0, 25.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(95.0, 5.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(101.0, 27.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(118.0, 14.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(111.0, 38.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(124.0, 34.0), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(112.0, 46.0), isStroked: true, isSmoothJoin: false);
                ctx.QuadraticBezierTo(new Point(88.0, 35.0), new Point(64.0, 42.0), isStroked: true, isSmoothJoin: true);
            }
            spikes.Freeze();
            dc.DrawGeometry(pink, outline, spikes);
        }

        private static void DrawDiscoAfro(DrawingContext dc)
        {
            RadialGradientBrush afro = new RadialGradientBrush(
                Color.FromRgb(106, 68, 42),
                Color.FromRgb(48, 28, 16))
            {
                Center = new Point(0.42, 0.35),
                GradientOrigin = new Point(0.38, 0.30)
            };
            afro.Freeze();
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(28, 16, 10), 1.5);

            // Big glorious fluffy round 70s disco afro perched proudly atop his head!
            Point center = new Point(88.0, 29.0);
            dc.DrawEllipse(afro, outline, center, 40.0, 26.0);
            for (int i = 0; i < 10; i++)
            {
                double a = Math.PI + (i / 9.0) * Math.PI;
                Point bump = new Point(center.X + Math.Cos(a) * 34.0, center.Y + Math.Sin(a) * 20.0);
                dc.DrawEllipse(afro, null, bump, 11.5, 10.5);
            }
        }

        private static void DrawBarristerWig(DrawingContext dc)
        {
            LinearGradientBrush powdered = new LinearGradientBrush(
                Color.FromRgb(248, 248, 252),
                Color.FromRgb(198, 202, 214),
                new Point(0.3, 0.0),
                new Point(0.7, 1.0));
            powdered.Freeze();
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(118, 122, 138), 1.35);

            // Classic judicial curled crown + stacked side rolls!
            dc.DrawEllipse(powdered, outline, new Point(88.0, 29.0), 27.0, 14.0);
            // Left judicial side curls
            for (int i = 0; i < 3; i++)
            {
                dc.DrawRoundedRectangle(powdered, outline, new Rect(46.0 - i * 1.5, 36.0 + i * 10.0, 17.0, 10.5), 5.0, 5.0);
            }
            // Right judicial side curls
            for (int i = 0; i < 3; i++)
            {
                dc.DrawRoundedRectangle(powdered, outline, new Rect(111.0 + i * 1.5, 38.0 + i * 10.0, 17.0, 10.5), 5.0, 5.0);
            }
        }

        private static double SmoothStep(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
