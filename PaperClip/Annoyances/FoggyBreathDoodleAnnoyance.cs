using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class FoggyBreathOverlayEffect : IOverlayEffect
    {
        private const double TotalDuration = 10.6;
        private const double WriteStartSeconds = 0.65;
        private const double LetterStepSeconds = 0.27;
        private static readonly string[] Messages = { "WASH ME!", "HI THERE!", "BUSY?!", "SAVE WORK", "BOOP!", "IM IN HERE", "CTRL+S!!" };

        private readonly Point _center;
        private readonly bool _drawText;
        private readonly string _text;
        private readonly double _tiltDeg;
        private readonly Action _onSqueak;
        private double _elapsed;
        private int _revealedSteps;

        public FoggyBreathOverlayEffect(Point breathCenter, double width, double height, bool drawText, Action onSqueak)
        {
            Random r = new Random();
            _center = new Point(
                Math.Max(195.0, Math.Min(width - 195.0, breathCenter.X + (r.NextDouble() - 0.5) * 44.0)),
                Math.Max(130.0, Math.Min(height - 130.0, breathCenter.Y + (r.NextDouble() - 0.5) * 32.0)));
            _drawText = drawText;
            _text = Messages[r.Next(Messages.Length)];
            _tiltDeg = -14.0 + r.NextDouble() * 24.0;
            _onSqueak = onSqueak;
        }

        public string EffectId => "FoggyBreath";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 30;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            if (_elapsed >= WriteStartSeconds)
            {
                int totalSteps = _drawText ? _text.Length : 4;
                int targetSteps = Math.Min(totalSteps, (int)((_elapsed - WriteStartSeconds) / LetterStepSeconds) + 1);
                if (targetSteps > _revealedSteps)
                {
                    bool shouldSqueak = !_drawText;
                    if (_drawText)
                    {
                        for (int idx = _revealedSteps; idx < targetSteps; idx++)
                        {
                            if (!char.IsWhiteSpace(_text[idx]))
                            {
                                shouldSqueak = true;
                                break;
                            }
                        }
                    }

                    _revealedSteps = targetSteps;
                    if (shouldSqueak)
                    {
                        _onSqueak();
                    }
                }
            }

            if (_elapsed >= TotalDuration)
            {
                Clear();
            }

            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            double grow = Math.Min(1.0, t / 0.65);
            double evap = t > 5.0 ? Math.Max(0.0, 1.0 - (t - 5.0) / (TotalDuration - 5.0)) : 1.0;
            double opacity = grow * evap;
            if (opacity <= 0.01)
            {
                return;
            }

            dc.PushOpacity(opacity);

            RadialGradientBrush fogBrush = new RadialGradientBrush(Color.FromArgb(205, 232, 242, 248), Color.FromArgb(0, 215, 230, 240));
            fogBrush.GradientStops.Add(new GradientStop(Color.FromArgb(185, 226, 238, 246), 0.58));
            fogBrush.GradientStops.Add(new GradientStop(Color.FromArgb(95, 218, 232, 242), 0.82));
            fogBrush.Freeze();

            double rx = 188.0 * (0.45 + 0.55 * grow);
            double ry = 116.0 * (0.45 + 0.55 * grow);
            dc.DrawEllipse(fogBrush, null, _center, rx, ry);
            dc.DrawEllipse(fogBrush, null, new Point(_center.X - 60.0, _center.Y + 14.0), rx * 0.62, ry * 0.66);
            dc.DrawEllipse(fogBrush, null, new Point(_center.X + 66.0, _center.Y - 10.0), rx * 0.58, ry * 0.64);

            if (_revealedSteps > 0)
            {
                Pen wipeGroovePen = OverlayDrawUtil.CreatePen(Color.FromArgb(180, 58, 78, 98), 6.5);
                Pen wipeHighlightPen = OverlayDrawUtil.CreatePen(Color.FromArgb(220, 255, 255, 255), 2.2);

                if (_drawText)
                {
                    Typeface fogTf = new Typeface(new FontFamily("Comic Sans MS, Segoe Script, Tahoma"), FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);
                    SolidColorBrush fogTextBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(195, 50, 68, 88));
                    FormattedText fullMeasure = new FormattedText(_text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, fogTf, 42.0, fogTextBrush, 1.0);
                    string partial = _text.Substring(0, Math.Min(_text.Length, _revealedSteps));
                    FormattedText partialText = new FormattedText(partial, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, fogTf, 42.0, fogTextBrush, 1.0);

                    dc.PushTransform(new RotateTransform(_tiltDeg, _center.X, _center.Y));
                    dc.DrawText(partialText, new Point(_center.X - fullMeasure.Width * 0.5, _center.Y - fullMeasure.Height * 0.5));
                    dc.Pop();
                }
                else
                {
                    if (_revealedSteps >= 1)
                    {
                        dc.DrawEllipse(null, wipeGroovePen, _center, 58.0, 56.0);
                        dc.DrawEllipse(null, wipeHighlightPen, _center, 58.0, 56.0);
                    }
                    if (_revealedSteps >= 2)
                    {
                        dc.DrawEllipse(wipeGroovePen.Brush, null, new Point(_center.X - 20.0, _center.Y - 14.0), 6.0, 7.5);
                    }
                    if (_revealedSteps >= 3)
                    {
                        dc.DrawEllipse(wipeGroovePen.Brush, null, new Point(_center.X + 20.0, _center.Y - 14.0), 6.0, 7.5);
                    }
                    if (_revealedSteps >= 4)
                    {
                        StreamGeometry smile = new StreamGeometry();
                        using (StreamGeometryContext ctx = smile.Open())
                        {
                            ctx.BeginFigure(new Point(_center.X - 28.0, _center.Y + 10.0), isFilled: false, isClosed: false);
                            ctx.QuadraticBezierTo(new Point(_center.X, _center.Y + 42.0), new Point(_center.X + 28.0, _center.Y + 10.0), isStroked: true, isSmoothJoin: true);
                        }
                        smile.Freeze();
                        dc.DrawGeometry(null, wipeGroovePen, smile);
                        dc.DrawGeometry(null, wipeHighlightPen, smile);
                    }
                }
            }

            dc.Pop();
        }

        public void Clear()
        {
            _elapsed = TotalDuration + 1.0;
            _revealedSteps = 0;
        }
    }

    internal sealed class FoggyBreathDoodleAnnoyance : IAnnoyanceModule
    {
        private double _elapsed;
        private bool _breathStarted;

        public string Id => "FoggyBreathDoodle";
        public string MenuTitle => "Foggy Breath & Glass Doodle";
        public string ToggleTitle => "Foggy Breath & Glass Doodle";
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
            ctx.Bubble.HideBubble();
            ctx.Clippy.Expression = ClippyExpression.Curious;
            _elapsed = 0.0;
            _breathStarted = false;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            _elapsed += dt;
            if (_elapsed < 0.35)
            {
                double p = OverlayDrawUtil.SmoothStep(_elapsed / 0.35);
                ctx.Clippy.SetTapPose(1.0 + 0.25 * p, p * 0.5, 0.0);
                return true;
            }

            if (!_breathStarted)
            {
                _breathStarted = true;
                ctx.Sounds.PlayFogBreath();

                Point faceScreenPx = ctx.Clippy.PointToScreen(new Point(110.0, 95.0));
                Point fogCenter = ctx.Overlay.Canvas.PointFromScreen(faceScreenPx);
                bool drawText = (ctx.NextRotationIndex() % 2) == 0;
                double w = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
                double h = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;
                ctx.Overlay.Canvas.AddOrReplaceEffect(new FoggyBreathOverlayEffect(fogCenter, w, h, drawText, () => ctx.Sounds.PlayGlassFingerSqueak()));
            }

            if (_elapsed < 3.15)
            {
                double doodle = Math.Sin(_elapsed * 14.0) * 0.42;
                ctx.Clippy.SetTapPose(1.22, 0.95, Math.Max(0.0, doodle));
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                return true;
            }

            if (_elapsed < 3.50)
            {
                double p = OverlayDrawUtil.SmoothStep((_elapsed - 3.15) / 0.35);
                ctx.Clippy.SetTapPose(1.22 - 0.22 * p, 0.95 * (1.0 - p), 0.0);
                return true;
            }

            ctx.Clippy.SetTapPose(1.0, 0.0, 0.0);
            ctx.ShowFollowUpQuip(
                "*Huuuuhhh...* Nothing like a fresh bit of monitor condensation! Don't worry, it'll evaporate in a few seconds.",
                "Ew, Clippy!");
            return false;
        }

        public void Stop(AnnoyanceContext ctx) { }
    }
}
