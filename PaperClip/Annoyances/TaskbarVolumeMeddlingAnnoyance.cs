using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    /// <summary>
    /// 100% harmless visual spoof of a Windows taskbar volume flyout that Clippy cheekily tampers with
    /// (never modifies the real Windows system audio mixer).
    /// </summary>
    internal sealed class TaskbarVolumeOverlayEffect : IOverlayEffect
    {
        private static readonly string[] FakeDeviceNames =
        {
            "Speakers (High Definition Audio)",
            "Speakers (Clippy Hi-Fi Turbo 97)",
            "Potato Speakers (USB Audio)",
            "Office 97 MIDI Synthesizer",
            "Headphones (Definitely Not Fake)"
        };

        private double _volumeLevel = 50.0;
        private bool _isMuted;
        private bool _showSpoofReveal;
        private double _openAlpha;
        private bool _isActive;
        private string _deviceName = FakeDeviceNames[0];

        public string EffectId => "TaskbarVolumeSpoof";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 115;

        public void Begin(Random rng)
        {
            _volumeLevel = 35.0 + rng.Next(30);
            _isMuted = false;
            _showSpoofReveal = false;
            _openAlpha = 0.0;
            _deviceName = FakeDeviceNames[rng.Next(FakeDeviceNames.Length)];
            _isActive = true;
        }

        public void SetState(double volumeLevel, bool isMuted, bool showSpoofReveal, double openAlpha)
        {
            _volumeLevel = volumeLevel;
            _isMuted = isMuted;
            _showSpoofReveal = showSpoofReveal;
            _openAlpha = Math.Max(0.0, Math.Min(1.0, openAlpha));
        }

        public bool Step(double dt, double width, double height) => _isActive;

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive || _openAlpha <= 0.02)
            {
                return;
            }

            // Authentic sleek dark frosted-glass Windows taskbar volume flyout positioned bottom-right!
            const double panelW = 310.0;
            const double panelH = 86.0;
            double slideY = (1.0 - _openAlpha) * 26.0;
            double x = Math.Max(16.0, width - panelW - 18.0);
            double y = Math.Max(16.0, height - panelH - 12.0 + slideY);

            dc.PushOpacity(_openAlpha);

            // Soft drop shadow
            dc.DrawRoundedRectangle(
                OverlayDrawUtil.CreateBrush(Color.FromArgb(110, 0, 0, 0)),
                null,
                new Rect(x + 3.0, y + 6.0, panelW, panelH),
                10.0,
                10.0);

            // Frosted dark mica card background
            SolidColorBrush cardBg = OverlayDrawUtil.CreateBrush(Color.FromArgb(242, 32, 34, 40));
            Pen cardBorder = OverlayDrawUtil.CreatePen(Color.FromArgb(170, 92, 98, 112), 1.15);
            dc.DrawRoundedRectangle(cardBg, cardBorder, new Rect(x, y, panelW, panelH), 10.0, 10.0);

            // Title / cheeky status header
            Typeface titleTf = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
            Typeface subTf = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

            string headerText = _showSpoofReveal
                ? "Speakers (100% FAKE — Real Volume Safe!)"
                : (_volumeLevel > 100.0 ? "Speakers (EXTREME CLIPPY BOOST)" : _deviceName);
            Brush headerBrush = _showSpoofReveal
                ? OverlayDrawUtil.CreateBrush(Color.FromRgb(118, 224, 148))
                : OverlayDrawUtil.CreateBrush(Color.FromRgb(224, 228, 236));

            FormattedText headerFt = new FormattedText(headerText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, titleTf, 12.0, headerBrush, 1.0);
            dc.DrawText(headerFt, new Point(x + 16.0, y + 11.0));

            // Speaker icon on the left
            double iconX = x + 22.0;
            double iconY = y + 52.0;
            SolidColorBrush iconBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(238, 242, 248));
            StreamGeometry speaker = new StreamGeometry();
            using (StreamGeometryContext ctx = speaker.Open())
            {
                ctx.BeginFigure(new Point(iconX, iconY - 5.0), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(iconX + 6.0, iconY - 5.0), isStroked: false, isSmoothJoin: false);
                ctx.LineTo(new Point(iconX + 12.0, iconY - 10.5), isStroked: false, isSmoothJoin: false);
                ctx.LineTo(new Point(iconX + 12.0, iconY + 10.5), isStroked: false, isSmoothJoin: false);
                ctx.LineTo(new Point(iconX + 6.0, iconY + 5.0), isStroked: false, isSmoothJoin: false);
                ctx.LineTo(new Point(iconX, iconY + 5.0), isStroked: false, isSmoothJoin: false);
            }
            speaker.Freeze();
            dc.DrawGeometry(iconBrush, null, speaker);

            if (_isMuted || _volumeLevel <= 0.5)
            {
                Pen mutePen = OverlayDrawUtil.CreatePen(Color.FromRgb(255, 92, 92), 2.0);
                dc.DrawLine(mutePen, new Point(iconX + 15.0, iconY - 5.0), new Point(iconX + 23.0, iconY + 5.0));
                dc.DrawLine(mutePen, new Point(iconX + 23.0, iconY - 5.0), new Point(iconX + 15.0, iconY + 5.0));
            }
            else
            {
                Pen wavePen = OverlayDrawUtil.CreatePen(Color.FromRgb(186, 212, 244), 1.6);
                int bars = _volumeLevel > 70.0 ? 3 : (_volumeLevel > 30.0 ? 2 : 1);
                for (int b = 0; b < bars; b++)
                {
                    double rx = 15.5 + b * 4.0;
                    double ry = 4.0 + b * 3.0;
                    StreamGeometry arc = new StreamGeometry();
                    using (StreamGeometryContext ctx = arc.Open())
                    {
                        ctx.BeginFigure(new Point(iconX + rx, iconY - ry), isFilled: false, isClosed: false);
                        ctx.QuadraticBezierTo(new Point(iconX + rx + 3.5, iconY), new Point(iconX + rx, iconY + ry), isStroked: true, isSmoothJoin: true);
                    }
                    arc.Freeze();
                    dc.DrawGeometry(null, wavePen, arc);
                }
            }

            // Slider track & active accent fill
            double trackLeft = x + 56.0;
            double trackW = 194.0;
            double trackY = y + 52.0;
            double visualFrac = _isMuted ? 0.0 : Math.Max(0.0, Math.Min(1.06, _volumeLevel / 100.0));

            dc.DrawRoundedRectangle(
                OverlayDrawUtil.CreateBrush(Color.FromRgb(86, 92, 106)),
                null,
                new Rect(trackLeft, trackY - 2.2, trackW, 4.4),
                2.2,
                2.2);

            Color accentColor = _volumeLevel > 100.0
                ? Color.FromRgb(255, 86, 62)
                : Color.FromRgb(76, 194, 255);
            double fillW = Math.Max(0.0, trackW * visualFrac);
            if (fillW > 1.0)
            {
                dc.DrawRoundedRectangle(
                    OverlayDrawUtil.CreateBrush(accentColor),
                    null,
                    new Rect(trackLeft, trackY - 2.4, fillW, 4.8),
                    2.4,
                    2.4);
            }

            // Draggable round Windows slider thumb
            double thumbX = trackLeft + fillW;
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(Color.FromRgb(56, 60, 70)), OverlayDrawUtil.CreatePen(Color.FromRgb(118, 124, 138), 1.0), new Point(thumbX, trackY), 9.5, 9.5);
            dc.DrawEllipse(OverlayDrawUtil.CreateBrush(accentColor), null, new Point(thumbX, trackY), 5.6, 5.6);

            // Percentage readout on right
            string pctText = _isMuted ? "0" : ((int)Math.Round(_volumeLevel)).ToString(CultureInfo.InvariantCulture);
            FormattedText pctFt = new FormattedText(pctText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, subTf, 15.0, iconBrush, 1.0);
            dc.DrawText(pctFt, new Point(x + panelW - 42.0, y + 41.0));

            dc.Pop();
        }

        public void Clear()
        {
            _isActive = false;
            _openAlpha = 0.0;
        }
    }

    internal sealed class TaskbarVolumeMeddlingAnnoyance : IAnnoyanceModule
    {
        private TaskbarVolumeOverlayEffect? _effect;
        private double _homeLeft;
        private double _homeTop;
        private double _meddleLeft;
        private double _meddleTop;
        private double _elapsed;
        private int _stageIndex;
        private int _mischiefPattern;

        public string Id => "TaskbarVolumeMeddling";
        public string MenuTitle => "Taskbar Volume Meddling";
        public string ToggleTitle => "Taskbar Volume Meddling";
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
            ctx.PrepareOverlayOnCurrentMonitor(overlayAboveClippy: true);

            _homeLeft = ctx.WindowLeft;
            _homeTop = ctx.WindowTop;

            double overlayL = ctx.Overlay.Left;
            double overlayT = ctx.Overlay.Top;
            double overlayW = ctx.Overlay.ActualWidth > 0 ? ctx.Overlay.ActualWidth : ctx.Overlay.Width;
            double overlayH = ctx.Overlay.ActualHeight > 0 ? ctx.Overlay.ActualHeight : ctx.Overlay.Height;

            _meddleLeft = overlayL + overlayW - ctx.WindowWidth - 18.0;
            _meddleTop = overlayT + overlayH - ctx.WindowHeight - 4.0;

            _mischiefPattern = ctx.Rng.Next(3);
            _effect = new TaskbarVolumeOverlayEffect();
            _effect.Begin(ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            _elapsed = 0.0;
            _stageIndex = -1;

            ctx.Sounds.PlayHopWhoosh();
            ctx.Clippy.Expression = ClippyExpression.Curious;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }

            _elapsed += dt;

            if (_elapsed < 0.45)
            {
                double p = OverlayDrawUtil.SmoothStep(_elapsed / 0.45);
                ctx.MoveWindowAtomically(
                    _homeLeft + (_meddleLeft - _homeLeft) * p,
                    _homeTop + (_meddleTop - _homeTop) * p);
                _effect.SetState(46.0, false, false, 0.0);
                return true;
            }

            if (_elapsed < 4.85)
            {
                double t = _elapsed - 0.45;
                double openAlpha = Math.Min(1.0, t / 0.25);
                if (t > 4.05) openAlpha = Math.Max(0.0, 1.0 - (t - 4.05) / 0.35);

                double vol;
                bool muted = false;
                bool reveal = false;
                int stage;

                if (_mischiefPattern == 1 && t < 3.0)
                {
                    // Rapid DJ scratching between 0% and 100%!
                    stage = (int)(t * 2.4);
                    double dj = Math.Sin(t * 7.5) * 0.5 + 0.5;
                    vol = dj * 105.0;
                    muted = vol < 8.0;
                }
                else if (_mischiefPattern == 2 && t < 3.0)
                {
                    // Stealthy creeping climb from 10% all the way to 110% boost!
                    stage = (int)(t * 1.4);
                    vol = 10.0 + OverlayDrawUtil.SmoothStep(t / 2.8) * 100.0;
                }
                else if (t < 0.90)
                {
                    stage = 0;
                    vol = 46.0 + OverlayDrawUtil.SmoothStep(t / 0.85) * 53.0;
                }
                else if (t < 1.75)
                {
                    stage = 1;
                    vol = 99.0 * (1.0 - OverlayDrawUtil.SmoothStep((t - 0.90) / 0.65));
                    muted = vol < 3.0;
                }
                else if (t < 2.65)
                {
                    stage = 2;
                    vol = OverlayDrawUtil.SmoothStep((t - 1.75) / 0.70) * 110.0;
                }
                else if (t < 3.45)
                {
                    stage = 3;
                    vol = 110.0 - OverlayDrawUtil.SmoothStep((t - 2.65) / 0.60) * 60.0;
                    reveal = true;
                }
                else
                {
                    stage = 4;
                    vol = 50.0;
                    reveal = true;
                }

                if (stage != _stageIndex)
                {
                    _stageIndex = stage;
                    if (stage <= 3)
                    {
                        ctx.Sounds.PlayVolumeChirp();
                    }
                }

                // Reach Clippy's wire arm cheekily down toward the slider thumb!
                double sliderFrac = Math.Max(0.0, Math.Min(1.0, vol / 100.0));
                ctx.Clippy.OverrideArmTipPoint = new Point(78.0 + sliderFrac * 74.0, 186.0);
                ctx.Clippy.AmbientTiltOffsetDeg = (sliderFrac - 0.5) * 18.0;
                ctx.Clippy.OverrideLeftPupil = new Vector((sliderFrac - 0.5) * 7.0, 5.5);
                ctx.Clippy.OverrideRightPupil = new Vector((sliderFrac - 0.5) * 7.0, 5.5);
                ctx.Clippy.Expression = reveal ? ClippyExpression.EagerHelpful : ClippyExpression.Skeptical;

                _effect.SetState(vol, muted, reveal, openAlpha);
                ctx.Overlay.Canvas.InvalidateVisual();
                return true;
            }

            // Finish and restore Clippy cleanly
            ctx.Overlay.Canvas.RemoveEffect("TaskbarVolumeSpoof");
            ctx.Clippy.ClearAmbientOverrides();
            ctx.ResetClippyProps();
            ctx.MoveWindowAtomically(_homeLeft, _homeTop);
            ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
            ctx.ShowFollowUpQuip(
                "Hehe, panicked for a second there, didn't you?! Relax — that was a 100% fake volume slider! Your real Windows audio mixer wasn't touched!",
                "Don't scare me like that!");
            return false;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("TaskbarVolumeSpoof");
            ctx.Clippy.ClearAmbientOverrides();
            _effect = null;
        }
    }
}
