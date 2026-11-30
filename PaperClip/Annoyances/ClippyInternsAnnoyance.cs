using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class ClippyInternsOverlayEffect : IOverlayEffect
    {
        private const double TotalDuration = 18.0;
        private Point _cursorPos;
        private double _elapsed;

        public ClippyInternsOverlayEffect(Point initialCursorPos)
        {
            _cursorPos = initialCursorPos;
        }

        public string EffectId => "ClippyInterns";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => true;
        public int ZOrder => 100;

        public void UpdateCursorPoint(Point overlayPos) => _cursorPos = overlayPos;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            double intro = Math.Min(1.0, t / 0.45);
            double outro = t > TotalDuration - 0.85 ? Math.Max(0.0, (TotalDuration - t) / 0.85) : 1.0;
            double opacity = intro * outro;
            if (opacity <= 0.01) return;

            dc.PushOpacity(opacity);

            Point[] corners =
            {
                new Point(64.0, 74.0),
                new Point(width - 64.0, 74.0),
                new Point(64.0, height - 76.0),
                new Point(width - 64.0, height - 76.0)
            };

            Pen wireOutlinePen = OverlayDrawUtil.CreatePen(Color.FromRgb(42, 46, 54), 9.0);
            Pen wireSilverPen = OverlayDrawUtil.CreatePen(Color.FromRgb(205, 212, 224), 5.6);
            Pen wireHighlightPen = OverlayDrawUtil.CreatePen(Color.FromRgb(248, 250, 255), 1.8);
            Pen eyeOutlinePen = OverlayDrawUtil.CreatePen(Color.FromRgb(24, 26, 32), 1.5);
            Pen browPen = OverlayDrawUtil.CreatePen(Color.FromRgb(28, 30, 36), 2.4);
            SolidColorBrush badgeBg = OverlayDrawUtil.CreateBrush(Color.FromArgb(225, 255, 246, 176));
            Typeface badgeTf = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

            StreamGeometry clipGeom = new StreamGeometry();
            using (StreamGeometryContext ctx = clipGeom.Open())
            {
                ctx.BeginFigure(new Point(-11.0, 14.0), isFilled: false, isClosed: false);
                ctx.LineTo(new Point(-11.0, -24.0), isStroked: true, isSmoothJoin: true);
                ctx.ArcTo(new Point(11.0, -24.0), new Size(11.0, 11.0), 0.0, false, SweepDirection.Clockwise, true, true);
                ctx.LineTo(new Point(11.0, 22.0), isStroked: true, isSmoothJoin: true);
                ctx.ArcTo(new Point(-17.0, 22.0), new Size(14.0, 14.0), 0.0, false, SweepDirection.Clockwise, true, true);
                ctx.LineTo(new Point(-17.0, -16.0), isStroked: true, isSmoothJoin: true);
                ctx.ArcTo(new Point(4.0, -16.0), new Size(10.5, 10.5), 0.0, false, SweepDirection.Clockwise, true, true);
                ctx.LineTo(new Point(4.0, 12.0), isStroked: true, isSmoothJoin: true);
            }
            clipGeom.Freeze();

            for (int i = 0; i < corners.Length; i++)
            {
                double bob = Math.Sin(t * 4.4 + i * 1.55) * 4.5;
                double tilt = Math.Sin(t * 2.6 + i * 1.1) * 5.0;
                double popScale = 0.55 + 0.45 * Math.Min(1.0, t / 0.35);

                double cx = corners[i].X;
                double cy = corners[i].Y + bob;

                TransformGroup tg = new TransformGroup();
                tg.Children.Add(new ScaleTransform(popScale, popScale));
                tg.Children.Add(new RotateTransform(tilt));
                tg.Children.Add(new TranslateTransform(cx, cy));
                dc.PushTransform(tg);

                dc.DrawGeometry(null, wireOutlinePen, clipGeom);
                dc.DrawGeometry(null, wireSilverPen, clipGeom);
                dc.DrawGeometry(null, wireHighlightPen, clipGeom);

                double dx = _cursorPos.X - cx;
                double dy = _cursorPos.Y - (cy - 10.0);
                double len = Math.Sqrt(dx * dx + dy * dy);
                double lookX = len > 1.0 ? (dx / len) * 3.4 : 0.0;
                double lookY = len > 1.0 ? (dy / len) * 3.4 : 0.0;

                Point leftEye = new Point(-7.5, -10.0);
                Point rightEye = new Point(7.5, -10.0);

                dc.DrawEllipse(Brushes.White, eyeOutlinePen, leftEye, 7.2, 8.6);
                dc.DrawEllipse(Brushes.White, eyeOutlinePen, rightEye, 7.2, 8.6);
                dc.DrawEllipse(Brushes.Black, null, new Point(leftEye.X + lookX, leftEye.Y + lookY), 3.1, 3.6);
                dc.DrawEllipse(Brushes.Black, null, new Point(rightEye.X + lookX, rightEye.Y + lookY), 3.1, 3.6);
                dc.DrawEllipse(Brushes.White, null, new Point(leftEye.X + lookX - 1.1, leftEye.Y + lookY - 1.2), 1.0, 1.0);
                dc.DrawEllipse(Brushes.White, null, new Point(rightEye.X + lookX - 1.1, rightEye.Y + lookY - 1.2), 1.0, 1.0);

                dc.DrawLine(browPen, new Point(-14.0, -21.0), new Point(-2.0, -23.0));
                dc.DrawLine(browPen, new Point(2.0, -23.0), new Point(14.0, -21.0));

                FormattedText badgeTxt = new FormattedText($"INTERN #{i + 1}", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, badgeTf, 8.5, Brushes.Black, 1.0);
                dc.DrawRoundedRectangle(badgeBg, eyeOutlinePen, new Rect(-25.0, 34.0, 50.0, 14.0), 3.0, 3.0);
                dc.DrawText(badgeTxt, new Point(-badgeTxt.Width * 0.5, 35.5));

                dc.Pop();
            }

            dc.Pop();
        }

        public void Clear() => _elapsed = TotalDuration + 1.0;
    }

    internal sealed class ClippyInternsAnnoyance : IAnnoyanceModule
    {
        public string Id => "ClippyInterns";
        public string MenuTitle => "Clippy's Interns (4 Corner Helpers)";
        public string ToggleTitle => "Clippy's Interns (4 Corner Helpers)";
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
            ctx.PrepareOverlayOnCurrentMonitor();

            Point cursorOverlayPt = new Point(ctx.Overlay.Width * 0.5, ctx.Overlay.Height * 0.5);
            if (NativeMethods.TryGetCursorPosition(out int cx, out int cy))
            {
                cursorOverlayPt = ctx.Overlay.Canvas.PointFromScreen(new Point(cx, cy));
            }

            ctx.Overlay.Canvas.AddOrReplaceEffect(new ClippyInternsOverlayEffect(cursorOverlayPt));
            ctx.Sounds.PlayEntranceBoing();

            bool fromDismissals = string.Equals(args.Reason, "DismissalStreak", StringComparison.Ordinal);
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            string line = fromDismissals
                ? "Dismissed me THREE times in a row?! Fine — I'm calling in my 4 unpaid corner interns to help supervise your cursor! That's TEN googly eyes watching you now!"
                : "Meet my 4 unpaid Office 97 Interns! They'll monitor your mouse cursor from all four corners for the next 18 seconds!";
            ctx.ShowFollowUpQuip(line, "Oh no, they're multiplying!");
            return false;
        }

        public bool Step(double dt, AnnoyanceContext ctx) => false;
        public void Stop(AnnoyanceContext ctx) => ctx.Overlay.Canvas.RemoveEffect("ClippyInterns");
    }
}
