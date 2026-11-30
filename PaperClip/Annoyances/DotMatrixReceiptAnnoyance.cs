using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PaperClip.Annoyances
{
    internal sealed class DotMatrixReceiptOverlayEffect : IOverlayEffect
    {
        private static readonly string[] HeaderTitles =
        {
            "OFFICE '97 PRODUCTIVITY AUDIT",
            "CLIPPY SYNERGY METER v1.94",
            "DAILY WORKDAY RECEIPT #404"
        };

        private static readonly (string Label, int Min, int Max)[] LineItemPool =
        {
            ("PANIC ALT-TABS", 6, 28),
            ("BLANK MONITOR STARES", 2, 11),
            ("UNNECESSARY MEETINGS", 1, 6),
            ("INBOX REFRESH CHECKS", 8, 34),
            ("'PER MY LAST EMAIL'", 1, 9),
            ("OPEN BROWSER TABS", 14, 67),
            ("TEA / COFFEE BREAKS", 2, 7),
            ("CLIPPY DISMISSALS", 3, 19),
            ("CTRL+S PARANOIA SAVES", 9, 45),
            ("PRETENDING TO TYPE", 2, 12),
            ("SNACK DRAWER RAIDS", 1, 5),
            ("MEME BREAKS (SECRET)", 2, 14)
        };

        private static readonly string[] BalanceDueLines =
        {
            "12 FLOPPY DISKS (3.5\")",
            "3 CUPS LUKEWARM COFFEE",
            "1.44 MB OF PURE SYNERGY",
            "42 BYTES OF MOTIVATION",
            "1 UNUSED MOUSEPAD"
        };

        private static readonly string[] StampTextPool =
        {
            "AUDIT COMPLETE",
            "PAID IN EXPOSURE",
            "NEEDS MORE WORDART",
            "HR NOTIFIED"
        };

        private readonly List<string> _lines = new List<string>(18);
        private readonly Action _onPrintLineSound;

        private Color _barTint = Color.FromRgb(218, 242, 220);
        private Color _paperBase = Color.FromRgb(250, 252, 246);
        private bool _rightSide = true;
        private string _stampText = "AUDIT COMPLETE";
        private double _elapsed;
        private int _printedLines;
        private double _nextLineTimer;
        private double _holdElapsed;
        private double _tearFallElapsed = -1.0;
        private bool _isActive;

        public DotMatrixReceiptOverlayEffect(Action onPrintLineSound)
        {
            _onPrintLineSound = onPrintLineSound;
        }

        public string EffectId => "DotMatrixReceipt";
        public bool IsActive => _isActive;
        public bool CountsAsPaint => false;
        public bool WantsCursorTracking => false;
        public bool RenderAboveClippy => false;
        public int ZOrder => 105;

        public void Begin(Random rng)
        {
            _lines.Clear();
            _rightSide = rng.Next(2) == 0;

            // Random 1994 paper stock: Classic Green-Bar, Ledger Blue-Bar, or Vintage Cream!
            int stock = rng.Next(3);
            if (stock == 0)
            {
                _paperBase = Color.FromRgb(250, 253, 248);
                _barTint = Color.FromRgb(214, 242, 216);
            }
            else if (stock == 1)
            {
                _paperBase = Color.FromRgb(248, 251, 255);
                _barTint = Color.FromRgb(212, 232, 252);
            }
            else
            {
                _paperBase = Color.FromRgb(252, 248, 234);
                _barTint = Color.FromRgb(242, 234, 208);
            }

            string title = HeaderTitles[rng.Next(HeaderTitles.Length)];
            _lines.Add("==============================");
            _lines.Add(title);
            _lines.Add($"DATE: {DateTime.Now:dd-MMM-1997  HH:mm}");
            _lines.Add("------------------------------");

            // Pick 6 unique randomized workday items
            List<int> indices = new List<int>(LineItemPool.Length);
            for (int i = 0; i < LineItemPool.Length; i++) indices.Add(i);
            for (int i = 0; i < 6; i++)
            {
                int pick = rng.Next(indices.Count);
                var item = LineItemPool[indices[pick]];
                indices.RemoveAt(pick);
                int qty = rng.Next(item.Min, item.Max + 1);
                string left = item.Label.PadRight(23).Substring(0, 23);
                _lines.Add($"{left} {qty,4}x");
            }

            _lines.Add("------------------------------");
            _lines.Add("BALANCE DUE:");
            _lines.Add("  " + BalanceDueLines[rng.Next(BalanceDueLines.Length)]);
            _lines.Add("==============================");
            _lines.Add("THANK YOU FOR COMPUTING!");

            _stampText = StampTextPool[rng.Next(StampTextPool.Length)];
            _elapsed = 0.0;
            _printedLines = 1;
            _nextLineTimer = 0.24;
            _holdElapsed = 0.0;
            _tearFallElapsed = -1.0;
            _isActive = true;
            _onPrintLineSound();
        }

        public bool Step(double dt, double width, double height)
        {
            if (!_isActive) return false;
            _elapsed += dt;

            if (_printedLines < _lines.Count)
            {
                _nextLineTimer -= dt;
                if (_nextLineTimer <= 0.0)
                {
                    _printedLines++;
                    _nextLineTimer = 0.28;
                    if (_printedLines % 2 == 1 || _printedLines == _lines.Count)
                    {
                        _onPrintLineSound();
                    }
                }
                return true;
            }

            if (_tearFallElapsed < 0.0)
            {
                _holdElapsed += dt;
                if (_holdElapsed >= 5.6)
                {
                    _tearFallElapsed = 0.0;
                }
                return true;
            }

            _tearFallElapsed += dt;
            if (_tearFallElapsed >= 1.25)
            {
                _isActive = false;
            }
            return true;
        }

        public void Render(DrawingContext dc, double width, double height)
        {
            if (!_isActive) return;

            const double paperW = 312.0;
            const double lineH = 21.0;
            const double topSlotH = 26.0;
            double x = _rightSide ? Math.Max(18.0, width - paperW - 28.0) : 28.0;
            double visiblePaperH = 38.0 + _printedLines * lineH + (_printedLines >= _lines.Count ? 42.0 : 0.0);

            double fallY = _tearFallElapsed >= 0.0 ? _tearFallElapsed * _tearFallElapsed * 820.0 : 0.0;
            double fallTilt = _tearFallElapsed >= 0.0 ? (_rightSide ? -1.0 : 1.0) * _tearFallElapsed * 14.0 : 0.0;
            double fadeOut = _tearFallElapsed >= 0.0 ? Math.Max(0.0, 1.0 - _tearFallElapsed / 1.25) : 1.0;

            // 1. Chunky 1994 beige tractor-feed printer housing bar along the top monitor edge
            double printerAlpha = _tearFallElapsed >= 0.0 ? Math.Max(0.0, 1.0 - _tearFallElapsed * 2.5) : 1.0;
            if (printerAlpha > 0.02)
            {
                dc.PushOpacity(printerAlpha);
                LinearGradientBrush beigePlastic = new LinearGradientBrush(
                    Color.FromRgb(218, 212, 192),
                    Color.FromRgb(166, 160, 140),
                    new Point(0.5, 0.0),
                    new Point(0.5, 1.0));
                beigePlastic.Freeze();
                Pen plasticBorder = OverlayDrawUtil.CreatePen(Color.FromRgb(78, 74, 64), 1.6);
                dc.DrawRoundedRectangle(beigePlastic, plasticBorder, new Rect(x - 16.0, 0.0, paperW + 32.0, topSlotH), 4.0, 4.0);
                // Dark paper-feed slot + blinking green power LED
                dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromRgb(26, 28, 30)), null, new Rect(x - 4.0, topSlotH - 7.0, paperW + 8.0, 6.0));
                bool ledOn = ((int)(_elapsed * 6.0) % 2 == 0) || _printedLines >= _lines.Count;
                dc.DrawEllipse(OverlayDrawUtil.CreateBrush(ledOn ? Color.FromRgb(42, 232, 74) : Color.FromRgb(32, 92, 42)), null, new Point(x + paperW + 2.0, 11.0), 3.5, 3.5);
                dc.Pop();
            }

            if (fadeOut <= 0.02) return;

            dc.PushOpacity(fadeOut);
            dc.PushTransform(new TranslateTransform(0.0, fallY));
            dc.PushTransform(new RotateTransform(fallTilt, x + paperW * 0.5, topSlotH));

            // 2. Soft shadow behind continuous perforated receipt paper
            Rect paperRect = new Rect(x, topSlotH - 2.0, paperW, visiblePaperH);
            dc.DrawRectangle(OverlayDrawUtil.CreateBrush(Color.FromArgb(85, 0, 0, 0)), null, new Rect(paperRect.X + 5.0, paperRect.Y + 6.0, paperRect.Width, paperRect.Height));

            // Paper body with serrated tear-off bottom edge
            StreamGeometry sheet = new StreamGeometry();
            using (StreamGeometryContext ctx = sheet.Open())
            {
                ctx.BeginFigure(new Point(paperRect.Left, paperRect.Top), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(paperRect.Right, paperRect.Top), isStroked: true, isSmoothJoin: false);
                ctx.LineTo(new Point(paperRect.Right, paperRect.Bottom - 6.0), isStroked: true, isSmoothJoin: false);
                const int teeth = 24;
                double toothW = paperW / teeth;
                for (int t = teeth - 1; t >= 0; t--)
                {
                    double tx = paperRect.Left + t * toothW;
                    ctx.LineTo(new Point(tx + toothW * 0.5, paperRect.Bottom), isStroked: true, isSmoothJoin: false);
                    ctx.LineTo(new Point(tx, paperRect.Bottom - 6.0), isStroked: true, isSmoothJoin: false);
                }
            }
            sheet.Freeze();

            dc.DrawGeometry(OverlayDrawUtil.CreateBrush(_paperBase), OverlayDrawUtil.CreatePen(Color.FromRgb(146, 148, 138), 1.2), sheet);

            // Clip alternating green-bar stripes inside sheet
            dc.PushClip(sheet);
            SolidColorBrush barBrush = OverlayDrawUtil.CreateBrush(_barTint);
            for (double by = paperRect.Top + 14.0; by < paperRect.Bottom; by += lineH * 2.0)
            {
                dc.DrawRectangle(barBrush, null, new Rect(paperRect.Left + 22.0, by, paperW - 44.0, lineH));
            }

            // Perforated tractor-feed side tear strips & circular sprocket holes!
            Pen perfPen = new Pen(OverlayDrawUtil.CreateBrush(Color.FromArgb(145, 136, 142, 132)), 1.0) { DashStyle = DashStyles.Dash };
            perfPen.Freeze();
            dc.DrawLine(perfPen, new Point(paperRect.Left + 20.0, paperRect.Top), new Point(paperRect.Left + 20.0, paperRect.Bottom));
            dc.DrawLine(perfPen, new Point(paperRect.Right - 20.0, paperRect.Top), new Point(paperRect.Right - 20.0, paperRect.Bottom));

            SolidColorBrush holeFill = OverlayDrawUtil.CreateBrush(Color.FromArgb(165, 42, 46, 52));
            for (double hy = paperRect.Top + 12.0; hy < paperRect.Bottom - 8.0; hy += 18.0)
            {
                dc.DrawEllipse(holeFill, null, new Point(paperRect.Left + 10.0, hy), 3.6, 3.6);
                dc.DrawEllipse(holeFill, null, new Point(paperRect.Right - 10.0, hy), 3.6, 3.6);
            }

            // 3. Monospaced dot-matrix printed lines!
            Typeface monoTf = new Typeface(new FontFamily("Consolas, Courier New"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            SolidColorBrush inkBrush = OverlayDrawUtil.CreateBrush(Color.FromRgb(34, 40, 48));

            for (int i = 0; i < _printedLines && i < _lines.Count; i++)
            {
                FormattedText ft = new FormattedText(_lines[i], CultureInfo.InvariantCulture, FlowDirection.LeftToRight, monoTf, 12.2, inkBrush, 1.0);
                dc.DrawText(ft, new Point(paperRect.Left + 28.0, paperRect.Top + 14.0 + i * lineH));
            }

            // Red rubber audit stamp at the bottom once printing finishes!
            if (_printedLines >= _lines.Count)
            {
                Point stampCenter = new Point(paperRect.Left + paperW * 0.5, paperRect.Bottom - 26.0);
                dc.PushTransform(new RotateTransform(-7.0, stampCenter.X, stampCenter.Y));
                Pen stampPen = OverlayDrawUtil.CreatePen(Color.FromArgb(195, 198, 28, 34), 2.2);
                SolidColorBrush stampBrush = OverlayDrawUtil.CreateBrush(Color.FromArgb(205, 198, 28, 34));
                FormattedText sft = new FormattedText(_stampText, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, monoTf, 14.0, stampBrush, 1.0);
                Rect sr = new Rect(stampCenter.X - sft.Width * 0.5 - 10.0, stampCenter.Y - 12.0, sft.Width + 20.0, 24.0);
                dc.DrawRoundedRectangle(null, stampPen, sr, 3.0, 3.0);
                dc.DrawText(sft, new Point(stampCenter.X - sft.Width * 0.5, stampCenter.Y - 8.5));
                dc.Pop();
            }

            dc.Pop(); // clip
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }

        public void Clear()
        {
            _lines.Clear();
            _isActive = false;
        }
    }

    internal sealed class DotMatrixReceiptAnnoyance : IAnnoyanceModule
    {
        private DotMatrixReceiptOverlayEffect? _effect;

        public string Id => "DotMatrixReceipt";
        public string MenuTitle => "Dot-Matrix Productivity Receipt";
        public string ToggleTitle => "Dot-Matrix Productivity Receipt";
        public AnnoyanceCategory Category => AnnoyanceCategory.Retro90s;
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

            _effect = new DotMatrixReceiptOverlayEffect(() => ctx.Sounds.PlayDotMatrixPrint());
            _effect.Begin(ctx.Rng);
            ctx.Overlay.Canvas.AddOrReplaceEffect(_effect);

            ctx.Clippy.Expression = ClippyExpression.Skeptical;
            return true;
        }

        public bool Step(double dt, AnnoyanceContext ctx)
        {
            if (_effect == null || !_effect.IsActive)
            {
                ctx.ResetClippyProps();
                ctx.DismissAndReturnIdle();
                return false;
            }

            return true;
        }

        public void Stop(AnnoyanceContext ctx)
        {
            ctx.Overlay.Canvas.RemoveEffect("DotMatrixReceipt");
            _effect = null;
        }
    }
}
