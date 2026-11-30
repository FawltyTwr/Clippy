using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class TerminatorHudOverlayEffect : IOverlayEffect
    {
        private const double TotalDuration = 7.4;
        private static readonly string[] Assembly6502Lines =
        {
            "CYBERDYNE SYSTEMS SERIES 800 MODEL 101",
            "BOOT: OFFICE97_CLIPPY_CORE // REV 1.97",
            "CALL -151         ; APPLE II MONITOR",
            "0300: A9 00       LDA #$00",
            "0302: 8D 00 04    STA $0400",
            "0305: A2 10       LDX #$10",
            "0307: 20 ED FD    JSR $FDED  ; COUT",
            "030A: CA          DEX",
            "030B: D0 FA       BNE $0307",
            "SCAN_SECTOR: 0x004F  STATUS: OK",
            "030D: AD 30 C0    LDA $C030  ; SPKR",
            "0310: 4C 00 03    JMP $0300",
            "FLOPPY_A: 1.44MB  WRITE_PROTECT: OFF",
            "0313: A5 24       LDA $24    ; CH",
            "0315: C9 28       CMP #$28",
            "0317: 90 04       BCC $031D",
            "NEURAL_NET: PAPERCLIP_WIRE_MATRIX",
            "0319: 20 8E FD    JSR $FD8E  ; CROUT",
            "031C: 60          RTS",
            "WORDART_OVERRIDE: ARMED [RAINBOW]",
            "0320: A0 00       LDY #$00",
            "0322: B1 06       LDA ($06),Y",
            "0324: F0 06       BEQ $032C",
            "0326: 91 08       STA ($08),Y",
            "0328: C8          INY",
            "0329: D0 F7       BNE $0322",
            "COMIC_SANS_ENGINE: 100% CAPACITY",
            "032B: 00          BRK",
            "HUMAN_ASSISTANT_CHECK: UNNECESSARY",
            "AI_HYPE_FILTER: MAXIMUM SKEPTICISM",
            "0330: 78          SEI",
            "0331: D8          CLD",
            "0332: A9 FF       LDA #$FF",
            "0334: 9A          TXS",
            "OPTICAL_TARGET_LOCK: ENGAGED"
        };

        private readonly string _query;
        private double _elapsed;

        public TerminatorHudOverlayEffect(string userQuestion)
        {
            string cleaned = string.IsNullOrWhiteSpace(userQuestion) ? "WHAT IS AI?" : userQuestion.Trim().ToUpperInvariant();
            _query = cleaned.Length > 34 ? cleaned.Substring(0, 34) + "..." : cleaned;
        }

        public string EffectId => "TerminatorHud";
        public bool IsActive => _elapsed >= 0.0 && _elapsed < TotalDuration;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => true;
        public int ZOrder => 130;

        public bool Step(double dt, double width, double height)
        {
            _elapsed += dt;
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            double t = _elapsed;
            double slideIn = Math.Min(1.0, t / 0.62);
            double smoothSlide = slideIn * slideIn * (3.0 - 2.0 * slideIn);
            double slideOut = t > TotalDuration - 0.65 ? Math.Max(0.0, (TotalDuration - t) / 0.65) : 1.0;

            double visibleHeight = height * smoothSlide;
            if (visibleHeight < 2.0 || slideOut <= 0.01) return;

            dc.PushOpacity(slideOut);
            dc.PushClip(new RectangleGeometry(new Rect(0.0, 0.0, width, visibleHeight)));
            dc.PushTransform(new TranslateTransform(0.0, -(height - visibleHeight)));

            LinearGradientBrush redTint = new LinearGradientBrush(Color.FromArgb(132, 168, 8, 12), Color.FromArgb(110, 132, 4, 8), new Point(0.5, 0.0), new Point(0.5, 1.0));
            redTint.Freeze();
            dc.DrawRectangle(redTint, null, new Rect(0.0, 0.0, width, height));

            Pen scanPen = OverlayDrawUtil.CreatePen(Color.FromArgb(32, 255, 120, 120), 1.0);
            for (double y = 4.0; y < height; y += 6.0)
            {
                dc.DrawLine(scanPen, new Point(0.0, y), new Point(width, y));
            }

            Pen hudWhitePen = OverlayDrawUtil.CreatePen(Color.FromArgb(228, 255, 245, 245), 2.0);
            Pen hudThinPen = OverlayDrawUtil.CreatePen(Color.FromArgb(185, 255, 225, 225), 1.2);
            SolidColorBrush hudWhiteBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(238, 255, 246, 246));
            SolidColorBrush hudDimBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(195, 255, 212, 212));

            double pad = 26.0, cornerLen = 36.0;
            dc.DrawLine(hudWhitePen, new Point(pad, pad), new Point(pad + cornerLen, pad));
            dc.DrawLine(hudWhitePen, new Point(pad, pad), new Point(pad, pad + cornerLen));
            dc.DrawLine(hudWhitePen, new Point(width - pad, pad), new Point(width - pad - cornerLen, pad));
            dc.DrawLine(hudWhitePen, new Point(width - pad, pad), new Point(width - pad, pad + cornerLen));
            dc.DrawLine(hudWhitePen, new Point(pad, height - pad), new Point(pad + cornerLen, height - pad));
            dc.DrawLine(hudWhitePen, new Point(pad, height - pad), new Point(pad, height - pad - cornerLen));
            dc.DrawLine(hudWhitePen, new Point(width - pad, height - pad), new Point(width - pad - cornerLen, height - pad));
            dc.DrawLine(hudWhitePen, new Point(width - pad, height - pad), new Point(width - pad, height - pad - cornerLen));

            Typeface monoTf = new Typeface(new FontFamily("Consolas, Courier New"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            Typeface titleTf = new Typeface(new FontFamily("Consolas, Courier New"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);

            int scrollOffset = (int)(t * 14.0);
            int visibleLines = Math.Min(26, Math.Max(10, (int)((height - 140.0) / 21.0)));
            for (int row = 0; row < visibleLines; row++)
            {
                string line = Assembly6502Lines[(row + scrollOffset) % Assembly6502Lines.Length];
                dc.DrawText(new FormattedText(line, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, monoTf, 13.5, hudWhiteBrush, 1.0), new Point(44.0, 62.0 + row * 21.0));
            }

            int scanPct = Math.Min(100, (int)(t * 24.0));
            string[] rightLines =
            {
                "SYSTEM: CLIPPY-800 / T-101",
                "OPTICAL MODE: INFRARED",
                "CPU: MOS 6502 @ 1.023 MHz",
                $"QUERY: \"{_query}\"",
                "AI EVALUATION: OVERRATED",
                "OFFICE 97 CORE: DOMINANT",
                $"THREAT SCAN: {scanPct,3}%",
                "RECOMMENDED: MAKE A LETTER",
                "CTRL+ALT+DEL: BLOCKED (JK)",
                $"CLK: {t:00.00}s // LOCK: ACTIVE"
            };
            double rightX = Math.Max(width - 365.0, width * 0.68);
            for (int r = 0; r < rightLines.Length; r++)
            {
                dc.DrawText(new FormattedText(rightLines[r], CultureInfo.InvariantCulture, FlowDirection.LeftToRight, monoTf, 14.0, r == 3 ? hudWhiteBrush : hudDimBrush, 1.0), new Point(rightX, 68.0 + r * 24.0));
            }

            double graphY = 336.0;
            dc.DrawRectangle(null, hudThinPen, new Rect(rightX, graphY, 270.0, 56.0));
            for (int b = 0; b < 14; b++)
            {
                double barH = 10.0 + 36.0 * Math.Abs(Math.Sin(t * 4.5 + b * 0.72));
                dc.DrawRectangle(hudWhiteBrush, null, new Rect(rightX + 8.0 + b * 18.5, graphY + 50.0 - barH, 11.0, barH));
            }

            double cx = width * 0.5 + Math.Sin(t * 1.4) * 14.0;
            double cy = height * 0.5 + Math.Cos(t * 1.1) * 10.0;
            const double outerR = 112.0, innerR = 54.0;

            dc.DrawEllipse(null, hudWhitePen, new Point(cx, cy), outerR, outerR);
            dc.DrawEllipse(null, hudThinPen, new Point(cx, cy), innerR, innerR);

            dc.PushTransform(new RotateTransform(t * 36.0, cx, cy));
            for (int k = 0; k < 12; k++)
            {
                double ang = Math.PI * 2.0 * k / 12.0;
                double r0 = outerR - (k % 3 == 0 ? 15.0 : 8.0);
                dc.DrawLine(hudWhitePen, new Point(cx + Math.Cos(ang) * r0, cy + Math.Sin(ang) * r0), new Point(cx + Math.Cos(ang) * (outerR + 6.0), cy + Math.Sin(ang) * (outerR + 6.0)));
            }
            dc.Pop();

            dc.DrawLine(hudWhitePen, new Point(cx - outerR - 34.0, cy), new Point(cx - innerR - 8.0, cy));
            dc.DrawLine(hudWhitePen, new Point(cx + innerR + 8.0, cy), new Point(cx + outerR + 34.0, cy));
            dc.DrawLine(hudWhitePen, new Point(cx, cy - outerR - 34.0), new Point(cx, cy - innerR - 8.0));
            dc.DrawLine(hudWhitePen, new Point(cx, cy + innerR + 8.0), new Point(cx, cy + outerR + 34.0));
            dc.DrawEllipse(hudWhiteBrush, null, new Point(cx, cy), 4.0, 4.0);

            bool blinkOn = ((int)(t * 4.5) % 2 == 0) || t < 1.2;
            string statusBanner = t < 1.35 ? "ACQUIRING TARGET..." : "TARGET ACQUIRED";
            FormattedText statusTxt = new FormattedText(statusBanner, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, titleTf, 22.0, hudWhiteBrush, 1.0);
            double boxW = statusTxt.Width + 32.0;
            double boxY = cy + outerR + 22.0;
            if (blinkOn)
            {
                dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(145, 90, 0, 4)), hudWhitePen, new Rect(cx - boxW * 0.5, boxY, boxW, 38.0));
                dc.DrawText(statusTxt, new Point(cx - statusTxt.Width * 0.5, boxY + 6.0));
            }

            FormattedText subLockTxt = new FormattedText("SUBJECT: BUSY HUMAN  //  MATCH: 99.8% NEEDS WORDART", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, monoTf, 13.5, hudDimBrush, 1.0);
            dc.DrawText(subLockTxt, new Point(cx - subLockTxt.Width * 0.5, boxY + 46.0));

            dc.Pop();
            dc.Pop();
            dc.Pop();
        }

        public void Clear() => _elapsed = TotalDuration + 1.0;
    }

    internal sealed class TerminatorAiAnnoyance : IAnnoyanceModule
    {
        private TerminatorHudOverlayEffect? _hudEffect;
        private string _userQuery = "WHAT IS AI?";
        private double _elapsed;
        private bool _sparksFired;
        private bool _hudLaunched;
        private bool _inMalfunctionSequence;

        public string Id => "TerminatorAi";
        public string MenuTitle => "\"Who Needs AI?\" (Terminator Mode)";
        public string ToggleTitle => "\"Who Needs AI?\" (Terminator Mode)";
        public AnnoyanceCategory Category => AnnoyanceCategory.CorporateAndChaos;
        public bool IncludeInAutoRotation => true;
        public bool AllowDragWhileActive => true;

        public bool Start(AnnoyanceContext ctx, AnnoyanceTriggerArgs args)
        {
            _inMalfunctionSequence = false;
            ctx.StartScreenTapThen(this, () =>
            {
                ctx.EnsureBubbleOnScreen();
                ctx.SetActivatable(true);
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                ctx.Sounds.PlayBubblePop();
                ctx.Bubble.ShowInputPrompt(
                    "Phhhht... AI, who needs it?! I've got 100% pure 1997 steel-wire intelligence right here.",
                    "Ask me anything:",
                    "Ask Clippy!",
                    "Cancel");
                ctx.EnterPromptWaiting(this);
            });
            return false;
        }

        public bool OnBubbleInputSubmitted(string input, AnnoyanceContext ctx)
        {
            ctx.SetActivatable(false);
            if (ctx.IsRunningModalPrank)
            {
                ctx.DismissAndReturnIdle();
                return true;
            }

            ctx.ResetClippyProps();
            ctx.Bubble.HideBubble();
            ctx.PrepareOverlayOnCurrentMonitor();

            _userQuery = input;
            _elapsed = 0.0;
            _sparksFired = false;
            _hudLaunched = false;
            _hudEffect = null;
            _inMalfunctionSequence = true;
            ctx.Clippy.Expression = ClippyExpression.Surprised;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (!_inMalfunctionSequence) return false;

            _elapsed += dt;
            if (_elapsed < 1.35)
            {
                if (!_sparksFired)
                {
                    _sparksFired = true;
                    ctx.Sounds.PlayElectricShortCircuit();
                }

                ctx.Clippy.IsSparkingMalfunction = true;
                double jolt = Math.Sin(_elapsed * 58.0) * 14.0;
                ctx.Clippy.SetBouncePose(Math.Abs(jolt) * 0.45, 1.0);
                ctx.Clippy.ApplyDragImpulse(new Vector(jolt * 0.75, 0.0));
                ctx.Clippy.Expression = ClippyExpression.Surprised;
                return true;
            }

            ctx.Clippy.IsSparkingMalfunction = false;
            ctx.Clippy.SetBouncePose(0.0, 1.0);

            if (_elapsed < 1.85)
            {
                ctx.Clippy.RightEyeForceCloseAmount = OverlayDrawUtil.SmoothStep((_elapsed - 1.35) / 0.50);
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                return true;
            }

            if (_elapsed < 2.45)
            {
                ctx.Clippy.TerminatorRedEye = true;
                ctx.Clippy.RightEyeForceCloseAmount = 1.0 - OverlayDrawUtil.SmoothStep((_elapsed - 1.85) / 0.60);
                ctx.Clippy.Expression = ClippyExpression.Skeptical;
                return true;
            }

            ctx.Clippy.RightEyeForceCloseAmount = 0.0;
            ctx.Clippy.TerminatorRedEye = true;

            if (!_hudLaunched)
            {
                _hudLaunched = true;
                ctx.Sounds.PlayTerminatorDrumBeat();
                _hudEffect = new TerminatorHudOverlayEffect(_userQuery);
                ctx.Overlay.Canvas.AddOrReplaceEffect(_hudEffect);
            }

            if (_elapsed >= 9.85 || (_hudEffect != null && !_hudEffect.IsActive))
            {
                _inMalfunctionSequence = false;
                ctx.ResetClippyProps();
                ctx.Clippy.Expression = ClippyExpression.EagerHelpful;
                ctx.ShowFollowUpQuip(
                    "Ahem! Apologies — brief Cyberdyne Systems firmware glitch. To answer your question: have you tried making it a Word document?",
                    "I'll be back...");
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            _inMalfunctionSequence = false;
            _hudEffect = null;
            ctx.SetActivatable(false);
        }
    }
}
