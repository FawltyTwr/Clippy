using System;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class WireMorphsAnnoyance : IAnnoyanceModule
    {
        private bool _useBicycle = true;
        private bool _facingLeft;
        private double _preHomeLeft, _preHomeTop;
        private double _startLeft, _endLeft, _travelTop;
        private bool _bellRung;
        private double _elapsed;

        public string Id => "WireMorphs";
        public string MenuTitle => "Office 97 Wire Morph (Bike / Plane)";
        public string ToggleTitle => "Office 97 Wire Morph (Bike / Plane)";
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
            ctx.PrepareOverlayOnCurrentMonitor();

            _preHomeLeft = ctx.WindowLeft;
            _preHomeTop = ctx.WindowTop;
            _useBicycle = ctx.Rng.Next(2) == 0;
            _facingLeft = ctx.Rng.Next(2) == 0;

            _startLeft = _facingLeft ? ctx.Overlay.Left + ctx.Overlay.Width - ctx.WindowWidth - 16.0 : ctx.Overlay.Left + 16.0;
            _endLeft = _facingLeft ? ctx.Overlay.Left + 16.0 : ctx.Overlay.Left + ctx.Overlay.Width - ctx.WindowWidth - 16.0;
            double planeAlt = 0.16 + ctx.Rng.NextDouble() * 0.42;
            _travelTop = _useBicycle
                ? ctx.Overlay.Top + ctx.Overlay.Height - ctx.WindowHeight - 8.0
                : ctx.Overlay.Top + (ctx.Overlay.Height - ctx.WindowHeight) * planeAlt;

            _bellRung = false;
            _elapsed = 0.0;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.Clippy.CustomBodyMorphDrawer = _useBicycle
                ? dc => DrawBicycleMorph(dc, ctx.Clippy)
                : dc => DrawPaperAirplaneMorph(dc, ctx.Clippy);
            ctx.Sounds.PlayEntranceBoing();
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_elapsed < 0.45)
            {
                double p = OverlayDrawUtil.SmoothStep(_elapsed / 0.45);
                ctx.WindowLeft = _preHomeLeft + (_startLeft - _preHomeLeft) * p;
                ctx.WindowTop = _preHomeTop + (_travelTop - _preHomeTop) * p;
                return true;
            }

            if (!_bellRung)
            {
                _bellRung = true;
                if (_useBicycle) ctx.Sounds.PlayBicycleBell();
                else ctx.Sounds.PlayHopWhoosh();
            }

            if (_elapsed < 3.25)
            {
                double p = (_elapsed - 0.45) / 2.80;
                double smooth = OverlayDrawUtil.SmoothStep(p);
                ctx.WindowLeft = _startLeft + (_endLeft - _startLeft) * smooth;
                ctx.WindowTop = _useBicycle
                    ? _travelTop - Math.Abs(Math.Sin(p * Math.PI * 10.0)) * 5.0
                    : _travelTop + Math.Sin(p * Math.PI * 3.0) * 56.0;
                return true;
            }

            ctx.ResetClippyProps();
            ctx.Clippy.SetBouncePose(0.0, 1.0);
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            string line = _useBicycle
                ? "*Ring-ring!* Bet modern AI chatbots can't fold their own skeleton into a 1997 wire bicycle!"
                : "*Whoooosh!* Classic Office 97 Paper Airplane aerodynamics — still undefeated since Windows 98!";
            ctx.ShowFollowUpQuip(line, "Show-off!");
            return false;
        }

        public void Stop(AnnoyanceContext ctx) { }

        private void DrawBicycleMorph(DrawingContext dc, ClippyCanvas clippy)
        {
            if (_facingLeft) dc.PushTransform(new ScaleTransform(-1.0, 1.0, 100.0, 110.0));

            Pen tirePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(32, 34, 42), 5.6);
            Pen rimPen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(198, 206, 222), 2.4);
            Pen spokePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(132, 140, 160), 1.2);
            Pen frameDark = ClippyCanvas.CreateFrozenPen(Color.FromRgb(48, 54, 70), 6.2);
            Pen frameSilver = ClippyCanvas.CreateFrozenPen(Color.FromRgb(210, 218, 234), 3.4);

            Point rearWheel = new Point(56.0, 152.0);
            Point frontWheel = new Point(146.0, 152.0);
            const double wheelR = 26.0;
            double spinAngle = clippy.IdleTime * 420.0;

            foreach (Point w in new[] { rearWheel, frontWheel })
            {
                dc.DrawEllipse(null, tirePen, w, wheelR, wheelR);
                dc.DrawEllipse(null, rimPen, w, wheelR - 2.0, wheelR - 2.0);
                dc.PushTransform(new RotateTransform(spinAngle, w.X, w.Y));
                for (int s = 0; s < 6; s++)
                {
                    double a = Math.PI * s / 6.0;
                    dc.DrawLine(spokePen, new Point(w.X - Math.Cos(a) * (wheelR - 3.0), w.Y - Math.Sin(a) * (wheelR - 3.0)), new Point(w.X + Math.Cos(a) * (wheelR - 3.0), w.Y + Math.Sin(a) * (wheelR - 3.0)));
                }
                dc.Pop();
            }

            Point pedalHub = new Point(98.0, 152.0);
            Point seatPost = new Point(80.0, 106.0);
            Point stemTop = new Point(134.0, 100.0);

            StreamGeometry frame = new StreamGeometry();
            using (StreamGeometryContext ctx = frame.Open())
            {
                ctx.BeginFigure(rearWheel, isFilled: false, isClosed: false);
                ctx.LineTo(seatPost, isStroked: true, isSmoothJoin: true);
                ctx.LineTo(stemTop, isStroked: true, isSmoothJoin: true);
                ctx.LineTo(frontWheel, isStroked: true, isSmoothJoin: true);
                ctx.BeginFigure(seatPost, isFilled: false, isClosed: false);
                ctx.LineTo(pedalHub, isStroked: true, isSmoothJoin: true);
                ctx.LineTo(rearWheel, isStroked: true, isSmoothJoin: true);
                ctx.BeginFigure(pedalHub, isFilled: false, isClosed: false);
                ctx.LineTo(stemTop, isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(146.0, 92.0), isStroked: true, isSmoothJoin: true);
            }
            frame.Freeze();
            dc.DrawGeometry(null, frameDark, frame);
            dc.DrawGeometry(null, frameSilver, frame);

            dc.DrawLine(ClippyCanvas.CreateFrozenPen(Color.FromRgb(42, 34, 28), 6.0), new Point(68.0, 104.0), new Point(92.0, 104.0));
            clippy.DrawMorphEyes(dc, new Point(108.0, 82.0), new Point(132.0, 84.0), 12.0, 11.8, -6.0, -4.0, -18.0, 10.0);

            if (_facingLeft) dc.Pop();
        }

        private void DrawPaperAirplaneMorph(DrawingContext dc, ClippyCanvas clippy)
        {
            if (_facingLeft) dc.PushTransform(new ScaleTransform(-1.0, 1.0, 100.0, 110.0));

            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(54, 58, 72), 2.2);
            SolidColorBrush topWingBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(248, 246, 186));
            SolidColorBrush foldShadowBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(206, 204, 134));

            StreamGeometry topWing = new StreamGeometry();
            using (StreamGeometryContext ctx = topWing.Open())
            {
                ctx.BeginFigure(new Point(178.0, 106.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(34.0, 74.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(58.0, 116.0), isStroked: true, isSmoothJoin: true);
            }
            topWing.Freeze();

            StreamGeometry fold = new StreamGeometry();
            using (StreamGeometryContext ctx = fold.Open())
            {
                ctx.BeginFigure(new Point(178.0, 106.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(58.0, 116.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(48.0, 146.0), isStroked: true, isSmoothJoin: true);
            }
            fold.Freeze();

            StreamGeometry lowerWing = new StreamGeometry();
            using (StreamGeometryContext ctx = lowerWing.Open())
            {
                ctx.BeginFigure(new Point(178.0, 106.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(48.0, 146.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(108.0, 152.0), isStroked: true, isSmoothJoin: true);
            }
            lowerWing.Freeze();

            dc.DrawGeometry(topWingBrush, outlinePen, topWing);
            dc.DrawGeometry(foldShadowBrush, outlinePen, fold);
            dc.DrawGeometry(topWingBrush, outlinePen, lowerWing);

            Pen windPen = ClippyCanvas.CreateFrozenPen(Color.FromArgb(165, 180, 225, 255), 2.2);
            dc.DrawLine(windPen, new Point(8.0, 88.0), new Point(36.0, 88.0));
            dc.DrawLine(windPen, new Point(14.0, 128.0), new Point(44.0, 128.0));

            clippy.DrawMorphEyes(dc, new Point(104.0, 96.0), new Point(130.0, 99.0), 11.2, 11.0, -4.0, -2.0, -18.0, 12.0);

            if (_facingLeft) dc.Pop();
        }
    }
}
