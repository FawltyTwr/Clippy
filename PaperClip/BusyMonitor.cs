using System;

namespace PaperClip
{
    internal enum BusyKind
    {
        GeneralBusy,
        TypingBusy,
        MouseBusy
    }

    /// <summary>
    /// Observes mouse cursor velocity and Win32 last-input ticks to detect when the user is actively busy
    /// working on their desktop so Clippy can pick the worst possible moment to tap the screen and offer help.
    /// </summary>
    internal sealed class BusyMonitor
    {
        private int _lastCursorX;
        private int _lastCursorY;
        private bool _hasInitialCursor;
        private uint _lastInputTick;
        private bool _hasInitialTick;

        private double _recentMouseTravelPx;
        private double _recentKeyOrClickSeconds;
        private double _idleSeconds;
        private bool _userInputOccurredThisFrame;
        private double _cooldownRemainingSeconds = 3.8; // Quick first greeting after launch!
        private bool _firstInterruptionDone;

        public double CooldownIntervalSeconds { get; set; } = 25.0;
        public bool IsCursorMovingFast => _recentMouseTravelPx > 950.0;
        public double IdleSeconds => _idleSeconds;
        public bool UserInputOccurredThisFrame => _userInputOccurredThisFrame;

        public void ResetCooldown()
        {
            _cooldownRemainingSeconds = CooldownIntervalSeconds;
        }

        public bool UpdateAndCheckShouldInterrupt(
            double dt,
            int cursorX,
            int cursorY,
            bool hasCursor,
            bool isInterruptionAlreadyActive,
            out BusyKind detectedKind)
        {
            detectedKind = BusyKind.GeneralBusy;
            if (dt <= 0.0 || dt > 0.25)
            {
                dt = 1.0 / 60.0;
            }

            // Exponentially decay recent activity accumulators (~1.5s memory window)
            double decay = Math.Exp(-dt * 1.4);
            _recentMouseTravelPx *= decay;
            _recentKeyOrClickSeconds *= decay;

            double frameMouseStep = 0.0;
            if (hasCursor)
            {
                if (_hasInitialCursor)
                {
                    double dx = cursorX - _lastCursorX;
                    double dy = cursorY - _lastCursorY;
                    frameMouseStep = Math.Sqrt(dx * dx + dy * dy);
                    _recentMouseTravelPx += frameMouseStep;
                }

                _lastCursorX = cursorX;
                _lastCursorY = cursorY;
                _hasInitialCursor = true;
            }

            bool anyFreshInput = frameMouseStep >= 2.0;
            if (NativeMethods.TryGetLastInputTick(out uint currentTick))
            {
                if (_hasInitialTick && currentTick != _lastInputTick)
                {
                    anyFreshInput = true;
                    // If input tick changed without significant mouse movement, user is typing or clicking!
                    if (frameMouseStep < 2.0)
                    {
                        _recentKeyOrClickSeconds += Math.Min(0.25, dt * 4.0);
                    }
                }

                _lastInputTick = currentTick;
                _hasInitialTick = true;
            }

            _userInputOccurredThisFrame = anyFreshInput;
            if (anyFreshInput)
            {
                _idleSeconds = 0.0;
            }
            else
            {
                _idleSeconds += dt;
            }

            if (isInterruptionAlreadyActive)
            {
                return false;
            }

            bool userActivelyWorking = _recentMouseTravelPx > 140.0 || _recentKeyOrClickSeconds > 0.18;

            // Count down faster while user is actively working (and also finish initial post-launch greeting)
            if (!_firstInterruptionDone || userActivelyWorking)
            {
                _cooldownRemainingSeconds -= dt;
            }

            if (_cooldownRemainingSeconds <= 0.0 && (!_firstInterruptionDone || userActivelyWorking))
            {
                _firstInterruptionDone = true;
                _cooldownRemainingSeconds = CooldownIntervalSeconds;

                if (_recentKeyOrClickSeconds > 0.30)
                {
                    detectedKind = BusyKind.TypingBusy;
                }
                else if (_recentMouseTravelPx > 650.0)
                {
                    detectedKind = BusyKind.MouseBusy;
                }
                else
                {
                    detectedKind = BusyKind.GeneralBusy;
                }

                return true;
            }

            return false;
        }
    }
}
