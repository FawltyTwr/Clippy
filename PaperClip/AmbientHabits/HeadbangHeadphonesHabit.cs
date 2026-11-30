using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Pops on chunky retro 90s foam headphones (random neon/retro foam color &amp; random tempo:
    /// grunge nod, classic rock, or speed-metal!) with floating musical notes and head-bangs silently.
    /// </summary>
    public sealed class HeadbangHeadphonesHabit : IAmbientHabit
    {
        private static readonly (Color Light, Color Dark, Color Edge)[] FoamPalettes =
        {
            (Color.FromRgb(255, 172, 54), Color.FromRgb(204, 102, 18), Color.FromRgb(124, 58, 12)),   // 90s Walkman Orange
            (Color.FromRgb(255, 96, 192), Color.FromRgb(196, 28, 128), Color.FromRgb(112, 14, 72)),   // Neon 80s Pink
            (Color.FromRgb(64, 224, 208), Color.FromRgb(22, 146, 142), Color.FromRgb(12, 86, 86)),    // Retro Teal
            (Color.FromRgb(234, 246, 68), Color.FromRgb(176, 188, 18), Color.FromRgb(102, 112, 10)),  // Acid Yellow
            (Color.FromRgb(122, 168, 255), Color.FromRgb(42, 92, 198), Color.FromRgb(22, 48, 116))    // Electric Blue
        };

        public string Id => "HeadbangHeadphones";
        public double DurationSeconds => 5.2;

        private static readonly Point RestArmTip = new Point(118.5, 102.0);
        private static readonly Point RockArmLow = new Point(138.0, 114.0);
        private static readonly Point RockArmHigh = new Point(146.0, 72.0);

        private static readonly Pen BandOuterPen;
        private static readonly Pen BandHighlightPen;
        private static readonly SolidColorBrush ChromeSliderBrush;
        private static readonly Pen ChromeOutlinePen;
        private static readonly SolidColorBrush ShellBackBrush;

        private RadialGradientBrush _foamCupBrush = null!;
        private Pen _foamOutlinePen = null!;
        private SolidColorBrush _noteBrush = null!;
        private Pen _noteStemPen = null!;
        private double _beatRate = 2.28;
        private double _bangScale = 1.0;
        private double _elapsed;
        private double _wearAlpha;

        static HeadbangHeadphonesHabit()
        {
            SolidColorBrush bandDark = new SolidColorBrush(Color.FromRgb(42, 46, 56));
            bandDark.Freeze();
            BandOuterPen = new Pen(bandDark, 6.2)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            BandOuterPen.Freeze();

            SolidColorBrush bandHi = new SolidColorBrush(Color.FromArgb(165, 168, 178, 198));
            bandHi.Freeze();
            BandHighlightPen = new Pen(bandHi, 1.8)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            BandHighlightPen.Freeze();

            ChromeSliderBrush = new SolidColorBrush(Color.FromRgb(208, 214, 226));
            ChromeSliderBrush.Freeze();

            SolidColorBrush outline = new SolidColorBrush(Color.FromRgb(46, 50, 62));
            outline.Freeze();
            ChromeOutlinePen = new Pen(outline, 1.2);
            ChromeOutlinePen.Freeze();

            ShellBackBrush = new SolidColorBrush(Color.FromRgb(56, 60, 72));
            ShellBackBrush.Freeze();
        }

        public void Start(ClippyCanvas canvas, Random rng)
        {
            var pal = FoamPalettes[rng.Next(FoamPalettes.Length)];
            _foamCupBrush = new RadialGradientBrush(pal.Light, pal.Dark)
            {
                Center = new Point(0.38, 0.35),
                GradientOrigin = new Point(0.32, 0.30)
            };
            _foamCupBrush.Freeze();

            SolidColorBrush edgeBrush = new SolidColorBrush(pal.Edge);
            edgeBrush.Freeze();
            _foamOutlinePen = new Pen(edgeBrush, 1.4);
            _foamOutlinePen.Freeze();

            _noteBrush = new SolidColorBrush(pal.Dark);
            _noteBrush.Freeze();
            _noteStemPen = new Pen(_noteBrush, 1.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            _noteStemPen.Freeze();

            // Random music tempo: slow grunge nod, classic rock, or frantic speed-metal!
            int tempoMode = rng.Next(3);
            _beatRate = tempoMode == 0 ? 1.55 : (tempoMode == 1 ? 2.28 : 3.25);
            _bangScale = tempoMode == 0 ? 0.85 : (tempoMode == 1 ? 1.0 : 1.18);

            _elapsed = 0.0;
            _wearAlpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawRetroHeadphones;
            canvas.AmbientWorldForegroundDrawer = DrawFloatingMusicNotes;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            double grooveEnvelope;
            if (elapsedSeconds < 0.45)
            {
                double p = SmoothStep(elapsedSeconds / 0.45);
                _wearAlpha = p;
                grooveEnvelope = 0.0;
            }
            else if (elapsedSeconds > 4.65)
            {
                double p = SmoothStep((elapsedSeconds - 4.65) / 0.55);
                _wearAlpha = 1.0 - p;
                grooveEnvelope = 0.0;
            }
            else
            {
                _wearAlpha = 1.0;
                double fadeIn = SmoothStep((elapsedSeconds - 0.45) / 0.35);
                double fadeOut = elapsedSeconds > 4.25 ? 1.0 - SmoothStep((elapsedSeconds - 4.25) / 0.40) : 1.0;
                grooveEnvelope = fadeIn * fadeOut;
            }

            double beatPhase = (elapsedSeconds - 0.45) * _beatRate;
            double beatFrac = beatPhase - Math.Floor(beatPhase);
            double bang = Math.Pow(Math.Sin(beatFrac * Math.PI), 1.6);
            double altSide = ((int)Math.Floor(beatPhase) % 2 == 0) ? 1.0 : -1.0;

            canvas.AmbientOffsetY = (bang * 11.5 * _bangScale - 3.5) * grooveEnvelope;
            canvas.AmbientOffsetX = altSide * bang * 3.4 * _bangScale * grooveEnvelope;
            canvas.AmbientTiltOffsetDeg = (-10.0 + bang * 22.0 * altSide * _bangScale) * grooveEnvelope;
            canvas.AmbientVerticalScale = 1.0 - bang * 0.11 * grooveEnvelope;
            canvas.AmbientHorizontalScale = 1.0 + bang * 0.07 * grooveEnvelope;

            canvas.AmbientSquintAmount = (0.68 + bang * 0.22) * grooveEnvelope;
            canvas.OverrideLeftBrowLift = (-6.5 + bang * 5.0) * grooveEnvelope;
            canvas.OverrideRightBrowLift = (-6.5 + bang * 5.0) * grooveEnvelope;
            canvas.OverrideLeftBrowTilt = -9.0 * grooveEnvelope;
            canvas.OverrideRightBrowTilt = 9.0 * grooveEnvelope;

            if (grooveEnvelope > 0.05)
            {
                Point pumpTarget = Lerp(RockArmLow, RockArmHigh, 1.0 - bang);
                canvas.OverrideArmTipPoint = Lerp(RestArmTip, pumpTarget, grooveEnvelope);
            }
            else
            {
                canvas.OverrideArmTipPoint = null;
            }
        }

        public void Stop(ClippyCanvas canvas)
        {
            _wearAlpha = 0.0;
            canvas.AmbientForegroundDrawer = null;
            canvas.AmbientWorldForegroundDrawer = null;
        }

        private void DrawRetroHeadphones(DrawingContext dc, Point armTip)
        {
            if (_wearAlpha <= 0.02 || _foamCupBrush == null)
            {
                return;
            }

            double popOffsetY = (1.0 - _wearAlpha) * -22.0;

            dc.PushOpacity(_wearAlpha);
            dc.PushTransform(new TranslateTransform(0.0, popOffsetY));

            StreamGeometry band = new StreamGeometry();
            using (StreamGeometryContext ctx = band.Open())
            {
                ctx.BeginFigure(new Point(47.0, 74.0), isFilled: false, isClosed: false);
                ctx.BezierTo(new Point(45.0, 22.0), new Point(130.0, 22.0), new Point(127.0, 80.0), isStroked: true, isSmoothJoin: true);
            }
            band.Freeze();
            dc.DrawGeometry(null, BandOuterPen, band);

            dc.PushTransform(new TranslateTransform(0.0, -1.2));
            dc.DrawGeometry(null, BandHighlightPen, band);
            dc.Pop();

            DrawEarcup(dc, new Point(48.0, 76.0), tiltDeg: -10.0, isRight: false);
            DrawEarcup(dc, new Point(126.0, 82.0), tiltDeg: 10.0, isRight: true);

            dc.Pop();
            dc.Pop();
        }

        private void DrawEarcup(DrawingContext dc, Point center, double tiltDeg, bool isRight)
        {
            dc.PushTransform(new RotateTransform(tiltDeg, center.X, center.Y));

            double shellOffset = isRight ? 4.5 : -4.5;
            double foamOffset = isRight ? -2.5 : 2.5;

            dc.DrawRoundedRectangle(ChromeSliderBrush, ChromeOutlinePen, new Rect(center.X - 3.5, center.Y - 19.0, 7.0, 9.0), 2.0, 2.0);
            dc.DrawEllipse(ShellBackBrush, ChromeOutlinePen, new Point(center.X + shellOffset, center.Y), 7.2, 13.8);
            dc.DrawEllipse(_foamCupBrush, _foamOutlinePen, new Point(center.X + foamOffset, center.Y), 6.2, 12.6);

            dc.Pop();
        }

        private void DrawFloatingMusicNotes(DrawingContext dc)
        {
            if (_elapsed < 0.55 || _elapsed > 4.65 || _noteBrush == null)
            {
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                double period = 1.45;
                double phase = ((_elapsed - 0.55) + i * (period / 4.0)) % period;
                double p = phase / period;
                double alpha = Math.Sin(p * Math.PI);
                if (alpha <= 0.05) continue;

                bool rightSide = (i % 2 == 0);
                double baseX = rightSide ? 140.0 : 34.0;
                double driftX = (rightSide ? 1.0 : -1.0) * p * 18.0 + Math.Sin(p * Math.PI * 2.0 + i) * 5.0;
                double x = baseX + driftX;
                double y = 70.0 - p * 46.0;

                dc.PushOpacity(alpha * 0.88);
                if (i % 2 == 0)
                {
                    DrawSingleEighthNote(dc, new Point(x, y));
                }
                else
                {
                    DrawBeamedEighthNotes(dc, new Point(x, y));
                }
                dc.Pop();
            }
        }

        private void DrawSingleEighthNote(DrawingContext dc, Point head)
        {
            dc.DrawEllipse(_noteBrush, null, head, 3.6, 2.6);
            Point stemTop = new Point(head.X + 3.0, head.Y - 12.0);
            dc.DrawLine(_noteStemPen, new Point(head.X + 3.0, head.Y - 0.5), stemTop);

            StreamGeometry flag = new StreamGeometry();
            using (StreamGeometryContext ctx = flag.Open())
            {
                ctx.BeginFigure(stemTop, isFilled: false, isClosed: false);
                ctx.QuadraticBezierTo(new Point(stemTop.X + 6.0, stemTop.Y + 2.5), new Point(stemTop.X + 4.5, stemTop.Y + 7.5), isStroked: true, isSmoothJoin: true);
            }
            flag.Freeze();
            dc.DrawGeometry(null, _noteStemPen, flag);
        }

        private void DrawBeamedEighthNotes(DrawingContext dc, Point leftHead)
        {
            Point rightHead = new Point(leftHead.X + 9.0, leftHead.Y - 2.0);
            dc.DrawEllipse(_noteBrush, null, leftHead, 3.2, 2.4);
            dc.DrawEllipse(_noteBrush, null, rightHead, 3.2, 2.4);

            Point leftTop = new Point(leftHead.X + 2.6, leftHead.Y - 11.5);
            Point rightTop = new Point(rightHead.X + 2.6, rightHead.Y - 11.5);
            dc.DrawLine(_noteStemPen, new Point(leftHead.X + 2.6, leftHead.Y), leftTop);
            dc.DrawLine(_noteStemPen, new Point(rightHead.X + 2.6, rightHead.Y), rightTop);
            dc.DrawLine(_noteStemPen, leftTop, rightTop);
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
