using System;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// A subtle, strictly silent fidget animation Clippy performs in his own corner while idle.
    /// Ambient habits never play audio, never show speech bubbles, and never touch the desktop overlay.
    /// </summary>
    public interface IAmbientHabit
    {
        string Id { get; }
        double DurationSeconds { get; }
        void Start(ClippyCanvas canvas, Random rng);
        void Step(double elapsedSeconds, double dt, ClippyCanvas canvas);
        void Stop(ClippyCanvas canvas);
    }
}
