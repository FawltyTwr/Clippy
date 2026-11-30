using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class ConfettiOverlayEffect : IOverlayEffect
    {
        private sealed class ConfettiPiece
        {
            public double X, Y, Vx, Vy, AngleDeg, SpinSpeedDeg, FlutterPhase, Width, Height;
            public Color Color;
        }

        private const double TotalDuration = 8.4;
        private readonly List<ConfettiPiece> _pieces = new List<ConfettiPiece>(140);
        private readonly string _bannerText;
        private double _elapsed;

        public ConfettiOverlayEffect(Point originOverlayPt, double width, string bannerHeadline)
        {
            _bannerText = string.IsNullOrWhiteSpace(bannerHeadline) ? "CONGRATULATIONS! YOU SURVIVED ANOTHER 4 MINUTES!" : bannerHeadline;
            Random rng = new Random();
            Color[] colors =
            {
                Color.FromRgb(255, 56, 136), Color.FromRgb(255, 212, 36), Color.FromRgb(0, 216, 255),
                Color.FromRgb(74, 232, 92), Color.FromRgb(186, 84, 255), Color.FromRgb(255, 128, 32)
            };

            for (int i = 0; i < 135; i++)
            {
                bool fromCannon = i < 90;
                double angle = -Math.PI * (0.18 + rng.NextDouble() * 0.64);
                double speed = 340.0 + rng.NextDouble() * 680.0;
                _pieces.Add(new ConfettiPiece
                {
                    X = fromCannon ? originOverlayPt.X : rng.NextDouble() * width,
                    Y = fromCannon ? originOverlayPt.Y : -16.0 - rng.NextDouble() * 140.0,
                    Vx = fromCannon ? Math.Cos(angle) * speed : (rng.NextDouble() - 0.5) * 90.0,
                    Vy = fromCannon ? Math.Sin(angle) * speed - 180.0 : 40.0 + rng.NextDouble() * 90.0,
                    AngleDeg = rng.NextDouble() * 360.0,
                    SpinSpeedDeg = (rng.NextDouble() - 0.5) * 440.0,
                    FlutterPhase = rng.NextDouble() * Math.PI * 2.0,
                    Width = 7.0 + rng.NextDouble() * 7.5,
                    Height = 4.0 + rng.NextDouble() * 4.5,
                    Color = colors[i % colors.Length]
                });
            }
        }

        public string EffectId => "ConfettiCannon";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 80;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            double drag = Math.Pow(0.965, dt * 60.0);
            for (int i = 0; i < _pieces.Count; i++)
            {
                ConfettiPiece c = _pieces[i];
                c.Vx *= drag;
                c.Vy = Math.Min(210.0, c.Vy + 420.0 * dt);
                double sway = Math.Sin(_elapsed * 5.2 + c.FlutterPhase) * 65.0;
                c.X += (c.Vx + sway) * dt;
                c.Y += c.Vy * dt;
                c.AngleDeg += c.SpinSpeedDeg * dt;
            }
            if (_elapsed >= TotalDuration) Clear();
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            double fade = t > TotalDuration - 1.2 ? Math.Max(0.0, (TotalDuration - t) / 1.2) : 1.0;
            if (fade <= 0.01) return;

            dc.PushOpacity(fade);

            for (int i = 0; i < _pieces.Count; i++)
            {
                ConfettiPiece c = _pieces[i];
                if (c.Y > height + 30.0) continue;
                double flipScale = 0.28 + 0.72 * Math.Abs(Math.Cos(t * 7.5 + c.FlutterPhase));
                TransformGroup tg = new TransformGroup();
                tg.Children.Add(new ScaleTransform(1.0, flipScale));
                tg.Children.Add(new RotateTransform(c.AngleDeg));
                tg.Children.Add(new TranslateTransform(c.X, c.Y));
                dc.PushTransform(tg);
                dc.DrawRectangle(OverlayDrawUtil.CreateBrush(c.Color), null, new Rect(-c.Width * 0.5, -c.Height * 0.5, c.Width, c.Height));
                dc.Pop();
            }

            double bannerScale = 0.65 + 0.35 * Math.Min(1.0, t / 0.25);
            Typeface titleTf = new Typeface(new FontFamily("Impact, Arial Black, Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);
            Typeface subTf = new Typeface(new FontFamily("Segoe UI"), FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);
            FormattedText mainTxt = new FormattedText(_bannerText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, titleTf, 26.0, OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 232, 92)), 1.0);
            FormattedText subTxt = new FormattedText("OFFICIAL CLIPPY ACHIEVEMENT AWARD  •  *sad kazoo noises*", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, subTf, 13.0, Brushes.White, 1.0);

            double bw = Math.Min(width - 48.0, Math.Max(460.0, Math.Max(mainTxt.Width, subTxt.Width) + 56.0));
            double bh = 86.0;
            TransformGroup btg = new TransformGroup();
            btg.Children.Add(new ScaleTransform(bannerScale, bannerScale));
            btg.Children.Add(new TranslateTransform(width * 0.5, 92.0));
            dc.PushTransform(btg);
            dc.DrawRoundedRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(228, 32, 46, 128)), OverlayDrawUtil.CreatePen(Color.FromRgb(255, 210, 48), 4.0), new Rect(-bw * 0.5, -bh * 0.5, bw, bh), 12.0, 12.0);
            dc.DrawText(mainTxt, new Point(-mainTxt.Width * 0.5, -bh * 0.5 + 14.0));
            dc.DrawText(subTxt, new Point(-subTxt.Width * 0.5, bh * 0.5 - 28.0));
            dc.Pop();

            dc.Pop();
        }

        public void Clear()
        {
            _elapsed = TotalDuration + 1.0;
            _pieces.Clear();
        }
    }

    internal sealed class ConfettiCannonAnnoyance : IAnnoyanceModule
    {
        private static readonly string[] Banners =
        {
            "CONGRATULATIONS! YOU SURVIVED ANOTHER 4 MINUTES!",
            "WORLD'S OKAYEST MULTITASKER!",
            "ACHIEVEMENT UNLOCKED: OPENED 14 BROWSER TABS!",
            "OFFICIAL OFFICE HERO (SELF-NOMINATED)!",
            "YOU CLICKED A THING! TIME TO CELEBRATE!"
        };

        private double _elapsed;
        private bool _fired;
        private bool _kazooFired;

        public string Id => "ConfettiCannon";
        public string MenuTitle => "Confetti Cannon & Pathetic Kazoo";
        public string ToggleTitle => "Confetti Cannon & Pathetic Kazoo";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            if (ctx.IsRunningModalPrank) return false;

            ctx.ResetClippyProps();
            ctx.Clippy.IsSleeping = false;
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            _elapsed = 0.0;
            _fired = false;
            _kazooFired = false;
            ctx.Clippy.SetTapPose(1.06, 0.90, 0.0);
            ctx.Clippy.CustomPropDrawer = DrawConfettiCannonAndPartyHat;
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (!_fired && _elapsed >= 0.18)
            {
                _fired = true;
                ctx.Sounds.PlayConfettiCannonPop();
                ctx.Clippy.SetBouncePose(10.0, 0.88);
                Point popperScreenPx = ctx.Clippy.PointToScreen(new Point(154.0, 96.0));
                Point popperOverlayPt = ctx.Overlay.Canvas.PointFromScreen(popperScreenPx);
                double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
                string banner = Banners[ctx.NextRotationIndex() % Banners.Length];
                ctx.Overlay.Canvas.AddOrReplaceEffect(new ConfettiOverlayEffect(popperOverlayPt, w, banner));
            }
            else if (_fired && _elapsed < 0.45)
            {
                double p = OverlayDrawUtil.SmoothStep((_elapsed - 0.18) / 0.27);
                ctx.Clippy.SetBouncePose(10.0 * (1.0 - p), 0.88 + 0.12 * p);
            }

            if (!_kazooFired && _elapsed >= 0.56)
            {
                _kazooFired = true;
                ctx.Sounds.PlayPatheticKazoo();
                ctx.EnsureBubbleOnScreen();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.Bubble.ShowQuip(
                    "WOOHOO!! *sad kazoo toot* — Honestly, nobody stares at a monitor quite like you do! You've earned this completely pointless celebration!",
                    "Thanks, I guess...");
            }

            if (_elapsed >= 6.4)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }
            return true;
        }

        public void Stop(AnnoyanceContext ctx) => ctx.Overlay.Canvas.RemoveEffect("ConfettiCannon");

        private static void DrawConfettiCannonAndPartyHat(DrawingContext dc, Point handPt)
        {
            Pen outlinePen = ClippyCanvas.CreateFrozenPen(Color.FromRgb(28, 30, 38), 1.6);

            dc.PushTransform(new RotateTransform(-14.0, 86.0, 36.0));
            SolidColorBrush hatBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 62, 148));
            SolidColorBrush dotGold = OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 224, 52));
            SolidColorBrush dotCyan = OverlayDrawUtil.CreateBrush(Color.FromRgb(42, 228, 255));
            StreamGeometry cone = new StreamGeometry();
            using (StreamGeometryContext ctx = cone.Open())
            {
                ctx.BeginFigure(new Point(68.0, 41.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(86.0, 4.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(104.0, 41.0), isStroked: true, isSmoothJoin: true);
            }
            cone.Freeze();
            dc.DrawGeometry(hatBrush, outlinePen, cone);
            dc.DrawEllipse(dotGold, null, new Point(82.0, 27.0), 3.0, 3.0);
            dc.DrawEllipse(dotCyan, null, new Point(92.0, 33.0), 2.8, 2.8);
            dc.DrawEllipse(dotCyan, null, new Point(87.0, 18.0), 2.4, 2.4);
            dc.DrawEllipse(dotGold, outlinePen, new Point(86.0, 4.0), 5.0, 5.0);
            dc.Pop();

            dc.PushTransform(new RotateTransform(-38.0, handPt.X, handPt.Y));
            StreamGeometry popper = new StreamGeometry();
            using (StreamGeometryContext ctx = popper.Open())
            {
                ctx.BeginFigure(new Point(handPt.X - 6.0, handPt.Y - 4.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(handPt.X + 26.0, handPt.Y - 12.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(handPt.X + 26.0, handPt.Y + 12.0), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(handPt.X - 6.0, handPt.Y + 4.0), isStroked: true, isSmoothJoin: true);
            }
            popper.Freeze();
            dc.DrawGeometry(OverlayDrawUtil.CreateBrush(Color.FromRgb(42, 168, 255)), outlinePen, popper);
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(255, 218, 48)), null, new Rect(handPt.X + 6.0, handPt.Y - 6.5, 6.0, 13.0));
            dc.DrawEllipse(Brushes.Black, outlinePen, new Point(handPt.X + 26.0, handPt.Y), 3.5, 11.5);
            dc.Pop();
        }
    }
}
