using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.AmbientHabits
{
    // =========================================================================
    // 6. BUBBLEGUM BLOW & FACE-POP
    // =========================================================================
    public sealed class BubblegumPopHabit : IAmbientHabit
    {
        private Color _gumLight;
        private Color _gumDark;
        private bool _popsOnFace;
        private double _maxRadius = 29.0;
        private double _elapsed;

        public string Id => "BubblegumPop";
        public double DurationSeconds => 5.3;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            (Color Light, Color Dark)[] flavors =
            {
                (Color.FromRgb(255, 146, 202), Color.FromRgb(226, 62, 142)), // Classic pink
                (Color.FromRgb(126, 224, 255), Color.FromRgb(42, 148, 224)), // Blue raspberry
                (Color.FromRgb(146, 244, 152), Color.FromRgb(56, 182, 84)),  // Sour apple
                (Color.FromRgb(208, 146, 255), Color.FromRgb(132, 62, 212))  // Grape
            };
            var pick = flavors[rng.Next(flavors.Length)];
            _gumLight = pick.Light;
            _gumDark = pick.Dark;
            _popsOnFace = rng.NextDouble() < 0.80;
            _maxRadius = 25.0 + rng.NextDouble() * 8.0;
            _elapsed = 0.0;
            canvas.AmbientForegroundDrawer = DrawBubblegum;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;

            if (elapsedSeconds < 1.15)
            {
                // Chewing vigorously
                double chew = Math.Sin(elapsedSeconds * 19.0);
                canvas.AmbientVerticalScale = 1.0 + chew * 0.045;
                canvas.AmbientHorizontalScale = 1.0 - chew * 0.035;
                canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 5.0) * 4.0;
            }
            else if (elapsedSeconds < 3.05)
            {
                // Blowing giant bubble (lean back slightly, eyes stare down cross-eyed at the growing bubble!)
                double t = HabitDrawHelper.SmoothStep((elapsedSeconds - 1.15) / 1.90);
                canvas.AmbientTiltOffsetDeg = -6.0 * t;
                canvas.AmbientHorizontalScale = 1.0 + 0.06 * t;
                canvas.OverrideLeftPupil = new Vector(3.8 * t, 4.5 * t);
                canvas.OverrideRightPupil = new Vector(-3.8 * t, 4.2 * t);
                canvas.OverrideLeftBrowLift = -4.5 * t;
                canvas.OverrideRightBrowLift = -4.5 * t;
            }
            else if (_popsOnFace)
            {
                // POP!! Recoil shock + peeling sticky gum off his eyes with his wire arm!
                double sincePop = elapsedSeconds - 3.05;
                if (sincePop < 0.35)
                {
                    double shock = Math.Sin(sincePop / 0.35 * Math.PI);
                    canvas.AmbientOffsetY = -8.0 * shock;
                    canvas.AmbientTiltOffsetDeg = 12.0 * shock;
                    canvas.AmbientSquintAmount = 0.85;
                }
                else
                {
                    double peelT = Math.Min(1.0, (sincePop - 0.35) / 1.65);
                    double peelAlpha = 1.0 - HabitDrawHelper.SmoothStep(Math.Max(0.0, (elapsedSeconds - 4.75) / 0.55));
                    Point peelPt = new Point(84.0 + Math.Sin(elapsedSeconds * 10.0) * 16.0, 82.0 + peelT * 20.0);
                    canvas.OverrideArmTipPoint = peelAlpha > 0.04 ? HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, peelPt, peelAlpha) : (Point?)null;
                    canvas.AmbientSquintAmount = 0.55 * (1.0 - peelT);
                    canvas.AmbientTiltOffsetDeg = Math.Sin(elapsedSeconds * 7.0) * 6.0 * (1.0 - peelT);
                    canvas.OverrideLeftBrowLift = -3.0 * (1.0 - peelT);
                    canvas.OverrideRightBrowLift = 3.5 * (1.0 - peelT);
                }
            }
            else
            {
                // Rare clean deflation + smug look
                double t = HabitDrawHelper.SmoothStep((elapsedSeconds - 3.05) / 1.60);
                canvas.AmbientTiltOffsetDeg = (1.0 - t) * -5.0;
                canvas.OverrideLeftBrowLift = -3.0 * (1.0 - t);
                canvas.OverrideRightBrowLift = 3.5 * (1.0 - t);
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawBubblegum(DrawingContext dc, Point armTip)
        {
            if (_elapsed < 1.15) return;

            Point mouth = new Point(88.0, 102.0);
            if (_elapsed < 3.05)
            {
                double grow = HabitDrawHelper.SmoothStep((_elapsed - 1.15) / 1.90);
                double wobble = Math.Sin(_elapsed * 10.0) * 1.1 * grow;
                double r = 4.0 + grow * _maxRadius;
                DrawGlossyBubble(dc, new Point(mouth.X, mouth.Y - r * 0.25), r + wobble, r - wobble * 0.6);
            }
            else if (!_popsOnFace)
            {
                double shrink = 1.0 - HabitDrawHelper.SmoothStep((_elapsed - 3.05) / 1.35);
                if (shrink > 0.04)
                {
                    double r = 4.0 + shrink * _maxRadius;
                    DrawGlossyBubble(dc, new Point(mouth.X, mouth.Y - r * 0.25), r, r);
                }
            }
            else
            {
                double sincePop = _elapsed - 3.05;
                // Brief starburst pop ring right at pop moment
                if (sincePop < 0.28)
                {
                    double p = sincePop / 0.28;
                    Pen burstPen = HabitDrawHelper.FreezePen(_gumDark, 2.2 * (1.0 - p));
                    for (int i = 0; i < 8; i++)
                    {
                        double ang = i * Math.PI * 0.25;
                        Point p0 = new Point(mouth.X + Math.Cos(ang) * (16.0 + p * 12.0), mouth.Y - 8.0 + Math.Sin(ang) * (16.0 + p * 12.0));
                        Point p1 = new Point(mouth.X + Math.Cos(ang) * (24.0 + p * 22.0), mouth.Y - 8.0 + Math.Sin(ang) * (24.0 + p * 22.0));
                        dc.DrawLine(burstPen, p0, p1);
                    }
                }

                // Sticky pink gum splat plastered across Clippy's eyes, slowly peeled away
                double remain = 1.0 - HabitDrawHelper.SmoothStep(Math.Max(0.0, (sincePop - 0.55) / 1.45));
                if (remain > 0.03)
                {
                    dc.PushOpacity(remain);
                    Brush gumBrush = HabitDrawHelper.FreezeBrush(Color.FromArgb(228, _gumLight.R, _gumLight.G, _gumLight.B));
                    Pen gumPen = HabitDrawHelper.FreezePen(_gumDark, 1.3);

                    dc.DrawEllipse(gumBrush, gumPen, new Point(73.0, 79.0), 15.0, 12.0);
                    dc.DrawEllipse(gumBrush, gumPen, new Point(101.0, 84.0), 14.0, 11.5);
                    dc.DrawEllipse(gumBrush, gumPen, new Point(88.0, 95.0), 13.0, 10.5);
                    // Sticky stretchy strand pulled by Clippy's arm!
                    if (sincePop > 0.35)
                    {
                        dc.DrawLine(HabitDrawHelper.FreezePen(_gumLight, 4.5), new Point(92.0, 88.0), armTip);
                        dc.DrawLine(HabitDrawHelper.FreezePen(_gumDark, 1.2), new Point(92.0, 88.0), armTip);
                    }
                    dc.Pop();
                }
            }
        }

        private void DrawGlossyBubble(DrawingContext dc, Point center, double rx, double ry)
        {
            RadialGradientBrush fill = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.32, 0.28),
                RadiusX = 0.55,
                RadiusY = 0.55,
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(235, 255, 245, 252), 0.0),
                    new GradientStop(Color.FromArgb(220, _gumLight.R, _gumLight.G, _gumLight.B), 0.48),
                    new GradientStop(Color.FromArgb(235, _gumDark.R, _gumDark.G, _gumDark.B), 1.0)
                }
            };
            fill.Freeze();
            dc.DrawEllipse(fill, HabitDrawHelper.FreezePen(_gumDark, 1.3), center, rx, ry);
            dc.DrawEllipse(HabitDrawHelper.FreezeBrush(Color.FromArgb(190, 255, 255, 255)), null,
                new Point(center.X - rx * 0.32, center.Y - ry * 0.30), rx * 0.24, ry * 0.16);
        }
    }

    // =========================================================================
    // 7. JUGGLING TINY OFFICE SUPPLIES
    // =========================================================================
    public sealed class JugglingOfficeSuppliesHabit : IAmbientHabit
    {
        private int _propSet; // 0 = 3.5" floppies, 1 = pink/blue erasers, 2 = mini rubber ducks, 3 = mini staplers
        private bool _bonksHead;
        private double _speed = 1.0;
        private double _elapsed;
        private double _alpha;

        public string Id => "JugglingOfficeSupplies";
        public double DurationSeconds => 5.4;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _propSet = rng.Next(4);
            _bonksHead = rng.NextDouble() < 0.76;
            _speed = 0.92 + rng.NextDouble() * 0.32;
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientWorldForegroundDrawer = DrawJuggledProps;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.35);
            double exit = elapsedSeconds > 4.85 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.85) / 0.55) : 1.0;
            _alpha = enter * exit;

            bool bonked = _bonksHead && elapsedSeconds >= 3.55;
            if (!bonked)
            {
                // Speeds up smugly while juggling, eyes darting side-to-side tracking the arc
                double ramp = 1.0 + Math.Min(0.65, elapsedSeconds * 0.18);
                double phase = elapsedSeconds * 5.4 * _speed * ramp;
                canvas.AmbientTiltOffsetDeg = Math.Sin(phase) * 9.0 * _alpha;
                canvas.AmbientOffsetY = -Math.Abs(Math.Sin(phase)) * 4.5 * _alpha;
                canvas.OverrideLeftPupil = new Vector(Math.Sin(phase) * 5.2, -5.0);
                canvas.OverrideRightPupil = new Vector(Math.Sin(phase) * 5.2, -5.0);
                canvas.OverrideArmTipPoint = new Point(116.0 + Math.Cos(phase) * 14.0, 96.0 + Math.Sin(phase) * 12.0);
                canvas.OverrideLeftBrowLift = -3.5 * _alpha;
                canvas.OverrideRightBrowLift = -3.5 * _alpha;
            }
            else
            {
                // BONK!! Head-squish + spinning cross-eyed dizzy wobble!
                double sinceBonk = elapsedSeconds - 3.55;
                double squash = Math.Exp(-sinceBonk * 5.5) * Math.Sin(sinceBonk * 18.0);
                canvas.AmbientVerticalScale = 1.0 - Math.Abs(squash) * 0.16;
                canvas.AmbientHorizontalScale = 1.0 + Math.Abs(squash) * 0.14;
                canvas.AmbientTiltOffsetDeg = Math.Sin(sinceBonk * 9.0) * 12.0 * _alpha;
                canvas.OverrideLeftPupil = new Vector(Math.Cos(sinceBonk * 11.0) * 4.5, Math.Sin(sinceBonk * 11.0) * 4.5);
                canvas.OverrideRightPupil = new Vector(-Math.Cos(sinceBonk * 11.0) * 4.5, -Math.Sin(sinceBonk * 11.0) * 4.5);
                canvas.AmbientSquintAmount = 0.35 * _alpha;
                canvas.OverrideArmTipPoint = null;
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawJuggledProps(DrawingContext dc)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            bool bonked = _bonksHead && _elapsed >= 3.55;
            if (!bonked)
            {
                double ramp = 1.0 + Math.Min(0.65, _elapsed * 0.18);
                for (int i = 0; i < 3; i++)
                {
                    double t = (_elapsed * 1.18 * _speed * ramp + i / 3.0) % 1.0;
                    double ang = t * Math.PI * 2.0;
                    // Smooth figure-8 juggling cascade above Clippy's head
                    double x = 88.0 + Math.Sin(ang) * 42.0;
                    double y = 52.0 - Math.Abs(Math.Sin(ang)) * 36.0 + Math.Cos(ang * 2.0) * 6.0;
                    DrawSingleProp(dc, new Point(x, y), i, _elapsed * 320.0 + i * 110.0);
                }
            }
            else
            {
                double sinceBonk = _elapsed - 3.55;
                // Prop #0 bounces off Clippy's head while the other two tumble away
                for (int i = 0; i < 3; i++)
                {
                    double vx = (i == 0) ? 28.0 : (i == 1 ? -48.0 : 52.0);
                    double vy0 = (i == 0) ? -75.0 : -40.0;
                    double x = 88.0 + (i - 1) * 18.0 + vx * sinceBonk;
                    double y = 36.0 + vy0 * sinceBonk + 240.0 * sinceBonk * sinceBonk;
                    if (y < 178.0)
                    {
                        DrawSingleProp(dc, new Point(x, y), i, sinceBonk * 520.0 * (i == 1 ? -1 : 1));
                    }
                }

                // Spinning golden cartoon dizzy stars orbiting above his head!
                Brush starBrush = HabitDrawHelper.FreezeBrush(Color.FromRgb(255, 214, 42));
                Pen starPen = HabitDrawHelper.FreezePen(Color.FromRgb(166, 108, 12), 0.9);
                for (int s = 0; s < 3; s++)
                {
                    double sa = sinceBonk * 5.8 + s * (Math.PI * 2.0 / 3.0);
                    Point sp = new Point(88.0 + Math.Cos(sa) * 26.0, 26.0 + Math.Sin(sa) * 7.5);
                    HabitDrawHelper.DrawFourPointStar(dc, sp, 6.2, starBrush, starPen);
                }
            }

            dc.Pop();
        }

        private void DrawSingleProp(DrawingContext dc, Point c, int idx, double rotDeg)
        {
            dc.PushTransform(new RotateTransform(rotDeg, c.X, c.Y));
            if (_propSet == 0)
            {
                // Tiny 3.5" floppy disk
                Color[] cols = { Color.FromRgb(42, 102, 208), Color.FromRgb(218, 54, 62), Color.FromRgb(48, 168, 96) };
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(cols[idx % 3]), HabitDrawHelper.ThinOutlinePen, new Rect(c.X - 7.5, c.Y - 7.5, 15.0, 15.0), 1.5, 1.5);
                dc.DrawRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(210, 216, 224)), null, new Rect(c.X - 4.0, c.Y - 7.0, 8.0, 5.2));
                dc.DrawRectangle(HabitDrawHelper.WhiteBrush, null, new Rect(c.X - 5.2, c.Y + 0.5, 10.4, 5.8));
            }
            else if (_propSet == 1)
            {
                // Classic two-tone pink & blue rubber eraser
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(246, 134, 156)), HabitDrawHelper.ThinOutlinePen, new Rect(c.X - 8.5, c.Y - 4.5, 11.0, 9.0), 1.5, 1.5);
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(74, 148, 232)), HabitDrawHelper.ThinOutlinePen, new Rect(c.X + 1.5, c.Y - 4.5, 7.0, 9.0), 1.5, 1.5);
            }
            else if (_propSet == 2)
            {
                // Mini yellow rubber duck!
                Brush duckY = HabitDrawHelper.FreezeBrush(Color.FromRgb(255, 218, 42));
                dc.DrawEllipse(duckY, HabitDrawHelper.ThinOutlinePen, new Point(c.X - 1.0, c.Y + 2.5), 7.0, 5.0);
                dc.DrawEllipse(duckY, HabitDrawHelper.ThinOutlinePen, new Point(c.X + 4.0, c.Y - 3.5), 4.5, 4.2);
                dc.DrawEllipse(HabitDrawHelper.FreezeBrush(Color.FromRgb(246, 126, 28)), null, new Point(c.X + 8.5, c.Y - 3.2), 2.8, 1.6);
                dc.DrawEllipse(HabitDrawHelper.DarkInkBrush, null, new Point(c.X + 5.2, c.Y - 4.5), 1.0, 1.0);
            }
            else
            {
                // Mini red/black office stapler
                Color[] cols = { Color.FromRgb(224, 42, 48), Color.FromRgb(42, 134, 224), Color.FromRgb(56, 60, 72) };
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(Color.FromRgb(186, 192, 202)), HabitDrawHelper.ThinOutlinePen, new Rect(c.X - 8.0, c.Y + 1.0, 16.0, 3.8), 1.0, 1.0);
                dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(cols[idx % 3]), HabitDrawHelper.ThinOutlinePen, new Rect(c.X - 7.5, c.Y - 4.5, 15.0, 5.2), 2.0, 2.0);
            }
            dc.Pop();
        }
    }

    // =========================================================================
    // 8. RETRO YO-YO GONE WRONG
    // =========================================================================
    public sealed class YoYoTrickHabit : IAmbientHabit
    {
        private Color _yoyoColor;
        private Color _yoyoAccent;
        private bool _selfBonk; // true = bonks between eyes, false = tangles around own wire
        private double _elapsed;
        private double _alpha;

        public string Id => "YoYoTrick";
        public double DurationSeconds => 5.1;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            (Color Main, Color Accent)[] colors =
            {
                (Color.FromRgb(238, 46, 72), Color.FromRgb(255, 224, 66)),
                (Color.FromRgb(56, 224, 96), Color.FromRgb(242, 255, 126)),
                (Color.FromRgb(46, 182, 255), Color.FromRgb(255, 255, 255)),
                (Color.FromRgb(226, 62, 232), Color.FromRgb(116, 248, 255))
            };
            var pick = colors[rng.Next(colors.Length)];
            _yoyoColor = pick.Main;
            _yoyoAccent = pick.Accent;
            _selfBonk = rng.NextDouble() < 0.68;
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawYoYo;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.30);
            double exit = elapsedSeconds > 4.55 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.55) / 0.55) : 1.0;
            _alpha = enter * exit;

            if (elapsedSeconds < 3.10)
            {
                // Sleeper up-down then Around-The-World trick!
                double swing = Math.Sin(elapsedSeconds * 6.5);
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(122.0, 96.0 + swing * 7.0), _alpha);
                canvas.AmbientTiltOffsetDeg = (-4.0 + swing * 5.0) * _alpha;
                canvas.OverrideLeftBrowLift = -3.0 * _alpha;
                canvas.OverrideRightBrowLift = 2.5 * _alpha;
                canvas.OverrideLeftPupil = new Vector(4.5, swing * 3.5);
                canvas.OverrideRightPupil = new Vector(4.5, swing * 3.5);
            }
            else if (_selfBonk)
            {
                // BONK right between the eyes!
                double since = elapsedSeconds - 3.10;
                double shock = Math.Exp(-since * 4.5);
                canvas.AmbientTiltOffsetDeg = -18.0 * shock;
                canvas.AmbientOffsetX = -6.0 * shock;
                canvas.OverrideLeftPupil = new Vector(4.5 * _alpha, 0.5);
                canvas.OverrideRightPupil = new Vector(-4.5 * _alpha, -0.5);
                canvas.AmbientSquintAmount = 0.45 * _alpha;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(116.0, 100.0), _alpha);
            }
            else
            {
                // String tangles around Clippy's wire body, he wiggles awkwardly!
                double since = elapsedSeconds - 3.10;
                canvas.AmbientTiltOffsetDeg = Math.Sin(since * 11.0) * 10.0 * _alpha;
                canvas.AmbientHorizontalScale = 1.0 - 0.06 * _alpha;
                canvas.OverrideLeftBrowLift = -4.0 * _alpha;
                canvas.OverrideRightBrowLift = 3.0 * _alpha;
                canvas.OverrideLeftBrowTilt = 10.0 * _alpha;
                canvas.OverrideRightBrowTilt = -10.0 * _alpha;
                canvas.OverrideArmTipPoint = HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(100.0, 108.0), _alpha);
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawYoYo(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            Pen stringPen = HabitDrawHelper.FreezePen(Color.FromRgb(245, 245, 250), 1.35);
            Point yoyoPos;

            if (_elapsed < 1.55)
            {
                // Up-and-down "Sleeper" bounce
                double drop = Math.Abs(Math.Sin(_elapsed * Math.PI * 1.9));
                yoyoPos = new Point(armTip.X + 10.0, armTip.Y + 6.0 + drop * 44.0);
                dc.DrawLine(stringPen, armTip, yoyoPos);
            }
            else if (_elapsed < 3.10)
            {
                // "Around the World" spinning loop!
                double ang = (_elapsed - 1.55) * 6.8;
                yoyoPos = new Point(armTip.X + Math.Cos(ang) * 34.0, armTip.Y + Math.Sin(ang) * 34.0);
                dc.DrawLine(stringPen, armTip, yoyoPos);
            }
            else if (_selfBonk)
            {
                double since = _elapsed - 3.10;
                if (since < 0.28)
                {
                    yoyoPos = new Point(88.0, 79.0);
                    dc.DrawLine(stringPen, armTip, yoyoPos);
                    HabitDrawHelper.DrawFourPointStar(dc, new Point(88.0, 77.0), 16.0, HabitDrawHelper.FreezeBrush(Color.FromRgb(255, 224, 52)), HabitDrawHelper.ThinOutlinePen);
                }
                else
                {
                    double dangle = Math.Sin(since * 5.0) * 8.0 * Math.Exp(-(since - 0.28) * 1.4);
                    yoyoPos = new Point(armTip.X + 8.0 + dangle, armTip.Y + 34.0);
                    dc.DrawLine(stringPen, armTip, yoyoPos);
                }
            }
            else
            {
                // Tangled string loops wrapped around Clippy's waist!
                Pen wrapPen = HabitDrawHelper.FreezePen(Color.FromRgb(242, 244, 250), 1.5);
                for (int w = 0; w < 3; w++)
                {
                    double wy = 98.0 + w * 11.0;
                    dc.DrawLine(wrapPen, new Point(62.0, wy - 4.0), new Point(112.0, wy + 5.0));
                }
                yoyoPos = new Point(64.0, 128.0);
                dc.DrawLine(stringPen, new Point(70.0, 116.0), yoyoPos);
            }

            // Neon Yo-Yo disc with spinning star hub
            dc.DrawEllipse(HabitDrawHelper.FreezeBrush(_yoyoColor), HabitDrawHelper.DarkOutlinePen, yoyoPos, 9.5, 9.5);
            dc.PushTransform(new RotateTransform(_elapsed * 540.0, yoyoPos.X, yoyoPos.Y));
            HabitDrawHelper.DrawFourPointStar(dc, yoyoPos, 6.2, HabitDrawHelper.FreezeBrush(_yoyoAccent));
            dc.Pop();

            dc.Pop();
        }
    }

    // =========================================================================
    // 9. TINY DUMBBELL WORKOUT
    // =========================================================================
    public sealed class DumbbellWorkoutHabit : IAmbientHabit
    {
        private bool _pinkAerobics;
        private Color _bandColor;
        private double _elapsed;
        private double _alpha;

        public string Id => "DumbbellWorkout";
        public double DurationSeconds => 5.4;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            _pinkAerobics = rng.NextDouble() < 0.35;
            Color[] bands = { Color.FromRgb(236, 48, 72), Color.FromRgb(42, 198, 124), Color.FromRgb(255, 196, 36), Color.FromRgb(56, 152, 248) };
            _bandColor = bands[rng.Next(bands.Length)];
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientForegroundDrawer = DrawWorkoutGear;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.35);
            double exit = elapsedSeconds > 4.85 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.85) / 0.55) : 1.0;
            _alpha = enter * exit;

            if (elapsedSeconds < 2.85)
            {
                // Straining & trembling while curling the heavy dumbbell up!
                double lift = HabitDrawHelper.SmoothStep((elapsedSeconds - 0.35) / 2.40);
                double strainShake = Math.Sin(elapsedSeconds * 52.0) * (1.2 + lift * 2.5);
                canvas.AmbientOffsetX = strainShake;
                canvas.AmbientVerticalScale = 1.0 - 0.07 * lift;
                canvas.AmbientHorizontalScale = 1.0 + 0.06 * lift;
                canvas.AmbientTiltOffsetDeg = (-4.0 + lift * 9.0 + strainShake * 0.8) * _alpha;
                canvas.OverrideArmTipPoint = new Point(126.0 + strainShake * 0.6, 134.0 - lift * 66.0);
                canvas.AmbientSquintAmount = (0.35 + lift * 0.45) * _alpha;
                canvas.OverrideLeftBrowLift = -5.0 * _alpha;
                canvas.OverrideRightBrowLift = -5.0 * _alpha;
                canvas.OverrideLeftBrowTilt = -14.0 * _alpha;
                canvas.OverrideRightBrowTilt = 14.0 * _alpha;
            }
            else if (elapsedSeconds < 3.75)
            {
                // Triumphant overhead hold & flex!
                canvas.AmbientOffsetY = -5.0;
                canvas.AmbientVerticalScale = 1.06;
                canvas.AmbientTiltOffsetDeg = 4.0;
                canvas.OverrideArmTipPoint = new Point(126.0, 64.0);
                canvas.AmbientSquintAmount = 0.0;
                canvas.OverrideLeftBrowLift = -6.0;
                canvas.OverrideRightBrowLift = -6.0;
            }
            else
            {
                // Drops it with a thud & wheezes relieved
                double dropT = Math.Min(1.0, (elapsedSeconds - 3.75) / 0.25);
                double thud = dropT >= 1.0 ? Math.Exp(-(elapsedSeconds - 4.0) * 5.0) * Math.Sin((elapsedSeconds - 4.0) * 26.0) : 0.0;
                canvas.AmbientOffsetY = thud * 5.0;
                canvas.OverrideArmTipPoint = _alpha > 0.04 ? HabitDrawHelper.Lerp(HabitDrawHelper.RestArmTip, new Point(124.0, 108.0), _alpha) : (Point?)null;
                canvas.AmbientSquintAmount = 0.30 * _alpha;
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawWorkoutGear(DrawingContext dc, Point armTip)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            // Retro 80s sweatband across Clippy's top arch
            dc.PushTransform(new RotateTransform(6.0, 86.0, 44.0));
            dc.DrawRoundedRectangle(HabitDrawHelper.FreezeBrush(_bandColor), HabitDrawHelper.DarkOutlinePen, new Rect(61.0, 39.0, 50.0, 10.5), 4.0, 4.0);
            dc.DrawRectangle(HabitDrawHelper.FreezeBrush(Color.FromArgb(200, 255, 255, 255)), null, new Rect(63.0, 43.0, 46.0, 2.5));
            dc.Pop();

            // Red straining blush & flying cartoon sweat drops while lifting
            if (_elapsed > 0.65 && _elapsed < 2.85)
            {
                double strain = HabitDrawHelper.SmoothStep((_elapsed - 0.65) / 1.8);
                Brush blush = HabitDrawHelper.FreezeBrush(Color.FromArgb((byte)(110 * strain), 238, 52, 62));
                dc.DrawEllipse(blush, null, new Point(62.0, 90.0), 8.0, 5.0);
                dc.DrawEllipse(blush, null, new Point(112.0, 96.0), 8.0, 5.0);

                Brush sweat = HabitDrawHelper.FreezeBrush(Color.FromRgb(112, 206, 255));
                double dropP = (_elapsed * 2.2) % 1.0;
                dc.DrawEllipse(sweat, HabitDrawHelper.ThinOutlinePen, new Point(52.0 - dropP * 8.0, 62.0 + dropP * 22.0), 2.8, 4.2);
            }

            // Dumbbell position (in hand until 3.75s, then falls to floor with dust cloud!)
            Point dbPos;
            if (_elapsed < 3.75)
            {
                dbPos = new Point(armTip.X + 4.0, armTip.Y - 4.0);
            }
            else
            {
                double dtDrop = Math.Min(1.0, (_elapsed - 3.75) / 0.24);
                dbPos = new Point(132.0, 64.0 + dtDrop * dtDrop * 76.0);
                if (dtDrop >= 0.95)
                {
                    double puff = Math.Min(1.0, (_elapsed - 3.98) / 0.65);
                    if (puff < 1.0)
                    {
                        Brush dust = HabitDrawHelper.FreezeBrush(Color.FromArgb((byte)((1.0 - puff) * 170), 224, 220, 210));
                        dc.DrawEllipse(dust, null, new Point(120.0 - puff * 10.0, 144.0 - puff * 6.0), 8.0 + puff * 9.0, 5.0 + puff * 5.0);
                        dc.DrawEllipse(dust, null, new Point(144.0 + puff * 10.0, 144.0 - puff * 6.0), 8.0 + puff * 9.0, 5.0 + puff * 5.0);
                    }
                }
            }

            Brush barBrush = HabitDrawHelper.FreezeBrush(_pinkAerobics ? Color.FromRgb(255, 112, 186) : Color.FromRgb(186, 194, 206));
            Brush plateBrush = HabitDrawHelper.FreezeBrush(_pinkAerobics ? Color.FromRgb(242, 68, 158) : Color.FromRgb(42, 46, 56));
            double plateR = _pinkAerobics ? 7.5 : 11.5;

            dc.DrawRoundedRectangle(barBrush, HabitDrawHelper.ThinOutlinePen, new Rect(dbPos.X - 18.0, dbPos.Y - 2.5, 36.0, 5.0), 2.0, 2.0);
            dc.DrawEllipse(plateBrush, HabitDrawHelper.DarkOutlinePen, new Point(dbPos.X - 16.0, dbPos.Y), plateR * 0.65, plateR);
            dc.DrawEllipse(plateBrush, HabitDrawHelper.DarkOutlinePen, new Point(dbPos.X + 16.0, dbPos.Y), plateR * 0.65, plateR);
            if (!_pinkAerobics)
            {
                HabitDrawHelper.DrawSmallText(dc, "99", new Point(dbPos.X + 16.0, dbPos.Y), 6.2, HabitDrawHelper.WhiteBrush);
            }

            dc.Pop();
        }
    }

    // =========================================================================
    // 10. TINY PAPER AIRPLANE LAUNCH (Heroic Soar vs Instant Crash!)
    // =========================================================================
    public sealed class PaperAirplaneLaunchHabit : IAmbientHabit
    {
        private Color _paperLight;
        private Color _paperShade;
        private bool _heroicSoar;
        private double _elapsed;
        private double _alpha;

        public string Id => "PaperAirplaneLaunch";
        public double DurationSeconds => 4.9;

        public void Start(ClippyCanvas canvas, Random rng)
        {
            (Color L, Color S)[] papers =
            {
                (Color.FromRgb(252, 252, 250), Color.FromRgb(214, 222, 232)),
                (Color.FromRgb(255, 246, 178), Color.FromRgb(234, 214, 118)),
                (Color.FromRgb(212, 238, 255), Color.FromRgb(164, 206, 238)),
                (Color.FromRgb(255, 214, 232), Color.FromRgb(232, 168, 198))
            };
            var pick = papers[rng.Next(papers.Length)];
            _paperLight = pick.L;
            _paperShade = pick.S;
            _heroicSoar = rng.NextDouble() < 0.55;
            _elapsed = 0.0;
            _alpha = 0.0;
            canvas.AmbientWorldForegroundDrawer = DrawPaperPlane;
        }

        public void Step(double elapsedSeconds, double dt, ClippyCanvas canvas)
        {
            _elapsed = elapsedSeconds;
            double enter = HabitDrawHelper.SmoothStep(elapsedSeconds / 0.30);
            double exit = elapsedSeconds > 4.35 ? 1.0 - HabitDrawHelper.SmoothStep((elapsedSeconds - 4.35) / 0.55) : 1.0;
            _alpha = enter * exit;

            if (elapsedSeconds < 1.35)
            {
                // Folding crisp paper airplane
                double fold = Math.Sin(elapsedSeconds * 16.0) * 6.0;
                canvas.OverrideArmTipPoint = new Point(108.0 + fold, 114.0);
                canvas.OverrideLeftPupil = new Vector(2.5, 4.5);
                canvas.OverrideRightPupil = new Vector(2.0, 4.5);
                canvas.AmbientTiltOffsetDeg = 4.0 * _alpha;
            }
            else if (elapsedSeconds < 2.05)
            {
                // Wind-up arm back!
                double wind = HabitDrawHelper.SmoothStep((elapsedSeconds - 1.35) / 0.65);
                canvas.OverrideArmTipPoint = new Point(116.0 + wind * 20.0, 102.0 - wind * 16.0);
                canvas.AmbientTiltOffsetDeg = (12.0 * wind) * _alpha;
                canvas.OverrideLeftPupil = new Vector(-5.0, -3.5);
                canvas.OverrideRightPupil = new Vector(-5.0, -3.5);
            }
            else
            {
                // Launch follow-through & watch flight path!
                double flyT = Math.Min(1.0, (elapsedSeconds - 2.05) / 1.90);
                double throwT = HabitDrawHelper.SmoothStep((elapsedSeconds - 2.05) / 0.18);
                canvas.OverrideArmTipPoint = _alpha > 0.04 ? HabitDrawHelper.Lerp(new Point(136.0, 86.0), new Point(92.0, 84.0), throwT) : (Point?)null;
                canvas.AmbientTiltOffsetDeg = (-10.0 * throwT) * _alpha;

                if (_heroicSoar)
                {
                    canvas.OverrideLeftPupil = new Vector(-4.5 + flyT * 3.0, -6.0);
                    canvas.OverrideRightPupil = new Vector(-4.5 + flyT * 3.0, -6.0);
                    canvas.OverrideLeftBrowLift = -5.5 * _alpha;
                    canvas.OverrideRightBrowLift = -5.5 * _alpha;
                }
                else
                {
                    // Watches it immediately nosedive in utter disappointment
                    canvas.OverrideLeftPupil = new Vector(-5.2, -2.0 + flyT * 8.0);
                    canvas.OverrideRightPupil = new Vector(-5.2, -2.0 + flyT * 8.0);
                    canvas.AmbientSquintAmount = (flyT > 0.45 ? 0.55 : 0.15) * _alpha;
                    canvas.OverrideLeftBrowLift = -2.0 * _alpha;
                    canvas.OverrideRightBrowLift = -2.0 * _alpha;
                    canvas.OverrideLeftBrowTilt = 12.0 * flyT * _alpha;
                    canvas.OverrideRightBrowTilt = -12.0 * flyT * _alpha;
                }
            }
        }

        public void Stop(ClippyCanvas canvas) { }

        private void DrawPaperPlane(DrawingContext dc)
        {
            if (_alpha <= 0.02) return;
            dc.PushOpacity(_alpha);

            Point pos;
            double rotDeg;
            double planeAlpha = 1.0;

            if (_elapsed < 1.35)
            {
                pos = new Point(106.0, 114.0);
                rotDeg = -18.0 + Math.Sin(_elapsed * 14.0) * 6.0;
            }
            else if (_elapsed < 2.05)
            {
                double wind = HabitDrawHelper.SmoothStep((_elapsed - 1.35) / 0.65);
                pos = new Point(116.0 + wind * 20.0, 100.0 - wind * 16.0);
                rotDeg = -165.0 + wind * 15.0;
            }
            else
            {
                double f = (_elapsed - 2.05) / 1.85;
                if (_heroicSoar)
                {
                    // Graceful upward bank & loop out the top-left of the corner!
                    if (f > 1.0) { dc.Pop(); return; }
                    double ang = f * Math.PI * 1.45;
                    pos = new Point(112.0 - f * 105.0 + Math.Sin(ang) * 28.0, 82.0 - f * 92.0 - Math.Sin(f * Math.PI) * 18.0);
                    rotDeg = -152.0 + Math.Cos(ang) * 28.0;
                    planeAlpha = 1.0 - HabitDrawHelper.SmoothStep((f - 0.72) / 0.28);
                }
                else
                {
                    // Immediate tragic nosedive right into the corner floor!
                    double c = Math.Min(1.0, f * 1.35);
                    pos = new Point(112.0 - c * 74.0, 82.0 - Math.Sin(c * Math.PI * 0.5) * 14.0 + c * c * 84.0);
                    rotDeg = -165.0 - c * 95.0;
                    if (c >= 1.0)
                    {
                        double puff = Math.Min(1.0, (_elapsed - 3.42) / 0.6);
                        if (puff < 1.0)
                        {
                            Brush dust = HabitDrawHelper.FreezeBrush(Color.FromArgb((byte)((1.0 - puff) * 155), 220, 224, 232));
                            dc.DrawEllipse(dust, null, new Point(38.0, 154.0), 6.0 + puff * 10.0, 4.0 + puff * 6.0);
                        }
                    }
                }
            }

            if (planeAlpha > 0.02)
            {
                dc.PushOpacity(planeAlpha);
                dc.PushTransform(new RotateTransform(rotDeg, pos.X, pos.Y));

                // Classic folded paper dart geometry (pointing right along +X)
                StreamGeometry topWing = new StreamGeometry();
                using (StreamGeometryContext ctx = topWing.Open())
                {
                    ctx.BeginFigure(new Point(pos.X + 16.0, pos.Y), true, true);
                    ctx.LineTo(new Point(pos.X - 13.0, pos.Y - 9.0), true, false);
                    ctx.LineTo(new Point(pos.X - 9.0, pos.Y), true, false);
                }
                topWing.Freeze();

                StreamGeometry botWing = new StreamGeometry();
                using (StreamGeometryContext ctx = botWing.Open())
                {
                    ctx.BeginFigure(new Point(pos.X + 16.0, pos.Y), true, true);
                    ctx.LineTo(new Point(pos.X - 9.0, pos.Y), true, false);
                    ctx.LineTo(new Point(pos.X - 13.0, pos.Y + 9.0), true, false);
                }
                botWing.Freeze();

                dc.DrawGeometry(HabitDrawHelper.FreezeBrush(_paperLight), HabitDrawHelper.ThinOutlinePen, topWing);
                dc.DrawGeometry(HabitDrawHelper.FreezeBrush(_paperShade), HabitDrawHelper.ThinOutlinePen, botWing);
                dc.Pop();
                dc.Pop();
            }

            dc.Pop();
        }
    }
}
