using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Clippy sneaks a few glugs from a random drink (frothy beer mug, red wine glass, or green bottle),
    /// turns rosy-cheeked and woozy, staggers wildly, topples flat left or right, and wobbles back up.
    /// </summary>
    public sealed class TipsyStaggerHabit : IAmbientHabit
    {
        public string Id => "TipsyStagger";
        public double DurationSeconds => 6.3;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point SipArmTip = new Point(108.0, 96.0);

        private static readonly SolidColorBrush MugGlassBrush;
        private static readonly SolidColorBrush AmberDrinkBrush;
        private static readonly SolidColorBrush RedWineBrush;
        private static readonly SolidColorBrush GreenBottleBrush;
        private static readonly SolidColorBrush FoamBrush;
        private static readonly Pen OutlinePen;
        private static readonly RadialGradientBrush BlushBrush;
        private static readonly SolidColorBrush BubbleBrush;
        private static readonly Pen BubbleOutlinePen;
        private static readonly SolidColorBrush StarBrush;

        private int _drinkProp; // 0 = frothy beer mug, 1 = wine glass, 2 = green bottle
        private double _fallDir = 1.0; // +1 topple right, -1 topple left
        private double _elapsed;
        private double _mugAlpha;
        private double _blushAlpha;
        private double _dizzyAlpha;

        static TipsyStaggerHabit()
        {
            MugGlassBrush = new SolidColorBrush(Color.FromArgb(195, 224, 240, 250));
            MugGlassBrush.Freeze();

            AmberDrinkBrush = new SolidColorBrush(Color.FromRgb(226, 152, 28));
            AmberDrinkBrush.Freeze();

            RedWineBrush = new SolidColorBrush(Color.FromRgb(148, 18, 44));
            RedWineBrush.Freeze();

            GreenBottleBrush = new SolidColorBrush(Color.FromRgb(42, 118, 56));
            GreenBottleBrush.Freeze();

            FoamBrush = new SolidColorBrush(Color.FromRgb(255, 252, 238));
            FoamBrush.Freeze();

            SolidColorBrush outline = new SolidColorBrush(Color.FromRgb(54, 46, 38));
            outline.Freeze();
            OutlinePen = new Pen(outline, 1.35);
            OutlinePen.Freeze();

            BlushBrush = new RadialGradientBrush(
                Color.FromArgb(165, 255, 96, 118),
                Color.FromArgb(0, 255, 96, 118));
            BlushBrush.Freeze();

            BubbleBrush = new SolidColorBrush(Color.FromArgb(120, 232, 248, 255));
            BubbleBrush.Freeze();

            SolidColorBrush bubRim = new SolidColorBrush(Color.FromArgb(180, 128, 172, 212));
            bubRim.Freeze();
            BubbleOutlinePen = new Pen(bubRim, 1.0);
            BubbleOutlinePen.Freeze();

            StarBrush = new SolidColorBrush(Color.FromRgb(255, 222, 64));
            StarBrush.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _drinkProp = rng.Next(3);
            _fallDir = rng.Next(2) == 0 ? 1.0 : -1.0;
            _elapsed = 0.0;
            _mugAlpha = 0.0;
            _blushAlpha = 0.0;
            _dizzyAlpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawDrinkAndBlush;
            canvas.AmbientWorldForegroundDrawer = DrawHiccupBubblesAndStars;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            if (elapsedSeconds < 1.55)
            {
                double enter = SmoothStep(elapsedSeconds / 0.30);
                double exitMug = elapsedSeconds > 1.25 ? 1.0 - SmoothStep((elapsedSeconds - 1.25) / 0.30) : 1.0;
                _mugAlpha = enter * exitMug;
                _blushAlpha = Math.Max(0.0, (elapsedSeconds - 0.65) / 0.90) * 0.65;
                _dizzyAlpha = 0.0;

                double glug = Math.Sin(elapsedSeconds * 13.0) * 0.5 + 0.5;
                canvas.OverrideArmTipPoint = Lerp(RestArmTip, new Point(SipArmTip.X, SipArmTip.Y - glug * 6.0), _mugAlpha);
                canvas.AmbientTiltOffsetDeg = (-15.0 - glug * 6.0) * _mugAlpha;
                canvas.AmbientSquintAmount = 0.70 * _mugAlpha;
                canvas.OverrideLeftBrowLift = -4.0 * _mugAlpha;
                canvas.OverrideRightBrowLift = -4.0 * _mugAlpha;
            }
            else if (elapsedSeconds < 3.45)
            {
                double local = elapsedSeconds - 1.55;
                double p = local / 1.90;
                _mugAlpha = 0.0;
                _blushAlpha = 0.65 + 0.35 * Math.Min(1.0, p * 2.0);
                _dizzyAlpha = 0.35;
                canvas.OverrideArmTipPoint = null;

                double amp = 14.0 + p * 22.0;
                double stagger = Math.Sin(local * 4.4) * _fallDir;
                canvas.AmbientTiltOffsetDeg = stagger * amp;
                canvas.AmbientOffsetX = stagger * (8.0 + p * 12.0);
                canvas.AmbientOffsetY = Math.Abs(stagger) * 4.0;
                canvas.AmbientSquintAmount = 0.44 + Math.Sin(local * 6.0) * 0.12;

                canvas.OverrideLeftPupil = new Vector(Math.Cos(local * 3.8) * 4.5, Math.Sin(local * 3.8) * 3.5);
                canvas.OverrideRightPupil = new Vector(Math.Cos(-local * 3.2 + 1.0) * 4.5, Math.Sin(-local * 3.2) * 3.5);
                canvas.OverrideLeftBrowLift = -5.0;
                canvas.OverrideRightBrowLift = 3.0;
                canvas.OverrideLeftBrowTilt = -12.0;
                canvas.OverrideRightBrowTilt = 14.0;
            }
            else if (elapsedSeconds < 4.95)
            {
                double local = elapsedSeconds - 3.45;
                _mugAlpha = 0.0;
                _blushAlpha = 1.0;
                _dizzyAlpha = 1.0;

                double fall = Math.Min(1.0, local / 0.42);
                double fallEased = fall * fall;
                double impactBounce = local > 0.42
                    ? Math.Sin((local - 0.42) * 16.0) * Math.Exp(-(local - 0.42) * 5.2) * 11.0
                    : 0.0;

                canvas.AmbientTiltOffsetDeg = _fallDir * (22.0 + (62.0 * fallEased) - impactBounce);
                canvas.AmbientOffsetX = _fallDir * (16.0 + 12.0 * fallEased);
                canvas.AmbientOffsetY = 4.0 + 26.0 * fallEased - Math.Abs(impactBounce) * 0.6;
                canvas.AmbientSquintAmount = 0.62;

                double swirl = local * 8.0;
                canvas.OverrideLeftPupil = new Vector(Math.Cos(swirl) * 5.0, Math.Sin(swirl) * 5.0);
                canvas.OverrideRightPupil = new Vector(Math.Cos(-swirl) * 5.0, Math.Sin(-swirl) * 5.0);
                canvas.OverrideLeftBrowLift = -4.0;
                canvas.OverrideRightBrowLift = 2.5;
            }
            else
            {
                double local = elapsedSeconds - 4.95;
                double p = SmoothStep(local / 1.15);
                double stay = 1.0 - p;
                _mugAlpha = 0.0;
                _blushAlpha = stay * 0.85;
                _dizzyAlpha = stay * 0.7;

                double wobble = Math.Sin(local * 12.0) * stay * 9.0;
                canvas.AmbientTiltOffsetDeg = _fallDir * 84.0 * stay + wobble;
                canvas.AmbientOffsetX = _fallDir * 28.0 * stay;
                canvas.AmbientOffsetY = 30.0 * stay;
                canvas.AmbientSquintAmount = 0.55 * stay;
                canvas.OverrideLeftPupil = stay > 0.15 ? new Vector(0.0, -2.0 * stay) : (Vector?)null;
                canvas.OverrideRightPupil = stay > 0.15 ? new Vector(0.0, -2.0 * stay) : (Vector?)null;
                canvas.OverrideLeftBrowLift = -3.0 * stay;
                canvas.OverrideRightBrowLift = -3.0 * stay;
                canvas.OverrideLeftBrowTilt = 0.0;
                canvas.OverrideRightBrowTilt = 0.0;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _mugAlpha = 0.0;
            _blushAlpha = 0.0;
            _dizzyAlpha = 0.0;
            canvas.AmbientForegroundDrawer = null;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawDrinkAndBlush(DrawingContext dc, Point armTip)
        {
            if (_blushAlpha > 0.02)
            {
                dc.PushOpacity(_blushAlpha);
                dc.DrawEllipse(BlushBrush, null, new Point(62.0, 94.0), 10.5, 6.2);
                dc.DrawEllipse(BlushBrush, null, new Point(111.0, 100.0), 10.5, 6.2);
                dc.Pop();
            }

            if (_mugAlpha > 0.02)
            {
                dc.PushOpacity(_mugAlpha);
                dc.PushTransform(new TranslateTransform(armTip.X + 4.0, armTip.Y - 2.0));
                dc.PushTransform(new RotateTransform(-42.0));

                if (_drinkProp == 0)
                {
                    // Frothy beer mug
                    dc.DrawRoundedRectangle(null, OutlinePen, new Rect(6.0, -6.0, 7.0, 11.0), 3.0, 3.0);
                    dc.DrawRoundedRectangle(MugGlassBrush, OutlinePen, new Rect(-8.0, -11.0, 15.0, 21.0), 2.5, 2.5);
                    dc.DrawRectangle(AmberDrinkBrush, null, new Rect(-6.5, -4.0, 12.0, 12.5));
                    dc.DrawEllipse(FoamBrush, OutlinePen, new Point(-3.5, -10.0), 4.6, 3.6);
                    dc.DrawEllipse(FoamBrush, OutlinePen, new Point(2.5, -10.5), 4.8, 3.8);
                }
                else if (_drinkProp == 1)
                {
                    // Fancy red wine glass
                    dc.DrawLine(OutlinePen, new Point(0.0, 2.0), new Point(0.0, 13.0));
                    dc.DrawLine(OutlinePen, new Point(-6.0, 13.0), new Point(6.0, 13.0));
                    dc.DrawEllipse(MugGlassBrush, OutlinePen, new Point(0.0, -5.0), 8.5, 8.5);
                    dc.DrawEllipse(RedWineBrush, null, new Point(0.0, -2.5), 6.8, 5.2);
                }
                else
                {
                    // Vintage green glass bottle with tiny paper label
                    dc.DrawRoundedRectangle(GreenBottleBrush, OutlinePen, new Rect(-6.5, -4.0, 13.0, 17.0), 3.0, 3.0);
                    dc.DrawRoundedRectangle(GreenBottleBrush, OutlinePen, new Rect(-3.2, -15.0, 6.4, 12.0), 1.5, 1.5);
                    dc.DrawRectangle(FoamBrush, OutlinePen, new Rect(-5.5, 1.0, 11.0, 7.0));
                }

                dc.Pop();
                dc.Pop();
            }
        }

        private void DrawHiccupBubblesAndStars(DrawingContext dc)
        {
            if (_elapsed > 1.35 && _elapsed < 5.40)
            {
                for (int i = 0; i < 3; i++)
                {
                    double period = 1.35;
                    double phase = ((_elapsed - 1.35) + i * 0.45) % period;
                    double p = phase / period;
                    double alpha = Math.Sin(p * Math.PI);
                    if (alpha <= 0.04) continue;

                    double bx = 104.0 + i * 11.0 + Math.Sin(p * 6.0 + i) * 6.0;
                    double by = 92.0 - p * 48.0;
                    double r = 3.2 + (i % 2) * 1.6;
                    dc.PushOpacity(alpha * 0.85);
                    dc.DrawEllipse(BubbleBrush, BubbleOutlinePen, new Point(bx, by), r, r);
                    dc.Pop();
                }
            }

            if (_dizzyAlpha > 0.15 && _elapsed > 3.65 && _elapsed < 5.65)
            {
                dc.PushOpacity(_dizzyAlpha);
                double baseA = _elapsed * 5.5;
                double starX = _fallDir > 0 ? 142.0 : 48.0;
                for (int i = 0; i < 3; i++)
                {
                    double a = baseA + i * (Math.PI * 2.0 / 3.0);
                    Point pt = new Point(starX + Math.Cos(a) * 20.0, 118.0 + Math.Sin(a) * 8.0);
                    dc.DrawEllipse(StarBrush, OutlinePen, pt, 3.8, 3.8);
                }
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
