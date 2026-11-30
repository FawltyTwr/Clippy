using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PaperClip
{
    public enum WorkdayClusterKind : byte
    {
        FreeSpace = 0,
        TeaBreak = 1,
        UnreadEmail = 2,
        BlankStare = 3,
        StackOverflowCopy = 4,
        ActualWork = 5
    }

    public sealed class DefragClusterCanvas : FrameworkElement
    {
        private const int Columns = 30;
        private const int Rows = 10;
        private const int TotalClusters = Columns * Rows;

        private readonly WorkdayClusterKind[] _clusters = new WorkdayClusterKind[TotalClusters];
        private readonly Random _rng = new Random(1998);

        private readonly Brush _freeBrush;
        private readonly Brush _teaBrush;
        private readonly Brush _emailBrush;
        private readonly Brush _stareBrush;
        private readonly Brush _copyBrush;
        private readonly Brush _workBrush;
        private readonly Brush _readingBrush;
        private readonly Brush _writingBrush;
        private readonly Pen _cellBorderPen;
        private readonly Pen _bevelHighlightPen;

        private int _compactedWriteHead = 18;
        private int _scanReadHead = 45;
        private int _activeReadIndex = -1;
        private int _activeWriteIndex = -1;
        private WorkdayClusterKind _inFlightKind = WorkdayClusterKind.UnreadEmail;
        private bool _holdingInFlight;

        public string LastMovedLabel { get; private set; } = "Scanning FAT32 Workday Allocation Table...";

        public DefragClusterCanvas()
        {
            Focusable = false;

            _freeBrush = CreateFrozenBrush(Color.FromRgb(244, 244, 244));
            _teaBrush = CreateFrozenBrush(Color.FromRgb(0, 200, 216));
            _emailBrush = CreateFrozenBrush(Color.FromRgb(229, 57, 53));
            _stareBrush = CreateFrozenBrush(Color.FromRgb(253, 216, 53));
            _copyBrush = CreateFrozenBrush(Color.FromRgb(67, 160, 71));
            _workBrush = CreateFrozenBrush(Color.FromRgb(30, 64, 175));
            _readingBrush = CreateFrozenBrush(Color.FromRgb(255, 255, 255));
            _writingBrush = CreateFrozenBrush(Color.FromRgb(255, 0, 255));

            SolidColorBrush borderBrush = new SolidColorBrush(Color.FromRgb(75, 75, 75));
            borderBrush.Freeze();
            _cellBorderPen = new Pen(borderBrush, 1.0);
            _cellBorderPen.Freeze();

            SolidColorBrush hiBrush = new SolidColorBrush(Color.FromArgb(165, 255, 255, 255));
            hiBrush.Freeze();
            _bevelHighlightPen = new Pen(hiBrush, 1.0);
            _bevelHighlightPen.Freeze();

            PopulateMessyWorkday();
        }

        public void PopulateMessyWorkday()
        {
            // Two tiny system clusters of "Actual Work" at the very start of the drive!
            _clusters[0] = WorkdayClusterKind.ActualWork;
            _clusters[1] = WorkdayClusterKind.ActualWork;

            // Compacted tea breaks & copy-paste blocks near front
            for (int i = 2; i < 18; i++)
            {
                _clusters[i] = i % 3 == 0 ? WorkdayClusterKind.StackOverflowCopy : WorkdayClusterKind.TeaBreak;
            }

            // Scatter wildly fragmented procrastination across the remaining 282 clusters!
            for (int i = 18; i < TotalClusters; i++)
            {
                int roll = _rng.Next(100);
                if (roll < 38)
                {
                    _clusters[i] = WorkdayClusterKind.FreeSpace;
                }
                else if (roll < 58)
                {
                    _clusters[i] = WorkdayClusterKind.UnreadEmail;
                }
                else if (roll < 76)
                {
                    _clusters[i] = WorkdayClusterKind.BlankStare;
                }
                else if (roll < 90)
                {
                    _clusters[i] = WorkdayClusterKind.TeaBreak;
                }
                else
                {
                    _clusters[i] = WorkdayClusterKind.StackOverflowCopy;
                }
            }

            _compactedWriteHead = 18;
            _scanReadHead = 28;
            _activeReadIndex = -1;
            _activeWriteIndex = -1;
            _holdingInFlight = false;
            InvalidateVisual();
        }

        public void ScatterFreshChaosOnReset()
        {
            // Classic Win98 Defrag moment: scatter freshly fragmented squares right back across the map!
            for (int k = 0; k < 28; k++)
            {
                int idx = _rng.Next(22, TotalClusters);
                _clusters[idx] = k % 2 == 0 ? WorkdayClusterKind.UnreadEmail : WorkdayClusterKind.BlankStare;
            }

            _compactedWriteHead = 18;
            _scanReadHead = 24;
            _activeReadIndex = -1;
            _activeWriteIndex = -1;
            _holdingInFlight = false;
            InvalidateVisual();
        }

        public void StepSingleSquare()
        {
            if (!_holdingInFlight)
            {
                _activeWriteIndex = -1;

                // Find next occupied fragmented square further down the disk
                int attempts = 0;
                while (attempts < TotalClusters)
                {
                    if (_scanReadHead >= TotalClusters || _scanReadHead <= _compactedWriteHead)
                    {
                        _scanReadHead = Math.Min(TotalClusters - 1, _compactedWriteHead + 4);
                    }

                    if (_clusters[_scanReadHead] != WorkdayClusterKind.FreeSpace)
                    {
                        break;
                    }

                    _scanReadHead++;
                    if (_scanReadHead >= TotalClusters)
                    {
                        _scanReadHead = Math.Min(TotalClusters - 1, _compactedWriteHead + 1);
                    }
                    attempts++;
                }

                _activeReadIndex = _scanReadHead;
                _inFlightKind = _clusters[_scanReadHead];
                _holdingInFlight = true;
                LastMovedLabel = $"Reading cluster #{1000 + _activeReadIndex} ({DescribeKind(_inFlightKind)})...";
            }
            else
            {
                // Advance write head to next free slot (or swap cleanly)
                while (_compactedWriteHead < TotalClusters - 2 &&
                       _clusters[_compactedWriteHead] != WorkdayClusterKind.FreeSpace &&
                       _compactedWriteHead < _activeReadIndex)
                {
                    _compactedWriteHead++;
                }

                if (_activeReadIndex >= 0 && _activeReadIndex < TotalClusters)
                {
                    WorkdayClusterKind displaced = _clusters[_compactedWriteHead];
                    _clusters[_compactedWriteHead] = _inFlightKind;
                    _clusters[_activeReadIndex] = displaced;
                }

                _activeWriteIndex = _compactedWriteHead;
                LastMovedLabel = $"Relocating cluster #{1000 + _activeWriteIndex} ({DescribeKind(_inFlightKind)}) — 1 square at a time...";
                _activeReadIndex = -1;
                _holdingInFlight = false;

                _compactedWriteHead++;
                _scanReadHead++;
                if (_compactedWriteHead >= TotalClusters - 10)
                {
                    PopulateMessyWorkday();
                }
            }

            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double availW = ActualWidth > 0 ? ActualWidth : 454.0;
            double availH = ActualHeight > 0 ? ActualHeight : 148.0;

            double cellW = Math.Floor((availW - (Columns - 1) * 2.0) / Columns);
            double cellH = Math.Floor((availH - (Rows - 1) * 2.0) / Rows);
            double boxSize = Math.Max(8.0, Math.Min(cellW, cellH));

            double stepX = boxSize + 2.0;
            double stepY = boxSize + 2.0;
            double startX = Math.Max(0.0, (availW - (Columns * stepX - 2.0)) * 0.5);
            double startY = Math.Max(0.0, (availH - (Rows * stepY - 2.0)) * 0.5);

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Columns; c++)
                {
                    int idx = r * Columns + c;
                    double x = startX + c * stepX;
                    double y = startY + r * stepY;
                    Rect rect = new Rect(x, y, boxSize, boxSize);

                    bool isReading = idx == _activeReadIndex;
                    bool isWriting = idx == _activeWriteIndex;

                    Brush fill = isWriting
                        ? _writingBrush
                        : isReading
                            ? _readingBrush
                            : GetBrushForKind(_clusters[idx]);

                    dc.DrawRectangle(fill, _cellBorderPen, rect);

                    if (_clusters[idx] != WorkdayClusterKind.FreeSpace || isWriting)
                    {
                        dc.DrawLine(_bevelHighlightPen, new Point(x + 1.0, y + 1.0), new Point(x + boxSize - 1.0, y + 1.0));
                        dc.DrawLine(_bevelHighlightPen, new Point(x + 1.0, y + 1.0), new Point(x + 1.0, y + boxSize - 1.0));
                    }

                    if (isReading)
                    {
                        dc.DrawEllipse(Brushes.Black, null, new Point(x + boxSize * 0.5, y + boxSize * 0.5), 2.2, 2.2);
                    }
                }
            }
        }

        private Brush GetBrushForKind(WorkdayClusterKind kind)
        {
            return kind switch
            {
                WorkdayClusterKind.TeaBreak => _teaBrush,
                WorkdayClusterKind.UnreadEmail => _emailBrush,
                WorkdayClusterKind.BlankStare => _stareBrush,
                WorkdayClusterKind.StackOverflowCopy => _copyBrush,
                WorkdayClusterKind.ActualWork => _workBrush,
                _ => _freeBrush
            };
        }

        private static string DescribeKind(WorkdayClusterKind kind)
        {
            return kind switch
            {
                WorkdayClusterKind.TeaBreak => "Tea Break",
                WorkdayClusterKind.UnreadEmail => "Unread Email",
                WorkdayClusterKind.BlankStare => "Blank Monitor Stare",
                WorkdayClusterKind.StackOverflowCopy => "Stack Overflow Snippet",
                WorkdayClusterKind.ActualWork => "Actual Work",
                _ => "Free Space"
            };
        }

        private static Brush CreateFrozenBrush(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }

    public sealed partial class DefragWorkdayWindow : Window
    {
        private static readonly string[] RestartExcuses =
        {
            "Drive W: contents changed (User blinked)! Restarting from 0%...",
            "Drive W: modified by incoming daydream! Restarting defrag from 0%...",
            "Swap file moved (Mouse twitched 1 pixel)! Restarting from 0%..."
        };

        private readonly SoundEffects _sounds;
        private readonly DispatcherTimer _timer;
        private int _stepCounter;
        private int _displayPercent;
        private int _resetCount;
        private bool _isPaused;

        internal DefragWorkdayWindow(SoundEffects sounds)
        {
            InitializeComponent();
            _sounds = sounds;

            Rect workArea = SystemParameters.WorkArea;
            Left = workArea.Left + (workArea.Width - Width) * 0.5;
            Top = workArea.Top + (workArea.Height - Height) * 0.42;

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(135)
            };
            _timer.Tick += Timer_Tick;

            Loaded += DefragWorkdayWindow_Loaded;
            Closed += DefragWorkdayWindow_Closed;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.ApplyOverlayNoActivateStyle(hwnd, clickThrough: false);
            NativeMethods.AttachNoActivateHook(HwndSource.FromHwnd(hwnd));
        }

        private void DefragWorkdayWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _timer.Start();
        }

        private void DefragWorkdayWindow_Closed(object? sender, EventArgs e)
        {
            _timer.Stop();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (_isPaused)
            {
                return;
            }

            _stepCounter++;
            ClusterGridCanvas.StepSingleSquare();
            ClusterActionText.Text = ClusterGridCanvas.LastMovedLabel;

            if (_stepCounter % 3 == 0)
            {
                _sounds.PlayHddDefragTick();
            }

            if (_stepCounter % 9 == 0)
            {
                _displayPercent++;
            }

            // Infamous Windows 98 Defrag reset back to 0% whenever anything breathes!
            if (_displayPercent >= 4 && _resetCount < 2)
            {
                string excuse = RestartExcuses[_resetCount % RestartExcuses.Length];
                _resetCount++;
                _displayPercent = 0;

                ClusterGridCanvas.ScatterFreshChaosOnReset();
                ClusterActionText.Text = excuse;
                RestartNoticeText.Text = excuse;
                RestartNoticeText.Foreground = Brushes.DarkRed;
                _sounds.PlayGlassTap();
            }

            // Auto-complete after ~11 seconds so it stays punchy and never overstays its welcome!
            if (_stepCounter >= 82)
            {
                Close();
                return;
            }

            DefragPercentText.Text = $"{_displayPercent}% Complete";
            double maxW = Math.Max(0.0, DefragTrackGrid.ActualWidth);
            DefragFillBar.Width = maxW * Math.Min(1.0, _displayPercent / 100.0);
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            _isPaused = !_isPaused;
            PauseButton.Content = _isPaused ? "Resume" : "Pause";
            ClusterActionText.Text = _isPaused
                ? "Paused — Drive W: remains 99.4% fragmented procrastination."
                : ClusterGridCanvas.LastMovedLabel;
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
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
