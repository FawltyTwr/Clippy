using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    // =========================================================================
    // 11. COOL SHADES & "DEAL WITH IT" POSE
    // =========================================================================
    public sealed class CoolShadesHabit : IAmbientHabit
    {
        private int _style; // 0 = 8-bit pixel "Deal With It", 1 = gold aviators, 2 = hot pink heart shades, 3 = neon shutter shades
        private Color _shutterColor;
        private double _elapsed;
        private double _alpha;

        public string Id => "CoolShades";
        public double DurationSeconds => 4.6;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _style = rng.Next(4);
            Color[] shutters = { Color.FromRgb(42, 224, 246), Color.FromRgb(255, 76, 178), Color.FromRgb(142, 248, 62), Color.FromRgb(255, 214, 42) };
            _shutterColor = shutters[rng.Next(shutters.Length)];
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawShades;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.30);
            double exit = elapsedSeconds > 4.05 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.05) / 0.55) : 1.0;
            _alpha = enter * exit;

            double landed = HabitDrawHelper.SmoothStep((elapsedSeconds - 0.55) / 0.35) * exit;
            // Cocky swagger lean-back + smug single-brow lift!
            canvas.AmbientTiltOffsetDeg = (-11.0 + Math.Sin(elapsedSeconds * 3.0) * 2.0) * landed;
            canvas.AmbientOffsetY = -4.0 * landed;
            canvas.OverrideLeftBrowLift = 2.0 * landed;
            canvas.OverrideRightBrowLift = -6.5 * landed;
            canvas.OverrideRightBrowTilt = -10.0 * landed;

            if (elapsedSeconds > 1.2 && elapsedSeconds < 3.6)
            {
                // Cool little arm nudge adjusting the shades rim
                double adj = Math.Sin(Math.Min(1.0, (elapsedSeconds - 1.2) / 0.55) * Math.PI);
                canvas.OverrideArmTipPoint = adj > 0.05 ? HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(122.0, 84.0), adj) : (Point?)null;
            }
            else
            {
                canvas.OverrideArmTipPoint = null;
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawShades(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            // Drop smoothly from above onto Clippy's eyes!
            double drop = HabitDrawHelper.SmoothStep(_elapsed / 0.65);
            double yOff = (1.0 - drop) * -58.0;
            Point mid = new Point(87.0, 77.5 + yOff);

            dc.PushTransform(new RotateTransform(11.0, mid.X, mid.Y));

            if (_style == 0)
            {
                // 8-bit black pixel "Deal With It" shades
                Brush blk = HabitDrawHelper.FreezeBrush(Color.FromRgb(18, 20, 26));
                Brush glint = HabitDrawHelper.WhiteBrush;
                dc.DrawRectangle(blk, null, new Rect(mid.X - 33.0, mid.Y - 7.0, 66.0, 5.0));
                dc.DrawRectangle(blk, null, new Rect(mid.X - 31.0, mid.Y - 2.0, 25.0, 10.0));
                dc.DrawRectangle(blk, null, new Rect(mid.X + 6.0, mid.Y - 2.0, 25.0, 10.0));
                dc.DrawRectangle(blk, null, new Rect(mid.X - 27.0, mid.Y + 8.0, 17.0, 4.0));
                dc.DrawRectangle(blk, null, new Rect(mid.X + 10.0, mid.Y + 8.0, 17.0, 4.0));
                // Pixel glints
                dc.DrawRectangle(glint, null, new Rect(mid.X - 26.0, mid.Y - 1.0, 4.0, 4.0));
                dc.DrawRectangle(glint, null, new Rect(mid.X - 22.0, mid.Y + 3.0, 4.0, 4.0));
                dc.DrawRectangle(glint, null, new Rect(mid.X + 11.0, mid.Y - 1.0, 4.0, 4.0));
                dc.DrawRectangle(glint, null, new Rect(mid.X + 15.0, mid.Y + 3.0, 4.0, 4.0));
            }
            else if (_style == 1)
            {
                // Classic gold-rimmed mirrored aviators
                Pen gold = HabitDrawHelper.FreezePen(Color.FromRgb(236, 194, 62), 2.0);
                LinearGradientBrush lens = new LinearGradientBrush(Color.FromRgb(32, 46, 72), Color.FromRgb(106, 168, 224), 55.0);
                lens.Freeze();
                dc.DrawLine(gold, new Point(mid.X - 6.0, mid.Y - 4.0), new Point(mid.X + 6.0, mid.Y - 4.0));
                dc.DrawLine(gold, new Point(mid.X - 6.0, mid.Y - 8.5), new Point(mid.X + 6.0, mid.Y - 8.5));
                dc.DrawEllipse(lens, gold, new Point(mid.X - 18.0, mid.Y + 1.5), 14.5, 11.5);
                dc.DrawEllipse(lens, gold, new Point(mid.X + 18.0, mid.Y + 1.5), 14.5, 11.5);
                Pen streak = HabitDrawHelper.FreezePen(Color.FromArgb(145, 255, 255, 255), 2.4);
                dc.DrawLine(streak, new Point(mid.X - 24.0, mid.Y - 4.0), new Point(mid.X - 15.0, mid.Y + 6.0));
                dc.DrawLine(streak, new Point(mid.X + 12.0, mid.Y - 4.0), new Point(mid.X + 21.0, mid.Y + 6.0));
            }
            else if (_style == 2)
            {
                // Hot-pink retro heart-shaped shades!
                Brush pinkFrame = HabitDrawHelper.FreezeBrush(Color.FromRgb(255, 86, 174));
                Brush pinkLens = HabitDrawHelper.FreezeBrush(Color.FromRgb(126, 24, 84));
                dc.DrawLine(HabitDrawHelper.FreezePen(Color.FromRgb(255, 86, 174), 3.0), new Point(mid.X - 6.0, mid.Y - 2.0), new Point(mid.X + 6.0, mid.Y - 2.0));
                foreach (double sx in new[] { -18.0, 18.0 })
                {
                    Point hc = new Point(mid.X + sx, mid.Y + 1.0);
                    DrawHeart(dc, hc, 14.5, pinkFrame, HabitDrawHelper.ThinOutlinePen);
                    DrawHeart(dc, hc, 10.5, pinkLens, null);
                }
            }
            else
            {
                // Neon 80s horizontal shutter shades
                Brush frame = HabitDrawHelper.FreezeBrush(_shutterColor);
                dc.DrawRoundedRectangle(frame, HabitDrawHelper.DarkOutlinePen, new Rect(mid.X - 33.0, mid.Y - 9.0, 29.0, 19.0), 4.0, 4.0);
                dc.DrawRoundedRectangle(frame, HabitDrawHelper.DarkOutlinePen, new Rect(mid.X + 4.0, mid.Y - 9.0, 29.0, 19.0), 4.0, 4.0);
                dc.DrawRectangle(frame, null, new Rect(mid.X - 5.0, mid.Y - 4.0, 10.0, 4.0));
                Pen slatPen = HabitDrawHelper.FreezePen(Color.FromRgb(24, 28, 36), 2.1);
                for (int s = 0; s < 4; s++)
                {
                    double sy = mid.Y - 5.0 + s * 4.0;
                    dc.DrawLine(slatPen, new Point(mid.X - 30.0, sy), new Point(mid.X - 7.0, sy));
                    dc.DrawLine(slatPen, new Point(mid.X + 7.0, sy), new Point(mid.X + 30.0, sy));
                }
            }

            // Blinding cartoon sparkle glint off the corner of the shades!
            if (_elapsed > 0.95 && _elapsed < 3.65)
            {
                double glintPulse = Math.Max(0.0, Math.Sin((_elapsed - 0.95) * 4.5));
                if (glintPulse > 0.15)
                {
                    HabitDrawHelper.DrawFourPointStar(dc, new Point(mid.X + 27.0, mid.Y - 6.0), 10.0 * glintPulse, HabitDrawHelper.WhiteBrush, HabitDrawHelper.FreezePen(Color.FromRgb(255, 224, 96), 0.9));
                }
            }

            dc.Pop();
            dc.Pop();
        }

        private static void DrawHeart(DrawingContext dc, Point c, double s, Brush fill, Pen? pen)
        {
            StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext ctx = g.Open())
            {
                ctx.BeginFigure(new Point(c.X, c.Y + s * 0.78), true, true);
                ctx.BezierTo(new Point(c.X - s * 1.15, c.Y + s * 0.12), new Point(c.X - s * 0.95, c.Y - s * 0.88), new Point(c.X, c.Y - s * 0.25), true, false);
                ctx.BezierTo(new Point(c.X + s * 0.95, c.Y - s * 0.88), new Point(c.X + s * 1.15, c.Y + s * 0.12), new Point(c.X, c.Y + s * 0.78), true, false);
            }
            g.Freeze();
            dc.DrawGeometry(fill, pen, g);
        }
    }

    // =========================================================================
    // 12. GUILTY DOCUMENT MUNCHING (Eating Paper & Whistling Innocently)
    // =========================================================================
    public sealed class GuiltyPaperMunchHabit : IAmbientHabit
    {
        private static readonly string[] DocTitles = { "WORK", "MEMO", "TAXES", "TODO", "BUDGET" };
        private Color _paperTint;
        private string _title = "WORK";
        private double _elapsed;
        private double _paperAlpha;

        public string Id => "GuiltyPaperMunch";
        public double DurationSeconds => 5.3;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            Color[] tints = { Color.FromRgb(255, 255, 250), Color.FromRgb(255, 250, 212), Color.FromRgb(234, 246, 255) };
            _paperTint = tints[rng.Next(tints.Length)];
            _title = DocTitles[rng.Next(DocTitles.Length)];
            _elapsed = 0.0;
            _paperAlpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawChewedDocument;
            canvas.AmbientWorldForegroundDrawer = DrawInnocentWhistleNotes;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            if (elapsedSeconds < 2.55)
            {
                // Sneakily munching bites off the corner of an important document
                double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.35);
                _paperAlpha = enter;
                double chomp = Math.Abs(Math.Sin(elapsedSeconds * 11.0));
                canvas.AmbientVerticalScale = 1.0 - chomp * 0.055;
                canvas.AmbientHorizontalScale = 1.0 + chomp * 0.04;
                canvas.AmbientTiltOffsetDeg = (7.0 + chomp * 4.0) * enter;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(108.0, 114.0 - chomp * 6.0), enter);
                canvas.OverrideLeftPupil = new Vector(2.5, 4.0);
                canvas.OverrideRightPupil = new Vector(1.5, 4.0);
                canvas.AmbientSquintAmount = 0.25 * enter;
            }
            else if (elapsedSeconds < 3.35)
            {
                // CAUGHT!! Freezes wide-eyed mid-chew staring straight at you!
                _paperAlpha = 1.0;
                canvas.AmbientTiltOffsetDeg = 0.0;
                canvas.AmbientOffsetY = -4.0;
                canvas.OverrideArmTipPoint = new Point(108.0, 112.0);
                canvas.OverrideLeftPupil = new Vector(0.0, 0.0);
                canvas.OverrideRightPupil = new Vector(0.0, 0.0);
                canvas.AmbientSquintAmount = 0.0;
                canvas.OverrideLeftBrowLift = -9.0;
                canvas.OverrideRightBrowLift = -9.0;
            }
            else
            {
                // Rapidly hides chewed doc, gulps hard, and whistles innocently looking away!
                double hideT = HabitDrawHelper.SmoothStep((elapsedSeconds - 3.35) / 0.22);
                _paperAlpha = 1.0 - hideT;
                double outro = elapsedSeconds > 4.75 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.75) / 0.55) : 1.0;
                double whistleBob = Math.Sin((elapsedSeconds - 3.35) * 6.0) * 3.0 * outro;
                canvas.AmbientTiltOffsetDeg = (-5.0 + whistleBob) * outro;
                canvas.OverrideArmTipPoint = null;
                canvas.OverrideLeftPupil = new Vector(-4.5, -5.0);
                canvas.OverrideRightPupil = new Vector(-4.5, -5.0);
                canvas.OverrideLeftBrowLift = -3.0 * outro;
                canvas.OverrideRightBrowLift = -3.0 * outro;
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawChewedDocument(DrawingContext dc, Point armTip)
        {
            if (_paperAlpha <= 0.02) return;
            dc.PushOpacity(_paperAlpha);

            int bites = _elapsed < 0.85 ? 0 : (_elapsed < 1.55 ? 1 : (_elapsed < 2.15 ? 2 : 3));
            Rect doc = new Rect(90.0, 102.0, 32.0, 40.0);
            Geometry docGeo = new RectangleGeometry(doc, 1.5, 1.5);

            // Subtract literal chomped bite circles out of the upper-left corner of the document!
            if (bites >= 1) docGeo = Geometry.Combine(docGeo, new EllipseGeometry(new Point(doc.X + 4.0, doc.Y + 4.0), 8.5, 8.5), GeometryCombineMode.Exclude, null);
            if (bites >= 2) docGeo = Geometry.Combine(docGeo, new EllipseGeometry(new Point(doc.X + 12.0, doc.Y + 6.0), 9.0, 8.5), GeometryCombineMode.Exclude, null);
            if (bites >= 3) docGeo = Geometry.Combine(docGeo, new EllipseGeometry(new Point(doc.X + 6.0, doc.Y + 14.0), 9.5, 9.0), GeometryCombineMode.Exclude, null);
            docGeo.Freeze();

            dc.DrawGeometry(HabitDrawHelper.FreezeBrush(_paperTint), HabitDrawHelper.DarkOutlinePen, docGeo);

            // Printed lines + title on the remaining paper
            HabitDrawHelper.DrawSmallText(dc, _title, new Point(doc.X + 19.0, doc.Y + 19.0), 5.6, HabitDrawHelper.FreezeBrush(Color.FromRgb(186, 46, 46)));
            Pen linePen = HabitDrawHelper.FreezePen(Color.FromRgb(146, 156, 174), 1.0);
            dc.DrawLine(linePen, new Point(doc.X + 8.0, doc.Y + 26.0), new Point(doc.X + 27.0, doc.Y + 26.0));
            dc.DrawLine(linePen, new Point(doc.X + 8.0, doc.Y + 31.5), new Point(doc.X + 24.0, doc.Y + 31.5));
            dc.DrawLine(linePen, new Point(doc.X + 8.0, doc.Y + 36.5), new Point(doc.X + 26.0, doc.Y + 36.5));

            // Tiny falling paper crumbs while munching
            if (_elapsed > 0.7 && _elapsed < 2.55)
            {
                Brush crumb = HabitDrawHelper.FreezeBrush(_paperTint);
                for (int c = 0; c < 3; c++)
                {
                    double ct = (_elapsed * 2.4 + c * 0.33) % 1.0;
                    dc.DrawRectangle(crumb, HabitDrawHelper.ThinOutlinePen, new Point(84.0 + c * 7.0, 108.0 + ct * 34.0) is Point p ? new Rect(p.X, p.Y, 3.2, 2.8) : default);
                }
            }

            dc.Pop();
        }

        private void DrawInnocentWhistleNotes(DrawingContext dc)
        {
            if (_elapsed < 3.55 || _elapsed > 5.05) return;
            double t = (_elapsed - 3.55) / 1.50;
            for (int i = 0; i < 2; i++)
            {
                double nt = (t * 1.4 - i * 0.35);
                if (nt < 0.0 || nt > 1.0) continue;
                double alpha = Math.Sin(nt * Math.PI);
                Point p = new Point(74.0 - nt * 24.0, 96.0 - nt * 42.0 + Math.Sin(nt * 8.0) * 4.0);
                Brush b = HabitDrawHelper.FreezeBrush(Color.FromArgb((byte)(alpha * 225), 52, 134, 232));
                HabitDrawHelper.DrawSmallText(dc, i == 0 ? "♪" : "♫", p, 13.0, b);
            }
        }
    }

    // =========================================================================
    // 13. TINY TOOTHBRUSH SCRUB (Foamy Wire Polishing + Gleaming Sparkle)
    // =========================================================================
    public sealed class ToothbrushScrubHabit : IAmbientHabit
    {
        private Color _brushColor;
        private double _scrubSpeed = 24.0;
        private double _elapsed;
        private double _alpha;

        public string Id => "ToothbrushScrub";
        public double DurationSeconds => 5.0;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            Color[] colors = { Color.FromRgb(42, 206, 178), Color.FromRgb(255, 84, 152), Color.FromRgb(56, 156, 248), Color.FromRgb(142, 224, 52) };
            _brushColor = colors[rng.Next(colors.Length)];
            _scrubSpeed = 20.0 + rng.NextDouble() * 9.0;
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawToothbrushAndFoam;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.30);
            double exit = elapsedSeconds > 4.45 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.45) / 0.55) : 1.0;
            _alpha = enter * exit;

            if (elapsedSeconds < 2.95)
            {
                // Vigorously scrubbing his metallic wire with foamy toothpaste!
                double scrub = Math.Sin(elapsedSeconds * _scrubSpeed);
                double sweepY = 92.0 + Math.Sin(elapsedSeconds * 3.2) * 24.0;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(92.0 + scrub * 15.0, sweepY), _alpha);
                canvas.AmbientOffsetX = scrub * 2.2;
                canvas.AmbientTiltOffsetDeg = scrub * 4.0;
                canvas.AmbientSquintAmount = 0.32 * _alpha;
                canvas.OverrideLeftPupil = new Vector(scrub * 2.5, 3.0);
                canvas.OverrideRightPupil = new Vector(scrub * 2.5, 3.0);
            }
            else if (elapsedSeconds < 3.65)
            {
                // Leans sideways to spit off to the corner edge
                double lean = Math.Sin((elapsedSeconds - 2.95) / 0.70 * Math.PI);
                canvas.AmbientTiltOffsetDeg = -18.0 * lean;
                canvas.AmbientOffsetX = -8.0 * lean;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(122.0, 112.0), _alpha);
                canvas.AmbientSquintAmount = 0.50 * lean;
            }
            else
            {
                // Proud sparkling gleam pose!
                canvas.AmbientTiltOffsetDeg = 6.0 * _alpha;
                canvas.OverrideArmTipPoint = null;
                canvas.OverrideLeftBrowLift = -5.0 * _alpha;
                canvas.OverrideRightBrowLift = -5.0 * _alpha;
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawToothbrushAndFoam(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            if (_elapsed < 3.40)
            {
                // Neon toothbrush held by Clippy's arm
                dc.PushTransform(new RotateTransform(-18.0, armTip.X, armTip.Y));
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(_brushColor), HabitDrawHelper.DarkOutlinePen, new Rect(armTip.X - 18.0, armTip.Y - 3.0, 34.0, 6.0), 3.0, 3.0);
                // White bristles
                dc.DrawRoundedRectangle(HabitDrawHelper.WhiteBrush, HabitDrawHelper.ThinOutlinePen, new Rect(armTip.X - 17.0, armTip.Y - 8.5, 11.0, 6.0), 1.5, 1.5);
                dc.Pop();

                // Fluffy white toothpaste foam bubbles forming while scrubbing
                if (_elapsed > 0.35 && _elapsed < 3.10)
                {
                    double foam = Math.Min(1.0, (_elapsed - 0.35) / 1.0) * (1.0 - Math.Max(0.0, (_elapsed - 2.75) / 0.35));
                    Brush bubbleB = HabitDrawHelper.FreezeBrush(Color.FromArgb((byte)(220 * foam), 244, 252, 255));
                    Pen bubbleP = HabitDrawHelper.FreezePen(Color.FromArgb((byte)(170 * foam), 132, 212, 232), 0.9);
                    for (int b = 0; b < 7; b++)
                    {
                        double bx = 76.0 + (b % 3) * 11.0 + Math.Sin(_elapsed * 9.0 + b) * 4.0;
                        double by = 92.0 + (b / 3) * 12.0 + Math.Cos(_elapsed * 7.0 + b) * 3.0;
                        dc.DrawEllipse(bubbleB, bubbleP, new Point(bx, by), 4.0 + (b % 3) * 1.4, 3.8 + (b % 2) * 1.4);
                    }
                }
            }

            // Tiny flying foam spit arc to left edge
            if (_elapsed >= 3.10 && _elapsed < 3.60)
            {
                double st = (_elapsed - 3.10) / 0.50;
                Point sp = new Point(72.0 - st * 52.0, 102.0 - Math.Sin(st * Math.PI) * 14.0 + st * st * 28.0);
                dc.DrawEllipse(HabitDrawHelper.WhiteBrush, HabitDrawHelper.ThinOutlinePen, sp, 4.2, 3.2);
            }

            // Blinding clean sparkle stars at the end!
            if (_elapsed >= 3.65)
            {
                double pulse = Math.Sin((_elapsed - 3.65) / 1.35 * Math.PI);
                if (pulse > 0.05)
                {
                    Brush shine = HabitDrawHelper.WhiteBrush;
                    Pen gold = HabitDrawHelper.FreezePen(Color.FromRgb(126, 218, 255), 1.0);
                    HabitDrawHelper.DrawFourPointStar(dc, new Point(60.0, 56.0), 10.5 * pulse, shine, gold);
                    HabitDrawHelper.DrawFourPointStar(dc, new Point(116.0, 114.0), 8.5 * pulse, shine, gold);
                    HabitDrawHelper.DrawFourPointStar(dc, new Point(74.0, 134.0), 7.0 * pulse, shine, gold);
                }
            }

            dc.Pop();
        }
    }

    // =========================================================================
    // 14. MINI SHADOWBOXING (Tiny Boxing Gloves + Rare Self-Uppercut!)
    // =========================================================================
    public sealed class ShadowboxingHabit : IAmbientHabit
    {
        private Color _gloveMain;
        private Color _gloveHighlight;
        private bool _selfUppercut;
        private double _comboTempo = 11.0;
        private double _elapsed;
        private double _alpha;

        public string Id => "Shadowboxing";
        public double DurationSeconds => 5.0;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            (Color Main, Color Hi)[] gloves =
            {
                (Color.FromRgb(222, 34, 42), Color.FromRgb(255, 118, 118)),
                (Color.FromRgb(38, 108, 224), Color.FromRgb(124, 184, 255)),
                (Color.FromRgb(232, 178, 32), Color.FromRgb(255, 232, 126)),
                (Color.FromRgb(234, 62, 168), Color.FromRgb(255, 148, 212))
            };
            var pick = gloves[rng.Next(gloves.Length)];
            _gloveMain = pick.Main;
            _gloveHighlight = pick.Hi;
            _selfUppercut = rng.NextDouble() < 0.42;
            _comboTempo = 10.0 + rng.NextDouble() * 4.5;
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawBoxingGloves;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.30);
            double exit = elapsedSeconds > 4.45 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.45) / 0.55) : 1.0;
            _alpha = enter * exit;

            bool selfHit = _selfUppercut && elapsedSeconds >= 3.25;
            if (!selfHit)
            {
                // Bobs and weaves with fierce determined eyebrows!
                double bob = Math.Sin(elapsedSeconds * _comboTempo * 0.55);
                double jab = Math.Max(0.0, Math.Sin(elapsedSeconds * _comboTempo));
                canvas.AmbientOffsetX = bob * 9.0 * _alpha;
                canvas.AmbientOffsetY = (-Math.Abs(Math.Cos(elapsedSeconds * _comboTempo * 0.55)) * 7.0) * _alpha;
                canvas.AmbientTiltOffsetDeg = (bob * 10.0 - jab * 6.0) * _alpha;
                canvas.OverrideArmTipPoint = new Point(116.0 - jab * 34.0, 100.0 - jab * 10.0);
                canvas.AmbientSquintAmount = 0.42 * _alpha;
                canvas.OverrideLeftBrowLift = -4.5 * _alpha;
                canvas.OverrideRightBrowLift = -4.5 * _alpha;
                canvas.OverrideLeftBrowTilt = -16.0 * _alpha;
                canvas.OverrideRightBrowTilt = 16.0 * _alpha;
                canvas.OverrideLeftPupil = new Vector(-4.5, -0.5);
                canvas.OverrideRightPupil = new Vector(-4.5, -0.5);
            }
            else
            {
                // Accidentally uppercuts himself and wobbles dizzily!
                double since = elapsedSeconds - 3.25;
                double recoil = Math.Exp(-since * 3.8);
                canvas.AmbientOffsetY = -12.0 * recoil;
                canvas.AmbientTiltOffsetDeg = (22.0 * recoil + Math.Sin(since * 10.0) * 8.0) * _alpha;
                canvas.OverrideArmTipPoint = new Point(92.0, 96.0 - recoil * 14.0);
                canvas.OverrideLeftPupil = new Vector(Math.Cos(since * 12.0) * 4.0, Math.Sin(since * 12.0) * 4.0);
                canvas.OverrideRightPupil = new Vector(-Math.Cos(since * 12.0) * 4.0, -Math.Sin(since * 12.0) * 4.0);
                canvas.AmbientSquintAmount = 0.45 * _alpha;
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawBoxingGloves(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            bool selfHit = _selfUppercut && _elapsed >= 3.25;
            double jabL = selfHit ? 0.0 : Math.Max(0.0, Math.Sin(_elapsed * _comboTempo + Math.PI));
            double jabR = selfHit ? 0.0 : Math.Max(0.0, Math.Sin(_elapsed * _comboTempo));

            Point leftGlove = new Point(52.0 - jabL * 24.0, 104.0 - jabL * 12.0);
            Point rightGlove = selfHit ? new Point(88.0, 98.0) : new Point(armTip.X - 4.0, armTip.Y);

            // Speed-arc whoosh lines on fast jabs
            Pen whooshPen = HabitDrawHelper.FreezePen(Color.FromArgb(145, 255, 255, 255), 1.8);
            if (!selfHit && jabL > 0.65)
            {
                dc.DrawLine(whooshPen, new Point(leftGlove.X + 12.0, leftGlove.Y - 4.0), new Point(leftGlove.X + 28.0, leftGlove.Y - 4.0));
                dc.DrawLine(whooshPen, new Point(leftGlove.X + 12.0, leftGlove.Y + 4.0), new Point(leftGlove.X + 24.0, leftGlove.Y + 4.0));
            }
            if (!selfHit && jabR > 0.65)
            {
                dc.DrawLine(whooshPen, new Point(rightGlove.X + 12.0, rightGlove.Y - 3.0), new Point(rightGlove.X + 26.0, rightGlove.Y - 3.0));
            }

            DrawSingleGlove(dc, leftGlove, facingLeft: true);
            DrawSingleGlove(dc, rightGlove, facingLeft: !selfHit);

            if (selfHit && _elapsed < 3.65)
            {
                HabitDrawHelper.DrawFourPointStar(dc, new Point(88.0, 86.0), 15.0, HabitDrawHelper.FreezeBrush(Color.FromRgb(255, 224, 52)), HabitDrawHelper.ThinOutlinePen);
            }

            dc.Pop();
        }

        private void DrawSingleGlove(DrawingContext dc, Point c, bool facingLeft)
        {
            double dir = facingLeft ? -1.0 : 1.0;
            Brush main = HabitDrawHelper.FreezeBrush(_gloveMain);
            Brush hi = HabitDrawHelper.FreezeBrush(_gloveHighlight);
            // White wrist cuff
            dc.DrawRoundedRectangle(HabitDrawHelper.WhiteBrush, HabitDrawHelper.ThinOutlinePen, new Rect(c.X + (facingLeft ? 4.0 : -11.0), c.Y - 5.0, 7.0, 10.0), 2.0, 2.0);
            // Puffy boxing glove fist
            dc.DrawEllipse(main, HabitDrawHelper.DarkOutlinePen, new Point(c.X + dir * 2.0, c.Y), 10.5, 9.0);
            // Thumb tuck
            dc.DrawEllipse(main, HabitDrawHelper.ThinOutlinePen, new Point(c.X + dir * 1.0, c.Y + 6.5), 5.0, 3.8);
            // Gloss highlight
            dc.DrawEllipse(hi, null, new Point(c.X + dir * 4.0, c.Y - 3.2), 4.0, 2.2);
        }
    }

    // =========================================================================
    // 15. SHAKING A TINY MAGIC 8-BALL
    // =========================================================================
    public sealed class Magic8BallHabit : IAmbientHabit
    {
        private static readonly string[] BadAnswers = { "NO", "404", "RUN", "NOPE", "?!" };
        private string _answer = "NO";
        private bool _delighted;
        private double _elapsed;
        private double _alpha;

        public string Id => "Magic8Ball";
        public double DurationSeconds => 5.2;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _delighted = rng.NextDouble() < 0.25;
            _answer = _delighted ? "YES" : BadAnswers[rng.Next(BadAnswers.Length)];
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawEightBall;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.30);
            double exit = elapsedSeconds > 4.65 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.65) / 0.55) : 1.0;
            _alpha = enter * exit;

            bool shake1 = elapsedSeconds >= 0.35 && elapsedSeconds < 1.55;
            bool peek1 = elapsedSeconds >= 1.55 && elapsedSeconds < 2.55;
            bool shake2 = !_delighted && elapsedSeconds >= 2.55 && elapsedSeconds < 3.55;

            if (shake1 || shake2)
            {
                // Violent rattling shake!
                double mult = shake2 ? 1.45 : 1.0;
                double sx = Math.Sin(elapsedSeconds * 44.0) * 7.5 * mult;
                double sy = Math.Cos(elapsedSeconds * 50.0) * 6.5 * mult;
                canvas.OverrideArmTipPoint = new Point(116.0 + sx, 104.0 + sy);
                canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 28.0) * 8.0 * mult;
                canvas.AmbientOffsetX = sx * 0.35;
                canvas.OverrideLeftPupil = new Vector(4.2, 2.5);
                canvas.OverrideRightPupil = new Vector(4.2, 2.5);
                canvas.AmbientSquintAmount = shake2 ? 0.50 : 0.20;
                canvas.OverrideLeftBrowLift = shake2 ? -6.0 : -2.0;
                canvas.OverrideRightBrowLift = shake2 ? -6.0 : -2.0;
            }
            else if (peek1 || elapsedSeconds >= 3.55)
            {
                // Peers intently into the tiny blue triangle window, horrified or thrilled!
                canvas.OverrideArmTipPoint = _alpha > 0.04 ? HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(114.0, 102.0), _alpha) : (Point?)null;
                canvas.OverrideLeftPupil = new Vector(5.2, 3.0);
                canvas.OverrideRightPupil = new Vector(4.2, 3.0);

                if (_delighted)
                {
                    double hop = Math.Abs(Math.Sin(elapsedSeconds * 8.0)) * 5.0 * _alpha;
                    canvas.AmbientOffsetY = -hop;
                    canvas.AmbientTiltOffsetDeg = -6.0 * _alpha;
                    canvas.OverrideLeftBrowLift = -6.5 * _alpha;
                    canvas.OverrideRightBrowLift = -6.5 * _alpha;
                }
                else
                {
                    canvas.AmbientTiltOffsetDeg = -9.0 * _alpha;
                    canvas.AmbientOffsetY = -2.0 * _alpha;
                    canvas.OverrideLeftBrowLift = -9.5 * _alpha;
                    canvas.OverrideRightBrowLift = -9.5 * _alpha;
                    canvas.OverrideLeftBrowTilt = 14.0 * _alpha;
                    canvas.OverrideRightBrowTilt = -14.0 * _alpha;
                }
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawEightBall(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            Point c = new Point(armTip.X + 4.0, armTip.Y - 2.0);
            bool shaking = (_elapsed >= 0.35 && _elapsed < 1.55) || (!_delighted && _elapsed >= 2.55 && _elapsed < 3.55);

            // Rattle motion lines while shaking
            if (shaking)
            {
                Pen rattle = HabitDrawHelper.FreezePen(Color.FromArgb(170, 56, 64, 82), 1.4);
                dc.DrawArcLikeLine(rattle, new Point(c.X - 18.0, c.Y - 8.0), new Point(c.X - 18.0, c.Y + 8.0));
                dc.DrawArcLikeLine(rattle, new Point(c.X + 18.0, c.Y - 8.0), new Point(c.X + 18.0, c.Y + 8.0));
            }

            // Glossy black billiard 8-ball sphere
            RadialGradientBrush sphere = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.32, 0.28),
                RadiusX = 0.58,
                RadiusY = 0.58,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(98, 106, 124), 0.0),
                    new GradientStop(Color.FromRgb(26, 28, 36), 0.55),
                    new GradientStop(Color.FromRgb(10, 12, 16), 1.0)
                }
            };
            sphere.Freeze();
            dc.DrawEllipse(sphere, HabitDrawHelper.DarkOutlinePen, c, 15.0, 15.0);

            if (shaking || _elapsed < 1.55)
            {
                // Classic white circle with "8"
                dc.DrawEllipse(HabitDrawHelper.WhiteBrush, null, c, 7.2, 7.2);
                HabitDrawHelper.DrawSmallText(dc, "8", c, 9.5, HabitDrawHelper.DarkInkBrush);
            }
            else
            {
                // Flip over to reveal dark liquid window & floating blue answer triangle!
                dc.DrawEllipse(HabitDrawHelper.FreezeBrush(Color.FromRgb(14, 24, 52)), HabitDrawHelper.FreezePen(Color.FromRgb(78, 92, 118), 1.2), c, 9.2, 9.2);
                StreamGeometry tri = new StreamGeometry();
                using (StreamGeometryContext ctx = tri.Open())
                {
                    ctx.BeginFigure(new Point(c.X, c.Y - 6.8), true, true);
                    ctx.LineTo(new Point(c.X + 6.8, c.Y + 5.2), true, false);
                    ctx.LineTo(new Point(c.X - 6.8, c.Y + 5.2), true, false);
                }
                tri.Freeze();
                dc.DrawGeometry(HabitDrawHelper.FreezeBrush(Color.FromRgb(42, 118, 232)), null, tri);
                HabitDrawHelper.DrawSmallText(dc, _answer, new Point(c.X, c.Y + 1.5), 4.6, HabitDrawHelper.WhiteBrush);
            }

            dc.Pop();
        }
    }

    internal static class DrawingContextMiniExtensions
    {
        public static void DrawArcLikeLine(this DrawingContext dc, Pen pen, Point p0, Point p1)
        {
            dc.DrawLine(pen, p0, p1);
        }
    }
}
