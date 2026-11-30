using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PaperClip
{
    public sealed partial class FakeOperationDialog : Window
    {
        private readonly IReadOnlyList<string> _displayPaths;
        private readonly DispatcherTimer _tickTimer;
        private double _progressPercent;
        private double _speedMultiplier = 1.0;
        private int _tickCount;
        private bool _completedTowardBsod;

        public bool ProceedToBsod { get; private set; }

        public FakeOperationDialog(PrankScenario scenario, bool userClickedNo)
        {
            InitializeComponent();

            Title = scenario.DialogWindowTitle;
            HeaderText.Text = scenario.DialogHeaderText;
            ItemActionLabelText.Text = scenario.ItemActionLabel;

            if (userClickedNo)
            {
                CheekyOverrideText.Visibility = Visibility.Visible;
            }

            _displayPaths = PrankScenario.CollectHarmlessDisplayPaths();
            if (_displayPaths.Count > 0)
            {
                CurrentFilePathText.Text = _displayPaths[0];
            }

            _tickTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(75)
            };
            _tickTimer.Tick += TickTimer_Tick;

            Loaded += (_, _) => _tickTimer.Start();
            Closed += (_, _) => _tickTimer.Stop();
        }

        private void TickTimer_Tick(object? sender, EventArgs e)
        {
            _tickCount++;
            _progressPercent += 1.65 * _speedMultiplier;

            if (_progressPercent < 97.0)
            {
                int index = _tickCount % Math.Max(1, _displayPaths.Count - 2);
                CurrentFilePathText.Text = _displayPaths[index];

                int shownPercent = (int)Math.Floor(_progressPercent);
                StatusPercentText.Text = $"{shownPercent}% complete";
                OperationProgressBar.Value = _progressPercent;

                int secsLeft = Math.Max(1, (int)Math.Ceiling((100.0 - _progressPercent) / (22.0 * _speedMultiplier)));
                TimeRemainingText.Text = $"Time remaining: About {secsLeft} second{(secsLeft == 1 ? "" : "s")}";

                int itemsLeft = Math.Max(3, (int)((100.0 - _progressPercent) * 14.2));
                SpeedText.Text = $"Items remaining: {itemsLeft:N0} (PaperClip Overdrive)";
            }
            else if (!_completedTowardBsod)
            {
                // Dramatic 0.45s freeze at 99% right on ntoskrnl.exe with red bar before fake BSOD!
                _completedTowardBsod = true;
                OperationProgressBar.Value = 99.0;
                OperationProgressBar.Foreground = new SolidColorBrush(Color.FromRgb(210, 38, 38));
                StatusPercentText.Text = "99% complete — CRITICAL SYSTEM FILE";
                TimeRemainingText.Text = "UH OH...";
                CurrentFilePathText.Text = _displayPaths[_displayPaths.Count - 1];
                SpeedText.Text = "System stability: 0% — Clippy shouldn't have touched that one...";

                _tickTimer.Interval = TimeSpan.FromMilliseconds(520);
            }
            else
            {
                _tickTimer.Stop();
                ProceedToBsod = true;
                Close();
            }
        }

        private void FakeCancelButton_Click(object sender, RoutedEventArgs e)
        {
            // Panicked Cancel click makes it even funnier!
            FakeCancelButton.IsEnabled = false;
            FakeCancelButton.Content = "Cancel Failed — Turbo Mode!";
            _speedMultiplier = 2.1;
        }
    }
}
