using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class PerformanceStampOverlayEffect : IOverlayEffect
    {
        private static readonly Color[] StampInkColors =
        {
            Color.FromRgb(198, 22, 28),  // Corporate Red
            Color.FromRgb(28, 62, 168),  // Bureaucratic Navy Blue
            Color.FromRgb(126, 28, 152), // Urgent HR Purple
            Color.FromRgb(24, 126, 56)   // Audit Approved Green
        };

        private const double TotalDuration = 6.5;
        private readonly string _stampText;
        private readonly Point _center;
        private readonly double _angleDeg;
        private readonly Color _inkColor;
        private double _elapsed;

        public PerformanceStampOverlayEffect(string stampText, double width, double height, Random rng)
        {
            _stampText = string.IsNullOrWhiteSpace(stampText) ? "NEEDS MORE SYNERGY" : stampText;
            _center = new Point(width * (0.28 + rng.NextDouble() * 0.44), height * (0.26 + rng.NextDouble() * 0.42));
            _angleDeg = -24.0 + rng.NextDouble() * 40.0;
            _inkColor = StampInkColors[rng.Next(StampInkColors.Length)];
        }

        public string EffectId => "PerformanceStamp";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public int ZOrder => 50;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            double fade = t > TotalDuration - 1.1 ? Math.Max(0.0, (TotalDuration - t) / 1.1) : 1.0;
            if (fade <= 0.01) return;

            double slamScale = t < 0.14 ? 1.55 - 0.55 * (t / 0.14) : 1.0;
            dc.PushOpacity(fade * 0.86);

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new ScaleTransform(slamScale, slamScale));
            tg.Children.Add(new RotateTransform(_angleDeg));
            tg.Children.Add(new TranslateTransform(_center.X, _center.Y));
            dc.PushTransform(tg);

            Color inkColor = _inkColor;
            SolidColorBrush inkBrush = OverlayDrawUtil.CreateBrush(inkColor);
            SolidColorBrush paperTintBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(34, inkColor.R, inkColor.G, inkColor.B));
            Pen outerBorderPen = OverlayDrawUtil.CreatePen(inkColor, 7.5);
            Pen innerBorderPen = OverlayDrawUtil.CreatePen(inkColor, 2.4);

            Typeface mainTf = new Typeface(new FontFamily("Impact, Arial Black, Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);
            Typeface subTf = new Typeface(new FontFamily("Consolas, Courier New"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

            FormattedText mainText = new FormattedText(_stampText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, mainTf, 44.0, inkBrush, 1.0);
            FormattedText subText = new FormattedText("Q4 QUARTERLY PERFORMANCE AUDIT  •  CLIPPY HR DEPT.", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, subTf, 13.5, inkBrush, 1.0);

            double boxW = Math.Max(410.0, Math.Max(mainText.Width, subText.Width) + 56.0);
            double boxH = 122.0;
            Rect outerRect = new Rect(-boxW * 0.5, -boxH * 0.5, boxW, boxH);
            Rect innerRect = new Rect(outerRect.X + 9.0, outerRect.Y + 9.0, outerRect.Width - 18.0, outerRect.Height - 18.0);

            dc.DrawRoundedRectangle(paperTintBrush, outerBorderPen, outerRect, 10.0, 10.0);
            dc.DrawRoundedRectangle(null, innerBorderPen, innerRect, 6.0, 6.0);
            dc.DrawText(mainText, new Point(-mainText.Width * 0.5, -boxH * 0.5 + 19.0));
            dc.DrawText(subText, new Point(-subText.Width * 0.5, boxH * 0.5 - 32.0));

            dc.Pop();
            dc.Pop();
        }

        public void Clear() => _elapsed = TotalDuration + 1.0;
    }

    internal sealed class PerformanceStampAnnoyance : IAnnoyanceModule
    {
        private static readonly (string ReviewLine, string StampText)[] Reviews =
        {
            ("Quarterly Review Complete! Clicking enthusiasm: A+. Listening to paperclip advice: F-minus.", "NEEDS MORE SYNERGY"),
            ("HR Audit Result: Impressive keyboard clacking, suspiciously low usage of 1997 WordArt!", "PER MY LAST EMAIL"),
            ("Official Q4 Verdict: Great hustle, but we really need to align our deliverables before lunch.", "CIRCLE BACK Q4"),
            ("Performance Summary: 10/10 coffee intake, 0/10 willingness to let me rewrite your files!", "MEETING REQUIRED"),
            ("Annual Clippy Review: Strong potential, pending mandatory 3-hour seminar on Office 97 Macros.", "PENDING APPROVAL")
        };

        private double _elapsed;
        private bool _stampSlammed;
        private string _pendingStampText = "NEEDS MORE SYNERGY";

        public string Id => "PerformanceStamp";
        public string MenuTitle => "Quarterly Performance Review Stamp";
        public string ToggleTitle => "Quarterly Performance Review Stamp";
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

            var review = Reviews[ctx.NextRotationIndex() % Reviews.Length];
            _pendingStampText = review.StampText;
            _stampSlammed = false;
            _elapsed = 0.0;

            ctx.Clippy.CustomPropDrawer = DrawClipboardProp;
            ctx.Clippy.Expression = ClippyExpression.Skeptical;
            ctx.EnsureBubbleOnScreen();
            ctx.Sounds.PlayBubblePop();
            ctx.Bubble.ShowQuip(review.ReviewLine, "I demand a recount!");
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (!_stampSlammed && _elapsed >= 1.25)
            {
                _stampSlammed = true;
                ctx.Sounds.PlayRubberStampThud();
                ctx.Clippy.SetBouncePose(10.0, 0.86);
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
                double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
                ctx.Overlay.Canvas.AddOrReplaceEffect(new PerformanceStampOverlayEffect(_pendingStampText, w, h, ctx.Rng));
            }
            else if (_stampSlammed && _elapsed < 1.55)
            {
                double p = OverlayDrawUtil.SmoothStep((_elapsed - 1.25) / 0.30);
                ctx.Clippy.SetBouncePose(10.0 * (1.0 - p), 0.86 + 0.14 * p);
            }

            if (_elapsed >= 6.4)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx) { }

        private static void DrawClipboardProp(DrawingContext dc, Point handPt)
        {
            dc.PushTransform(new RotateTransform(10.0, handPt.X, handPt.Y));
            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(42, 32, 20), 1.6);
            SolidColorBrush boardBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(176, 124, 68));
            SolidColorBrush metalClip = OverlayDrawUtil.CreateBrush(Color.FromRgb(185, 192, 204));
            Pen linePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(112, 124, 148), 1.3);

            Rect board = new Rect(handPt.X - 4.0, handPt.Y - 22.0, 32.0, 42.0);
            dc.DrawRoundedRectangle(boardBrush, outlinePen, board, 3.0, 3.0);
            dc.DrawRectangle(Brushes.White, outlinePen, new Rect(board.X + 3.5, board.Y + 6.5, board.Width - 7.0, board.Height - 10.5));
            dc.DrawRoundedRectangle(metalClip, outlinePen, new Rect(board.X + 8.5, board.Y - 2.5, 15.0, 8.0), 2.0, 2.0);

            for (int r = 0; r < 4; r++)
            {
                double y = board.Y + 13.0 + r * 6.5;
                dc.DrawLine(linePen, new Point(board.X + 7.5, y), new Point(board.X + board.Width - 7.5, y));
            }
            dc.Pop();
        }
    }
}
