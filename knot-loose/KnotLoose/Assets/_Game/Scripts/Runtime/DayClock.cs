using UnityEngine;

namespace KnotLoose
{
    public enum DayPhase { Morning, Midday, Afternoon, Sunset, Night }

    /// <summary>
    /// The harbour home screen's time of day, as in Dockside Dispatch: it follows the player's own clock (morning 5-10,
    /// midday 10-14, afternoon 14-17, sunset 17-20, night 20-5). Test builds and the Editor can hold one phase with the
    /// "kl.sky" setting (-1 = follow the clock; the T key on the home screen steps through them).
    /// Levels keep their port's own sky (Art.Look(chapter)): the clock is the home screen's.
    /// </summary>
    public static class DayClock
    {
        private const string OverrideKey = "kl.sky";

        public static int Override
        {
            get => PlayerPrefs.GetInt(OverrideKey, -1);
            set { PlayerPrefs.SetInt(OverrideKey, value); PlayerPrefs.Save(); }
        }

        public static DayPhase FromClock(System.DateTime now)
        {
            int h = now.Hour;
            if (h >= 5 && h < 10) return DayPhase.Morning;
            if (h >= 10 && h < 14) return DayPhase.Midday;
            if (h >= 14 && h < 17) return DayPhase.Afternoon;
            if (h >= 17 && h < 20) return DayPhase.Sunset;
            return DayPhase.Night;
        }

        /// <summary>Release builds always follow the clock.</summary>
        public static DayPhase Current => Override >= 0 && BuildFlags.TestTools
            ? (DayPhase)Mathf.Clamp(Override, 0, 4) : FromClock(System.DateTime.Now);

        /// <summary>Lamps, lanterns and lit windows: from sunset on.</summary>
        public static bool LightsOn(DayPhase p) => p == DayPhase.Sunset || p == DayPhase.Night;
    }
}
