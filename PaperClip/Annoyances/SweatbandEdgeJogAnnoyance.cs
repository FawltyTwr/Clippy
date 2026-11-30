using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class SweatbandEdgeJogAnnoyance : IAnnoyanceModule
    {
        private static readonly (Color Base, Color Stripe1, Color Stripe2)[] SweatbandPalettes =
        {
            (Color.FromRgb(248, 248, 252), Color.FromRgb(232, 36, 52), Color.FromRgb(36, 118, 232)),   // Classic 80s Red/White/Blue
            (Color.FromRgb(255, 74, 186), Color.FromRgb(42, 238, 244), Color.FromRgb(252, 234, 62)),   // Neon 80s Aerobics
            (Color.FromRgb(246, 248, 244), Color.FromRgb(28, 146, 68), Color.FromRgb(242, 198, 42)),   // Wimbledon Green/Gold
            (Color.FromRgb(38, 40, 48), Color.FromRgb(250, 212, 38), Color.FromRgb(250, 212, 38))      // Pro Black/Yellow
        };

        private readonly List<Point> _path = new List<Point>(16);
        private double _homeLeft;
        private double _homeTop;
        private int _segmentIndex;
        private double _segmentProgress;
        private double _elapsed;
        private double _stepSoundTimer;
        private double _runDirectionX = -1.0;
        private double _jogSpeed = 940.0;
        private bool _reverseLap;
        private Color _bandBase = SweatbandPalettes[0].Base;
        private Color _bandStripe1 = SweatbandPalettes[0].Stripe1;
        private Color _bandStripe2 = SweatbandPalettes[0].Stripe2;

        public string Id => "SweatbandEdgeJog";
        public string MenuTitle => "Sweatband Multi-Monitor Edge Jog";
        public string ToggleTitle => "Sweatband Multi-Monitor Edge Jog";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank)
            {
                return false;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();

            var pal = SweatbandPalettes[ctx.Rng.Next(SweatbandPalettes.Length)];
            _bandBase = pal.Base;
            _bandStripe1 = pal.Stripe1;
            _bandStripe2 = pal.Stripe2;
            _reverseLap = ctx.Rng.Next(2) == 0;
            _jogSpeed = ctx.Rng.Next(3) == 0 ? 1280.0 : (780.0 + ctx.Rng.NextDouble() * 300.0); // Brisk jog or frantic sprint!

            _homeLeft = ctx.WindowLeft;
            _homeTop = ctx.WindowTop;
            BuildMultiMonitorPerimeterPath(ctx);

            _segmentIndex = 0;
            _segmentProgress = 0.0;
            _elapsed = 0.0;
            _stepSoundTimer = 0.12;
            _runDirectionX = _reverseLap ? 1.0 : -1.0;

            ctx.Clippy.CustomPropDrawer = DrawSweatbandProp;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Sounds.PlaySneakerStep();
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;

            if (_path.Count < 2 || _segmentIndex >= _path.Count - 1)
            {
                FinishJog(ctx);
                return false;
            }

            Point from = _path[_segmentIndex];
            Point to = _path[_segmentIndex + 1];
            double segLen = (to - from).Length;
            double segDuration = Math.Max(0.16, segLen / _jogSpeed);

            _segmentProgress += dt / segDuration;
            while (_segmentProgress >= 1.0 && _segmentIndex < _path.Count - 2)
            {
                _segmentProgress -= 1.0;
                _segmentIndex++;
                from = _path[_segmentIndex];
                to = _path[_segmentIndex + 1];
                segLen = (to - from).Length;
                segDuration = Math.Max(0.16, segLen / _jogSpeed);
            }

            double t = Math.Min(1.0, _segmentProgress);
            double curX = from.X + (to.X - from.X) * t;
            double curY = from.Y + (to.Y - from.Y) * t;

            // Energetic athletic jogging bounce & forward lean into the direction of travel!
            double stride = Math.Abs(Math.Sin(_elapsed * 16.0));
            double strideBounceY = -stride * 18.0;
            Vector dir = to - from;
            if (Math.Abs(dir.X) > 2.0)
            {
                _runDirectionX = dir.X >= 0.0 ? 1.0 : -1.0;
            }

            ctx.MoveWindowAtomically(curX, curY + strideBounceY);
            ctx.Clippy.AmbientTiltOffsetDeg = _runDirectionX * (11.0 + stride * 5.0);
            ctx.Clippy.SetBouncePose(0.0, 1.0 + stride * 0.09);

            // Pumping jogger wire arm!
            double armPump = Math.Sin(_elapsed * 16.0);
            ctx.Clippy.OverrideArmTipPoint = new Point(126.0 + armPump * 12.0, 114.0 - Math.Abs(armPump) * 14.0);

            _stepSoundTimer -= dt;
            if (_stepSoundTimer <= 0.0)
            {
                ctx.Sounds.PlaySneakerStep();
                _stepSoundTimer = 0.20;
            }

            if (_segmentIndex >= _path.Count - 2 && _segmentProgress >= 1.0)
            {
                FinishJog(ctx);
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Clippy.ClearAmbientOverrides();
        }

        private void FinishJog(AnnoyanceContext ctx)
        {
            ctx.MoveWindowAtomically(_homeLeft, _homeTop);
            ctx.Clippy.ClearAmbientOverrides();
            ctx.Clippy.SetBouncePose(0.0, 1.0);
            ctx.ResetClippyProps();
            ctx.Clippy.Expression = ClippyExpression.Curious;

            int screenCount = System.Windows.Forms.Screen.AllScreens.Length;
            string monitorText = screenCount > 1
                ? $"all {screenCount} of your monitors"
                : "your entire monitor";

            ctx.ShowFollowUpQuip(
                $"*Huff... puff...* Just getting my daily cardio lap around the edge of {monitorText}! Feel the burn! Don't forget to hydrate and stretch!",
                "Nice pace, Clippy!");
        }

        private void BuildMultiMonitorPerimeterPath(AnnoyanceContext ctx)
        {
            _path.Clear();
            _path.Add(new Point(_homeLeft, _homeTop));

            DpiScale dpi = ctx.GetDpi();
            double sx = dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0;
            double sy = dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0;

            // Convert every visible monitor's working area into DIPs, sorted left-to-right!
            List<Rect> monitors = System.Windows.Forms.Screen.AllScreens
                .Select(s => new Rect(
                    s.WorkingArea.Left / sx,
                    s.WorkingArea.Top / sy,
                    s.WorkingArea.Width / sx,
                    s.WorkingArea.Height / sy))
                .OrderBy(r => r.Left)
                .ToList();

            if (monitors.Count == 0)
            {
                monitors.Add(SystemParameters.WorkArea);
            }

            // Clippy sits near the bottom of his 290x490 window (ClippyRig occupies bottom ~220px)
            double clippyTopAdjust = -260.0;
            double winW = ctx.WindowWidth;
            double winH = ctx.WindowHeight;

            // 1. Jog right-to-left along the bottom edge of every visible monitor
            for (int i = monitors.Count - 1; i >= 0; i--)
            {
                Rect m = monitors[i];
                double bottomY = m.Bottom - winH - 6.0;
                _path.Add(new Point(m.Right - winW - 6.0, bottomY));
                _path.Add(new Point(m.Left + 6.0, bottomY));
            }

            // 2. Climb up the leftmost monitor's left edge
            Rect leftmost = monitors[0];
            _path.Add(new Point(leftmost.Left + 6.0, leftmost.Top + clippyTopAdjust));

            // 3. Jog left-to-right across the top edge of every visible monitor!
            for (int i = 0; i < monitors.Count; i++)
            {
                Rect m = monitors[i];
                double topY = m.Top + clippyTopAdjust;
                _path.Add(new Point(m.Left + 6.0, topY));
                _path.Add(new Point(m.Right - winW - 6.0, topY));
            }

            // 4. Jog down the rightmost monitor's right edge and return to home corner
            Rect rightmost = monitors[monitors.Count - 1];
            _path.Add(new Point(rightmost.Right - winW - 6.0, rightmost.Bottom - winH - 6.0));
            _path.Add(new Point(_homeLeft, _homeTop));

            // Randomly run the entire perimeter lap in reverse direction (clockwise vs counter-clockwise)!
            if (_reverseLap && _path.Count > 2)
            {
                _path.Reverse(1, _path.Count - 2);
            }
        }

        private void DrawSweatbandProp(DrawingContext dc, Point handPt)
        {
            Pen outline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(32, 36, 48), 1.3);
            SolidColorBrush baseTerry = OverlayDrawUtil.CreateBrush(_bandBase);
            SolidColorBrush stripe1 = OverlayDrawUtil.CreateBrush(_bandStripe1);
            SolidColorBrush stripe2 = OverlayDrawUtil.CreateBrush(_bandStripe2);

            dc.PushTransform(new RotateTransform(-5.0, 88.0, 48.0));
            dc.DrawRoundedRectangle(baseTerry, outline, new Rect(57.0, 40.0, 62.0, 14.0), 6.0, 6.0);
            dc.DrawRectangle(stripe1, null, new Rect(58.5, 42.5, 59.0, 3.2));
            dc.DrawRectangle(stripe2, null, new Rect(58.5, 48.3, 59.0, 3.2));
            dc.Pop();

            dc.DrawRoundedRectangle(baseTerry, outline, new Rect(handPt.X - 6.0, handPt.Y - 4.0, 12.0, 8.0), 3.0, 3.0);
            dc.DrawRectangle(stripe1, null, new Rect(handPt.X - 5.0, handPt.Y - 1.2, 10.0, 2.4));

            // Little flying athletic sweat drop trailing behind!
            double dropCycle = (_elapsed * 3.8) % 1.0;
            double trailDir = -_runDirectionX;
            double dx = 88.0 + trailDir * (26.0 + dropCycle * 22.0);
            double dy = 48.0 - Math.Sin(dropCycle * Math.PI) * 10.0 + dropCycle * 16.0;
            dc.PushOpacity(1.0 - dropCycle);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(118, 212, 255)), null, new Point(dx, dy), 3.2, 2.4);
            dc.Pop();
        }
    }
}
