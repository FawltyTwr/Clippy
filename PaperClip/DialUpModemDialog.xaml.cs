using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PaperClip
{
    public sealed class ModemIllustrationCanvas : FrameworkElement
    {
        private static readonly string[] LedLabels = { "MR", "TR", "SD", "RD", "CD", "OH" };

        private readonly Brush _beigeTopBrush;
        private readonly Brush _beigeFrontBrush;
        private readonly Pen _chassisBorderPen;
        private readonly Pen _ventPen;
        private readonly Pen _cordPen;
        private readonly Pen _globeWirePen;
        private readonly Pen _globeRimPen;
        private readonly Brush _globeFillBrush;
        private readonly Brush _ledOffBrush;
        private readonly Brush _ledGreenBrush;
        private readonly Brush _ledAmberBrush;
        private readonly Brush _ledRedBrush;

        private double _animTime;
        private int _rngTick;

        public bool IsCarrierDropped { get; set; }
        public double ProgressFraction { get; set; }

        public ModemIllustrationCanvas()
        {
            Focusable = false;

            SolidColorBrush beigeTop = new SolidColorBrush(Color.FromRgb(235, 230, 214));
            beigeTop.Freeze();
            _beigeTopBrush = beigeTop;

            SolidColorBrush beigeFront = new SolidColorBrush(Color.FromRgb(42, 45, 52));
            beigeFront.Freeze();
            _beigeFrontBrush = beigeFront;

            _chassisBorderPen = CreatePen(Color.FromRgb(70, 68, 60), 1.4);
            _ventPen = CreatePen(Color.FromRgb(185, 180, 164), 1.2);
            _cordPen = CreatePen(Color.FromRgb(58, 62, 74), 2.2);
            _globeWirePen = CreatePen(Color.FromRgb(110, 240, 195), 1.1);
            _globeRimPen = CreatePen(Color.FromRgb(16, 62, 118), 1.8);

            RadialGradientBrush globeFill = new RadialGradientBrush(
                Color.FromRgb(36, 128, 196),
                Color.FromRgb(12, 48, 108));
            globeFill.GradientOrigin = new Point(0.32, 0.30);
            globeFill.Freeze();
            _globeFillBrush = globeFill;

            SolidColorBrush ledOff = new SolidColorBrush(Color.FromRgb(64, 68, 72));
            ledOff.Freeze();
            _ledOffBrush = ledOff;

            SolidColorBrush ledGreen = new SolidColorBrush(Color.FromRgb(50, 255, 90));
            ledGreen.Freeze();
            _ledGreenBrush = ledGreen;

            SolidColorBrush ledAmber = new SolidColorBrush(Color.FromRgb(255, 200, 40));
            ledAmber.Freeze();
            _ledAmberBrush = ledAmber;

            SolidColorBrush ledRed = new SolidColorBrush(Color.FromRgb(255, 48, 48));
            ledRed.Freeze();
            _ledRedBrush = ledRed;
        }

        public void StepAnimation(double dt)
        {
            _animTime += dt;
            _rngTick++;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double w = ActualWidth > 0 ? ActualWidth : 410.0;
            double h = ActualHeight > 0 ? ActualHeight : 84.0;

            // 1. Classic beige external 56k Sportster Faxmodem box on the left
            Rect topShell = new Rect(16.0, 14.0, 178.0, 32.0);
            Rect frontPanel = new Rect(16.0, 42.0, 178.0, 28.0);
            dc.DrawRoundedRectangle(_beigeTopBrush, _chassisBorderPen, topShell, 4.0, 4.0);
            dc.DrawRoundedRectangle(_beigeFrontBrush, _chassisBorderPen, frontPanel, 3.0, 3.0);

            // Top cooling vents
            for (int v = 0; v < 9; v++)
            {
                double vx = 30.0 + v * 12.0;
                dc.DrawLine(_ventPen, new Point(vx, 19.0), new Point(vx, 36.0));
            }

            // "56K V.90" badge
            FormattedText badge = new FormattedText(
                "56K FAXMODEM",
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface("Tahoma"),
                8.5,
                Brushes.DimGray,
                1.0);
            dc.DrawText(badge, new Point(126.0, 22.0));

            // 6 front-panel status LEDs
            for (int i = 0; i < LedLabels.Length; i++)
            {
                double lx = 32.0 + i * 26.0;
                Point ledCenter = new Point(lx, 52.0);

                Brush ledBrush;
                if (IsCarrierDropped)
                {
                    ledBrush = (_rngTick / 3 + i) % 2 == 0 ? _ledRedBrush : _ledOffBrush;
                }
                else
                {
                    bool active = i == 0 || i == 1 || i == 5 ||
                                  ((_rngTick + i * 3) % 4 != 0 && ProgressFraction > 0.08);
                    ledBrush = !active
                        ? _ledOffBrush
                        : (i == 2 || i == 3 ? _ledAmberBrush : _ledGreenBrush);
                }

                dc.DrawEllipse(ledBrush, null, ledCenter, 3.6, 3.6);

                FormattedText lbl = new FormattedText(
                    LedLabels[i],
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Consolas"),
                    7.5,
                    Brushes.LightGray,
                    1.0);
                dc.DrawText(lbl, new Point(lx - 4.5, 57.5));
            }

            // 2. Telephone wire + glowing data packets traveling to the 90s Internet Globe
            Point wireStart = new Point(194.0, 46.0);
            Point wireEnd = new Point(w - 86.0, 44.0);

            StreamGeometry cord = new StreamGeometry();
            using (StreamGeometryContext ctx = cord.Open())
            {
                ctx.BeginFigure(wireStart, isFilled: false, isClosed: false);
                int coils = 10;
                for (int c = 1; c <= coils; c++)
                {
                    double t = (double)c / coils;
                    double x = wireStart.X + (wireEnd.X - wireStart.X) * t;
                    double waveY = 45.0 + (IsCarrierDropped ? 0.0 : Math.Sin(c * Math.PI + _animTime * 16.0) * 6.5);
                    ctx.LineTo(new Point(x, waveY), isStroked: true, isSmoothJoin: true);
                }
            }
            cord.Freeze();
            dc.DrawGeometry(null, _cordPen, cord);

            if (!IsCarrierDropped)
            {
                double pulseT = (_animTime * 1.45) % 1.0;
                double px = wireStart.X + (wireEnd.X - wireStart.X) * pulseT;
                dc.DrawEllipse(_ledAmberBrush, null, new Point(px, 45.0), 4.5, 4.5);
            }
            else
            {
                // Red disconnect 'X' right over the snapped phone line!
                Pen redXPen = CreatePen(Color.FromRgb(210, 24, 24), 3.0);
                double midX = (wireStart.X + wireEnd.X) * 0.5;
                dc.DrawLine(redXPen, new Point(midX - 9.0, 36.0), new Point(midX + 9.0, 54.0));
                dc.DrawLine(redXPen, new Point(midX - 9.0, 54.0), new Point(midX + 9.0, 36.0));
            }

            // 3. Spinning 90s Wireframe Information Superhighway Globe on the right
            Point globeCenter = new Point(w - 52.0, h * 0.5);
            const double globeR = 27.0;
            dc.DrawEllipse(_globeFillBrush, _globeRimPen, globeCenter, globeR, globeR);

            // Latitude lines
            dc.DrawLine(_globeWirePen, new Point(globeCenter.X - globeR, globeCenter.Y), new Point(globeCenter.X + globeR, globeCenter.Y));
            dc.DrawLine(_globeWirePen, new Point(globeCenter.X - globeR * 0.84, globeCenter.Y - globeR * 0.52), new Point(globeCenter.X + globeR * 0.84, globeCenter.Y - globeR * 0.52));
            dc.DrawLine(_globeWirePen, new Point(globeCenter.X - globeR * 0.84, globeCenter.Y + globeR * 0.52), new Point(globeCenter.X + globeR * 0.84, globeCenter.Y + globeR * 0.52));

            // Rotating longitude meridians
            double spin = IsCarrierDropped ? 0.4 : (_animTime * 1.2) % 1.0;
            for (int m = 0; m < 3; m++)
            {
                double phase = (spin + m / 3.0) % 1.0;
                double rx = Math.Max(2.0, Math.Abs(Math.Cos(phase * Math.PI)) * globeR);
                dc.DrawEllipse(null, _globeWirePen, globeCenter, rx, globeR);
            }
        }

        private static Pen CreatePen(Color c, double thickness)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            Pen p = new Pen(b, thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            p.Freeze();
            return p;
        }
    }

    public sealed partial class DialUpModemDialog : Window
    {
        private static readonly string[] ServiceTitles =
        {
            "Connecting to AltaVista & Encarta '98 (56k V.90)",
            "Dial-Up Networking — Ask Jeeves '98 Research",
            "Connecting to GeoCities WebRing via CompuServe",
            "Dialing Netscape Navigator 4.08 Knowledge Base"
        };

        private static readonly string[] LandlineAbortMessages =
        {
            "ERROR 678 — CARRIER LOST AT 99%: Somebody downstairs picked up the kitchen landline!",
            "ERROR 678 — NO CARRIER AT 99%: Someone lifted the hallway extension to order Dial-A-Pizza!",
            "ERROR 680 — LINE DROPPED AT 99%: Incoming fax machine screech on the family phone line!",
            "ERROR 678 — DISCONNECTED AT 99%: Somebody unplugged the phone splitter to vacuum the stairs!"
        };

        private readonly SoundEffects _sounds;
        private readonly DispatcherTimer _timer;
        private readonly int _variantIndex;
        private double _elapsedSeconds;
        private bool _secondScreechPlayed;
        private bool _abortedAt99;
        private double _postAbortSeconds;

        public bool AbortedAt99 => _abortedAt99;

        internal DialUpModemDialog(SoundEffects sounds, int variantIndex)
        {
            InitializeComponent();
            _sounds = sounds;
            _variantIndex = Math.Abs(variantIndex);

            TitleBarText.Text = ServiceTitles[_variantIndex % ServiceTitles.Length];
            DisconnectAlertText.Text = LandlineAbortMessages[_variantIndex % LandlineAbortMessages.Length];

            Rect workArea = SystemParameters.WorkArea;
            Left = workArea.Left + (workArea.Width - Width) * 0.5;
            Top = workArea.Top + (workArea.Height - Height) * 0.44;

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(75)
            };
            _timer.Tick += Timer_Tick;

            Loaded += DialUpModemDialog_Loaded;
            Closed += DialUpModemDialog_Closed;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.ApplyOverlayNoActivateStyle(hwnd, clickThrough: false);
            NativeMethods.AttachNoActivateHook(HwndSource.FromHwnd(hwnd));
        }

        private void DialUpModemDialog_Loaded(object sender, RoutedEventArgs e)
        {
            _sounds.PlayDialUpHandshake();
            _timer.Start();
        }

        private void DialUpModemDialog_Closed(object? sender, EventArgs e)
        {
            _timer.Stop();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            const double dt = 0.075;
            _elapsedSeconds += dt;
            ModemCanvas.StepAnimation(dt);

            if (_abortedAt99)
            {
                _postAbortSeconds += dt;
                if (_postAbortSeconds >= 3.5)
                {
                    Close();
                }
                return;
            }

            // Crawl dramatically up to 99%, pause tantalizingly, then drop carrier!
            int percent;
            if (_elapsedSeconds < 0.9)
            {
                percent = (int)(_elapsedSeconds / 0.9 * 18.0);
                StatusLineText.Text = "Dialing 0845-1997-CLIPPY (Tone)...";
                BaudRateText.Text = "Waiting for dial tone...";
            }
            else if (_elapsedSeconds < 2.1)
            {
                percent = 18 + (int)((_elapsedSeconds - 0.9) / 1.2 * 34.0);
                StatusLineText.Text = "Negotiating V.90 / K56flex carrier screech...";
                BaudRateText.Text = "Handshake: 28,800 -> 33,600 -> 49,333 bps";
            }
            else if (_elapsedSeconds < 3.5)
            {
                if (!_secondScreechPlayed)
                {
                    _secondScreechPlayed = true;
                    _sounds.PlayDialUpHandshake();
                }

                percent = 52 + (int)((_elapsedSeconds - 2.1) / 1.4 * 36.0);
                StatusLineText.Text = "Verifying username (clippy_97@compuserve.com)...";
                BaudRateText.Text = "Connected at 49,333 bps (V.42bis compression)";
            }
            else if (_elapsedSeconds < 4.9)
            {
                percent = Math.Min(99, 88 + (int)((_elapsedSeconds - 3.5) / 0.95 * 11.0));
                StatusLineText.Text = percent < 99
                    ? "Querying AltaVista & Encarta '98 Disc 2..."
                    : "Downloading answer GIF (99% — 4 bytes remaining!)...";
                BaudRateText.Text = "Receiving at 3.1 KB/sec (Est. 1 second left!)";
            }
            else
            {
                // 99% KITCHEN LANDLINE DISCONNECT!
                _abortedAt99 = true;
                percent = 99;
                ModemCanvas.IsCarrierDropped = true;
                StatusLineText.Text = "NO CARRIER — Line interrupted by extension pickup!";
                BaudRateText.Text = "0 bps (Line busy: BEEP-BEEP-BEEP)";
                BaudRateText.Foreground = Brushes.DarkRed;

                SolidColorBrush errorBarBrush = new SolidColorBrush(Color.FromRgb(183, 28, 28));
                errorBarBrush.Freeze();
                ProgressFillBar.Background = errorBarBrush;

                DisconnectAlertBorder.Visibility = Visibility.Visible;
                HangUpButton.Content = "Close";
                _sounds.PlayDialUpDisconnectBusy();
            }

            ModemCanvas.ProgressFraction = percent / 100.0;
            PercentText.Text = $"{percent}%";

            double maxBarWidth = Math.Max(0.0, ProgressTrackGrid.ActualWidth);
            ProgressFillBar.Width = maxBarWidth * (percent / 100.0);
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void HangUpButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }
    }
}
