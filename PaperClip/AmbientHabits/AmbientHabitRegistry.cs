using System.Collections.Generic;

namespace PaperClip.AmbientHabits
{
    /// <summary>
    /// Central registry of all silent corner fidget habits.
    /// Adding a new habit is simply creating a class implementing IAmbientHabit and registering it here.
    /// </summary>
    public static class AmbientHabitRegistry
    {
        public static IReadOnlyList<IAmbientHabit> CreateAll()
        {
            return new IAmbientHabit[]
            {
                new EyeRollHabit(),
                new WireStretchHabit(),
                new NosePickFlickHabit(),
                new PirouetteSpinHabit(),
                new EyebrowWaveHabit(),
                new ColdShiverHabit(),
                new HeadbangHeadphonesHabit(),
                new SilentGasCloudHabit(),
                new CrossEyedFlyHabit(),
                new NervousSweatingHabit(),
                new KnittingHabit(),
                new YellowDusterPolishHabit(),
                new LipstickProngHabit(),
                new EyelashesBatHabit(),
                new RandomWigHabit(),
                new TipsyStaggerHabit(),
                new StratGuitarHabit(),
                // Wave 6: 15 new passive-aggressive, slapstick & cheeky silent corner fidgets
                new WatchTapHabit(),
                new BinocularsSpyHabit(),
                new JudgmentalClipboardHabit(),
                new CoffeeJittersHabit(),
                new DoomscrollPhoneHabit(),
                new BubblegumPopHabit(),
                new JugglingOfficeSuppliesHabit(),
                new YoYoTrickHabit(),
                new DumbbellWorkoutHabit(),
                new PaperAirplaneLaunchHabit(),
                new CoolShadesHabit(),
                new GuiltyPaperMunchHabit(),
                new ToothbrushScrubHabit(),
                new ShadowboxingHabit(),
                new Magic8BallHabit()
            };
        }
    }
}
