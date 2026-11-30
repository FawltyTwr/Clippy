using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class DecoyCursorSwarmEffect : IOverlayEffect
    {
        private sealed class DecoyCursorAgent
        {
            public double X, Y, OrbitAngle, OrbitSpeed, OrbitRadius, WobblePhase;
        }

        private const double TotalDuration = 7.6;
        private readonly List<DecoyCursorAgent> _cursors = new List<DecoyCursorAgent>(6);
        private Point _realCursorPos;
        private double _elapsed;

        public DecoyCursorSwarmEffect(Point startCursorOverlayPos)
        {
            _realCursorPos = startCursorOverlayPos;
            Random rng = new Random();
            for (int i = 0; i < 6; i++)
            {
                double ang = Math.PI * 2.0 * i / 6.0;
                _cursors.Add(new DecoyCursorAgent
                {
                    X = startCursorOverlayPos.X + Math.Cos(ang) * 24.0,
                    Y = startCursorOverlayPos.Y + Math.Sin(ang) * 24.0,
                    OrbitAngle = ang,
                    OrbitSpeed = (i % 2 == 0 ? 1.0 : -1.0) * (1.8 + rng.NextDouble() * 1.4),
                    OrbitRadius = 42.0 + i * 24.0,
                    WobblePhase = i * 1.15
                });
            }
        }

        public string EffectId => "DecoyCursorSwarm";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => true;
        public int ZOrder => 110;

        public void UpdateCursorPoint(Point overlayPos) => _realCursorPos = overlayPos;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            if (_elapsed >= TotalDuration)
            {
                Clear();
                return true;
            }

            double scatterMul = _elapsed > TotalDuration - 1.1
                ? 1.0 + ((_elapsed - (TotalDuration - 1.1)) / 1.1) * 4.5
                : 1.0;

            for (int i = 0; i < _cursors.Count; i++)
            {
                DecoyCursorAgent c = _cursors[i];
                c.OrbitAngle += c.OrbitSpeed * dt;
                double rad = (c.OrbitRadius + Math.Sin(_elapsed * 3.2 + c.WobblePhase) * 26.0) * scatterMul;
                double targetX = _realCursorPos.X + Math.Cos(c.OrbitAngle) * rad;
                double targetY = _realCursorPos.Y + Math.Sin(c.OrbitAngle * 1.15) * rad * 0.78;
                double lerp = Math.Min(1.0, dt * 8.5);
                c.X += (targetX - c.X) * lerp;
                c.Y += (targetY - c.Y) * lerp;
            }
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double fade = _elapsed > TotalDuration - 0.85 ? Math.Max(0.0, (TotalDuration - _elapsed) / 0.85) : 1.0;
            if (fade < 0.999) dc.PushOpacity(fade);

            StreamGeometry arrow = new StreamGeometry();
            using (StreamGeometryContext ctx = arrow.Open())
            {
                ctx.BeginFigure(new Point(0, 0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(0, 18.5), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(4.6, 14.3), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(7.8, 21.2), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(10.6, 19.9), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(7.5, 13.1), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(13.2, 13.1), isStroked: true, isSmoothJoin: false);
            }
            arrow.Freeze();

            Pen blackPen = OverlayDrawUtil.CreatePen(Color.FromRgb(12, 12, 14), 1.35);
            for (int i = 0; i < _cursors.Count; i++)
            {
                dc.PushTransform(new TranslateTransform(_cursors[i].X, _cursors[i].Y));
                dc.DrawGeometry(Brushes.White, blackPen, arrow);
                dc.Pop();
            }

            if (fade < 0.999) dc.Pop();
        }

        public void Clear()
        {
            _elapsed = TotalDuration + 1.0;
            _cursors.Clear();
        }
    }

    internal sealed class DecoyCursorSwarmAnnoyance : IAnnoyanceModule
    {
        private DecoyCursorSwarmEffect? _effect;
        private double _elapsed;

        public string Id => "DecoyCursorSwarm";
        public string MenuTitle => "Decoy Cursor Swarm (Magnet)";
        public string ToggleTitle => "Decoy Cursor Swarm (Magnet)";
        public AnnoyanceCategory Category => AnnoyanceCategory.ScreenGlass;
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
            ctx.PrepareOverlayOnCurrentMonitor();

            Point cursorOverlayPt = new Point(ctx.Overlay.Width * 0.5, ctx.Overlay.Height * 0.5);
            if (NativeMethods.TryGetCursorPosition(out int cx, out int cy))
            {
                cursorOverlayPt = ctx.Overlay.Canvas.PointFromScreen(new Point(cx, cy));
            }

            _effect = new DecoyCursorSwarmEffect(cursorOverlayPt);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _elapsed = 0.0;
            ctx.Clippy.SetTapPose(1.06, 1.0, 0.0);
            ctx.Clippy.CustomPropDrawer = (dc, handPt) => DrawHorseshoeMagnetProp(dc, handPt, ctx.Clippy.IdleTime);
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Sounds.PlayEntranceBoing();

            ctx.EnsureBubbleOnScreen();
            ctx.Bubble.ShowQuip(
                "Whoa — my magnetic steel personality just attracted 6 decoy mouse pointers! Good luck remembering which arrow is yours!",
                "Put the magnet away!");
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            ctx.Clippy.SetBouncePose(Math.Sin(_elapsed * 8.0) * 4.0, 1.0);
            if (_elapsed >= 7.6 || _effect == null || !_effect.IsActive)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }
            return true;
        }

        public void Stop(AnnoyanceContext ctx) => _effect = null;

        private static void DrawHorseshoeMagnetProp(DrawingContext dc, Point handPt, double idleTime)
        {
            dc.PushTransform(new RotateTransform(-22.0, handPt.X, handPt.Y));
            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(28, 30, 38), 1.6);
            Pen redArcPen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(220, 32, 36), 8.2);
            Pen redInnerHighlight = ClippyCanvas.CreateFrozenPen(Color.FromRgb(255, 118, 120), 2.2);

            StreamGeometry uShape = new StreamGeometry();
            using (StreamGeometryContext ctx = uShape.Open())
            {
                ctx.BeginFigure(new Point(handPt.X + 20.0, handPt.Y - 12.0), isFilled: false, isClosed: false);
                ctx.LineTo(new Point(handPt.X + 6.0, handPt.Y - 12.0), isStroked: true, isSmoothJoin: true);
                ctx.ArcTo(new Point(handPt.X + 6.0, handPt.Y + 12.0), new Size(12.0, 12.0), 0.0, false, SweepDirection.Counterclockwise, true, true);
                ctx.LineTo(new Point(handPt.X + 20.0, handPt.Y + 12.0), isStroked: true, isSmoothJoin: true);
            }
            uShape.Freeze();

            dc.DrawGeometry(null, ClippyCanvas.CreateFrozenPen(Color.FromRgb(24, 26, 34), 10.6), uShape);
            dc.DrawGeometry(null, redArcPen, uShape);
            dc.DrawGeometry(null, redInnerHighlight, uShape);

            SolidColorBrush silverTip = OverlayDrawUtil.CreateBrush(Color.FromRgb(215, 222, 232));
            dc.DrawRectangle(silverTip, outlinePen, new Rect(handPt.X + 18.0, handPt.Y - 16.2, 8.5, 8.4));
            dc.DrawRectangle(silverTip, outlinePen, new Rect(handPt.X + 18.0, handPt.Y + 7.8, 8.5, 8.4));

            double pulse = 0.5 + 0.5 * Math.Sin(idleTime * 16.0);
            Pen wavePen = ClippyCanvas.CreateFrozenPen(Color.FromArgb((byte)(145 + 90 * pulse), 70, 215, 255), 2.0);
            for (int r = 0; r < 2; r++)
            {
                double xOff = 31.0 + r * 8.0 + pulse * 3.0;
                StreamGeometry wave = new StreamGeometry();
                using (StreamGeometryContext wctx = wave.Open())
                {
                    wctx.BeginFigure(new Point(handPt.X + xOff, handPt.Y - 14.0), isFilled: false, isClosed: false);
                    wctx.QuadraticBezierTo(new Point(handPt.X + xOff + 8.0, handPt.Y), new Point(handPt.X + xOff, handPt.Y + 14.0), isStroked: true, isSmoothJoin: true);
                }
                wave.Freeze();
                dc.DrawGeometry(null, wavePen, wave);
            }
            dc.Pop();
        }
    }
}
