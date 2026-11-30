using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PaperClip
{
    public sealed partial class FakeBsodWindow : Window
    {
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private double _lastTime;
        private double _dumpCounter;

        public FakeBsodWindow(PrankScenario scenario, bool showPaperBackdrop)
        {
            InitializeComponent();

            StopCodeText.Text = $"Stop code: {scenario.BsodStopCode}";

            BsodClippyRig.ShowPaperBackdrop = showPaperBackdrop;
            BsodClippyRig.Expression = ClippyExpression.Surprised;

            BsodClippyBubble.ShowPrompt(
                $"{scenario.ClippyApologyObservation}\n\n{scenario.ClippyApologyDetail}",
                "What would you like to do?",
                "Clippy, you're fired! (Close fake BSOD)",
                "Forgive Clippy & return to my desktop",
                "Close");

            BsodClippyBubble.ChoiceSelected += (_, _) => Close();

            Loaded += FakeBsodWindow_Loaded;
            Closed += FakeBsodWindow_Closed;
        }

        private void FakeBsodWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Activate();
            Focus();
            _stopwatch.Start();
            _lastTime = _stopwatch.Elapsed.TotalSeconds;
            CompositionTarget.Rendering += CompositionTarget_Rendering;
        }

        private void FakeBsodWindow_Closed(object? sender, EventArgs e)
        {
            CompositionTarget.Rendering -= CompositionTarget_Rendering;
        }

        private void CompositionTarget_Rendering(object? sender, EventArgs e)
        {
            double now = _stopwatch.Elapsed.TotalSeconds;
            double dt = now - _lastTime;
            _lastTime = now;

            if (dt <= 0.0)
            {
                return;
            }
            if (dt > 0.05)
            {
                dt = 0.05;
            }

            // Advance fake crash dump counter up to 99% (never quite hits 100%, true to Windows tradition!)
            if (_dumpCounter < 99.0)
            {
                _dumpCounter = Math.Min(99.0, _dumpCounter + dt * 28.0);
                DumpPercentText.Text = $"{(int)_dumpCounter}% complete";
            }

            // Subtle guilty nervous tremble on Clippy while his googly eyes track your cursor!
            double trembleY = Math.Sin(now * 34.0) * 1.4;
            BsodClippyRig.SetBouncePose(trembleY, 1.0);

            bool hasCursor = NativeMethods.TryGetCursorPosition(out int cx, out int cy);
            BsodClippyRig.StepSimulation(dt, new Point(cx, cy), hasCursor);
        }

        private void CloseJokeBannerButton_Click(object sender, RoutedEventArgs e)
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
