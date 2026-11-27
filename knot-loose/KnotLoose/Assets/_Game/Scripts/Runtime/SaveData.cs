using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>Player progress in PlayerPrefs ("kl." keys). Move to a save file / cloud save before soft launch.</summary>
    public static class SaveData
    {
        private const string LevelKey = "kl.level", CoinsKey = "kl.coins", BoosterKey = "kl.booster.", IntroKey = "kl.booster.intro.";
        private const string KnotKey = "kl.knot.";

        /// <summary>The next level to play.</summary>
        public static int Level
        {
            get => Mathf.Max(1, PlayerPrefs.GetInt(LevelKey, 1));
            set { PlayerPrefs.SetInt(LevelKey, Mathf.Max(1, value)); PlayerPrefs.Save(); }
        }

        public static int Coins
        {
            get => PlayerPrefs.GetInt(CoinsKey, 0);
            set { PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        /// <summary>Boosters held. New players have none until each is introduced (with 2 free).</summary>
        public static int Boosters(BoosterType t) => PlayerPrefs.GetInt(BoosterKey + t, 0);

        public static void SetBoosters(BoosterType t, int n)
        {
            PlayerPrefs.SetInt(BoosterKey + t, Mathf.Max(0, n));
            PlayerPrefs.Save();
        }

        /// <summary>The booster has been introduced (its 2 free uses given).</summary>
        public static bool Introduced(BoosterType t) => PlayerPrefs.GetInt(IntroKey + t, 0) == 1;

        public static void MarkIntroduced(BoosterType t)
        {
            PlayerPrefs.SetInt(IntroKey + t, 1);
            PlayerPrefs.Save();
        }

        /// <summary>The knot has been tied in a guided Tie-it (it is in the Knot Log, and its first-tie reward is paid).</summary>
        public static bool KnotLearned(int knot) => PlayerPrefs.GetInt(KnotKey + knot, 0) == 1;

        public static void SetKnotLearned(int knot)
        {
            PlayerPrefs.SetInt(KnotKey + knot, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Tied from memory with 3 stars (the gold Mastered stamp in the Knot Log).</summary>
        /// <summary>
        /// The player has untied this knot: they learned it (tied it in Tie-it), or they are past its knot level. Worked out
        /// from the level, so a player who skipped the lesson, or whose progress came back from a backup, still finds the
        /// knot in the Knot Log, ready to tie.
        /// </summary>
        public static bool KnotUntied(int knot)
        {
            if (KnotLearned(knot)) return true;
            int level = KnotLogScreen.KnotLevel(knot);
            return level > 0 && Level > level;
        }

        public static bool KnotMastered(int knot) => PlayerPrefs.GetInt(KnotKey + knot + ".mastered", 0) == 1;

        public static void SetKnotMastered(int knot)
        {
            PlayerPrefs.SetInt(KnotKey + knot + ".mastered", 1);
            PlayerPrefs.Save();
        }

        /// <summary>Best Tie-it time from memory, in seconds (0: none yet).</summary>
        public static int KnotBestTime(int knot) => PlayerPrefs.GetInt(KnotKey + knot + ".best", 0);

        public static void SetKnotBestTime(int knot, int seconds)
        {
            PlayerPrefs.SetInt(KnotKey + knot + ".best", seconds);
            PlayerPrefs.Save();
        }

        public static int KnotsLearned()
        {
            int n = 0;
            for (int k = 0; k < Curriculum.Knots; k++) if (KnotLearned(k)) n++;
            return n;
        }

        /// <summary>The daily knot: the day it was last tied (yyyyMMdd, local time) and the streak of days in a row.</summary>
        public static int DailyDay
        {
            get => PlayerPrefs.GetInt("kl.daily.day", 0);
            set { PlayerPrefs.SetInt("kl.daily.day", value); PlayerPrefs.Save(); }
        }

        public static int DailyStreak
        {
            get => PlayerPrefs.GetInt("kl.daily.streak", 0);
            set { PlayerPrefs.SetInt("kl.daily.streak", value); PlayerPrefs.Save(); }
        }

        public static int Today => int.Parse(System.DateTime.Now.ToString("yyyyMMdd"));
        public static int Yesterday => int.Parse(System.DateTime.Now.AddDays(-1).ToString("yyyyMMdd"));

        /// <summary>The streak as it stands today: it is broken once a whole day has been missed.</summary>
        public static int LiveStreak => DailyDay == Today || DailyDay == Yesterday ? DailyStreak : 0;

        /// <summary>The booster the player has fewest of (Peek first on a tie: it is the first one introduced).</summary>
        public static BoosterType FewestBooster()
        {
            var best = BoosterType.Peek;
            foreach (var t in new[] { BoosterType.Peek, BoosterType.Snip, BoosterType.Mend })
                if (Boosters(t) < Boosters(best)) best = t;
            return best;
        }
    }
}
