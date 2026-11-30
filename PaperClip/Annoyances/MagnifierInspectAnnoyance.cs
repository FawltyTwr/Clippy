using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class MagnifierAnnotationsEffect : IOverlayEffect
    {
        private const double TotalDuration = 6.2;
        private readonly Point _center;
        private readonly string _note;
        private double _elapsed;

        public MagnifierAnnotationsEffect(Point inspectCenter, double width, double height, string noteText)
        {
            _center = new Point(
                Math.Max(140.0, Math.Min(width - 160.0, inspectCenter.X)),
                Math.Max(110.0, Math.Min(height - 110.0, inspectCenter.Y)));
            _note = noteText;
        }

        public string EffectId => "MagnifierAnnotations";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 40;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            double drawP = Math.Min(1.0, t / 0.85);
            double fade = t > TotalDuration - 0.9 ? Math.Max(0.0, (TotalDuration - t) / 0.9) : 1.0;
            if (fade <= 0.01) return;

            dc.PushOpacity(fade);
            Pen haloPen = OverlayDrawUtil.CreatePen(Color.FromArgb(190, 255, 255, 255), 8.0);
            Pen redPen = OverlayDrawUtil.CreatePen(Color.FromRgb(226, 24, 24), 4.6);

            int segs = Math.Max(2, (int)(30 * drawP));
            StreamGeometry circle = new StreamGeometry();
            using (StreamGeometryContext ctx = circle.Open())
            {
                for (int s = 0; s <= segs; s++)
                {
                    double ang = (Math.PI * 2.08 * s / 30.0) - 0.4;
                    double rx = 74.0 + Math.Sin(s * 0.7) * 4.5;
                    double ry = 54.0 + Math.Cos(s * 0.9) * 3.5;
                    Point pt = new Point(_center.X + Math.Cos(ang) * rx, _center.Y + Math.Sin(ang) * ry);
                    if (s == 0) ctx.BeginFigure(pt, isFilled: false, isClosed: false);
                    else ctx.LineTo(pt, isStroked: true, isSmoothJoin: true);
                }
            }
            circle.Freeze();
            dc.DrawGeometry(null, haloPen, circle);
            dc.DrawGeometry(null, redPen, circle);

            if (drawP >= 0.7)
            {
                Point arrowTail = new Point(_center.X + 128.0, _center.Y - 72.0);
                Point arrowTip = new Point(_center.X + 68.0, _center.Y - 26.0);
                StreamGeometry arrowGeom = new StreamGeometry();
                using (StreamGeometryContext ctx = arrowGeom.Open())
                {
                    ctx.BeginFigure(arrowTail, isFilled: false, isClosed: false);
                    ctx.LineTo(arrowTip, isStroked: true, isSmoothJoin: true);
                    ctx.LineTo(new Point(arrowTip.X + 18.0, arrowTip.Y - 3.0), isStroked: true, isSmoothJoin: true);
                    ctx.BeginFigure(arrowTip, isFilled: false, isClosed: false);
                    ctx.LineTo(new Point(arrowTip.X + 7.0, arrowTip.Y - 17.0), isStroked: true, isSmoothJoin: true);
                }
                arrowGeom.Freeze();
                dc.DrawGeometry(null, haloPen, arrowGeom);
                dc.DrawGeometry(null, redPen, arrowGeom);

                Typeface tf = new Typeface(new FontFamily("Comic Sans MS, Segoe UI"), FontStyles.Normal, FontWeights.ExtraBold, FontStretches.Normal);
                string caption = $"???  {_note}";
                FormattedText shadowTxt = new FormattedText(caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 22.0, Brushes.White, 1.0);
                FormattedText redTxt = new FormattedText(caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 22.0, redPen.Brush, 1.0);

                Point labelPt = new Point(_center.X + 74.0, _center.Y - 106.0);
                dc.DrawText(shadowTxt, new Point(labelPt.X + 2.0, labelPt.Y + 2.0));
                dc.DrawText(shadowTxt, new Point(labelPt.X - 1.5, labelPt.Y - 1.5));
                dc.DrawText(redTxt, labelPt);
            }

            dc.Pop();
        }

        public void Clear() => _elapsed = TotalDuration + 1.0;
    }

    internal sealed class MagnifierInspectAnnoyance : IAnnoyanceModule
    {
        private static readonly string[] Notes = { "BOLD CHOICE", "SUSPICIOUS", "NEEDS WORDART", "ARE YOU SURE?", "HMM..." };

        private double _elapsed;
        private double _startLeft, _startTop, _targetLeft, _targetTop;
        private Point _inspectTarget;
        private bool _circleDrawn;

        public string Id => "MagnifierInspect";
        public string MenuTitle => "Giant Magnifying Glass Inspector";
        public string ToggleTitle => "Giant Magnifying Glass Inspector";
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
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            _startLeft = ctx.WindowLeft;
            _startTop = ctx.WindowTop;

            double rx = ctx.Overlay.Width * (0.24 + ctx.Rng.NextDouble() * 0.46);
            double ry = ctx.Overlay.Height * (0.24 + ctx.Rng.NextDouble() * 0.42);
            _inspectTarget = new Point(rx, ry);
            _targetLeft = Math.Max(ctx.Overlay.Left + 8.0, (ctx.Overlay.Left + rx) - 210.0);
            _targetTop = Math.Max(ctx.Overlay.Top + 8.0, (ctx.Overlay.Top + ry) - 340.0);

            _elapsed = 0.0;
            _circleDrawn = false;
            ctx.Clippy.SetTapPose(1.06, 1.0, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawMagnifyingGlassProp;
            ctx.Clippy.Expression = ClippyExpression.Skeptical;
            ctx.Sounds.PlayHopWhoosh();
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_elapsed < 0.52)
            {
                double p = _elapsed / 0.52;
                double smooth = OverlayDrawUtil.SmoothStep(p);
                ctx.WindowLeft = _startLeft + (_targetLeft - _startLeft) * smooth;
                ctx.WindowTop = _startTop + (_targetTop - _startTop) * smooth - Math.Sin(Math.PI * p) * 65.0;
                return true;
            }

            if (!_circleDrawn)
            {
                _circleDrawn = true;
                string note = Notes[ctx.NextRotationIndex() % Notes.Length];
                ctx.Sounds.PlayMarkerScribble();
                double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
                double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
                ctx.Overlay.Canvas.AddOrReplaceEffect(new MagnifierAnnotationsEffect(_inspectTarget, w, h, note));

                ctx.EnsureBubbleOnScreen();
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.Bubble.ShowQuip(
                    "Hmm... *adjusts magnifying glass*... bold decision leaving that right there. Very bold.",
                    "Mind your own business!");
            }

            if (_elapsed >= 5.2)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx) { }

        private static void DrawMagnifyingGlassProp(DrawingContext dc, Point handPt)
        {
            Point lensCenter = new Point(handPt.X + 20.0, handPt.Y - 18.0);
            Pen handlePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(42, 34, 28), 6.2);
            Pen rimOutline = ClippyCanvas.CreateFrozenPen(Color.FromRgb(44, 48, 58), 4.6);
            Pen rimShine = ClippyCanvas.CreateFrozenPen(Color.FromRgb(208, 214, 226), 2.2);

            dc.DrawLine(handlePen, new Point(handPt.X - 6.0, handPt.Y + 8.0), new Point(handPt.X + 8.0, handPt.Y - 6.0));
            RadialGradientBrush glassBrush = new RadialGradientBrush(Color.FromArgb(115, 225, 248, 255), Color.FromArgb(65, 130, 200, 235));
            glassBrush.Freeze();
            dc.DrawEllipse(glassBrush, rimOutline, lensCenter, 22.0, 22.0);
            dc.DrawEllipse(null, rimShine, lensCenter, 22.0, 22.0);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromArgb(175, 255, 255, 255)), null, new Point(lensCenter.X - 7.0, lensCenter.Y - 8.0), 6.5, 3.2);
        }
    }
}
