using System;
using System.Collections.Generic;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Runs silent, non-repeating corner fidgets automatically while Clippy is idle,
    /// and immediately cancels them on any drag, annoyance trigger, or system lock/sleep.
    /// </summary>
    public sealed class AmbientHabitRunner
    {
        private const double MinCooldownSeconds = 12.0;
        private const double MaxCooldownSeconds = 22.0;

        private readonly IReadOnlyList<IAmbientHabit> _habits;
        private readonly Random _rng = new Random();

        private IAmbientHabit? _activeHabit;
        private double _elapsedSeconds;
        private double _cooldownSeconds;
        private int _lastHabitIndex = -1;
        private bool _triggeredManually;

        public AmbientHabitRunner()
        {
            _habits = AmbientHabitRegistry.CreateAll();
            _cooldownSeconds = 7.0 + _rng.NextDouble() * 6.0;
        }

        public bool IsRunning => _activeHabit != null;

        public void TriggerRandomNow(ClippyCanvas canvas)
        {
            if (_habits.Count == 0)
            {
                return;
            }

            Cancel(canvas);
            StartRandomHabit(canvas, manual: true);
        }

        public void Step(double dt, bool canRun, bool autoEnabled, ClippyCanvas canvas)
        {
            if (dt <= 0.0 || dt > 0.1)
            {
                dt = 1.0 / 60.0;
            }

            if (!canRun)
            {
                if (_activeHabit != null)
                {
                    Cancel(canvas);
                }

                return;
            }

            if (_activeHabit != null)
            {
                if (!autoEnabled && !_triggeredManually)
                {
                    Cancel(canvas);
                    return;
                }

                _elapsedSeconds += dt;
                if (_elapsedSeconds >= _activeHabit.DurationSeconds)
                {
                    _activeHabit.Stop(canvas);
                    canvas.ClearAmbientOverrides();
                    _activeHabit = null;
                    _triggeredManually = false;
                    ResetCooldown();
                    return;
                }

                _activeHabit.Step(_elapsedSeconds, dt, canvas);
                return;
            }

            if (!autoEnabled || _habits.Count == 0)
            {
                return;
            }

            _cooldownSeconds -= dt;
            if (_cooldownSeconds <= 0.0)
            {
                StartRandomHabit(canvas, manual: false);
            }
        }

        public void Cancel(ClippyCanvas canvas)
        {
            if (_activeHabit != null)
            {
                _activeHabit.Stop(canvas);
                _activeHabit = null;
                _triggeredManually = false;
            }

            canvas.ClearAmbientOverrides();
            ResetCooldown();
        }

        private void StartRandomHabit(ClippyCanvas canvas, bool manual)
        {
            int nextIndex = PickNonRepeatingIndex();
            _lastHabitIndex = nextIndex;
            _activeHabit = _habits[nextIndex];
            _elapsedSeconds = 0.0;
            _triggeredManually = manual;

            canvas.ClearAmbientOverrides();
            _activeHabit.Start(canvas, _rng);
        }

        private int PickNonRepeatingIndex()
        {
            if (_habits.Count <= 1)
            {
                return 0;
            }

            int idx = _rng.Next(_habits.Count);
            if (idx == _lastHabitIndex)
            {
                idx = (idx + 1 + _rng.Next(_habits.Count - 1)) % _habits.Count;
            }

            return idx;
        }

        private void ResetCooldown()
        {
            _cooldownSeconds = MinCooldownSeconds + _rng.NextDouble() * (MaxCooldownSeconds - MinCooldownSeconds);
        }
    }
}
