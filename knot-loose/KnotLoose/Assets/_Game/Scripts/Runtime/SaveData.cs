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
