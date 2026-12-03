using KnotLoose.Core;

namespace KnotLoose
{
    /// <summary>
    /// How the game earns on each kind of device (GDD: "Economy and monetisation"), as in Dockside:
    /// <list type="bullet">
    /// <item>Phones, tablets, Chromebooks and PC: free with ads (interstitials from level 10, optional rewarded videos).</item>
    /// <item>TV: no ads. Boosters and second chances cost coins; the first chapter is free and Premium unlocks the rest.</item>
    /// <item>Premium (no ads, one purchase) removes interstitials everywhere.</item>
    /// </list>
    /// </summary>
    public static class Monetization
    {
        public static bool AdsAllowed => !ScreenInfo.IsTv && !BuildFlags.NoAds;   // no-ads test builds play as on a TV
        public static bool RewardedVideos => AdsAllowed;
        public static bool Interstitials => AdsAllowed && !Premium.Owned;

        /// <summary>Interstitials start after this level (GDD: from level 10).</summary>
        public const int InterstitialsFrom = 10;

        /// <summary>Levels a TV player can play before Premium: the first port chapter.</summary>
        public const int TvFreeLevels = Curriculum.ChapterLength;

        public static bool NeedsPremium(int level) => ScreenInfo.IsTv && !Premium.Owned && level > TvFreeLevels;

        public const int WinCoins = 20, HardWinCoins = 30, ThreeStarBonus = 10, SecondChanceCoins = 120;   // Hard levels pay half as much again, as in Dockside

        /// <summary>The first guided tie of each knot (GDD: "Tie-it mini-game"); it also gives 1 booster.</summary>
        public const int TieItCoins = 30;

        /// <summary>A knot tied from memory with 3 stars for the first time (the Mastered stamp).</summary>
        public const int MasteredCoins = 25;

        /// <summary>The daily knot: a base, plus a bonus for each day of the streak (up to 7 days).</summary>
        public const int DailyCoins = 20, DailyStreakBonus = 5, DailyStreakCap = 7;

        public static int DailyReward(int streak) => DailyCoins + DailyStreakBonus * System.Math.Min(System.Math.Max(0, streak - 1), DailyStreakCap - 1);

        public static int BoosterPrice(BoosterType t) => t switch
        {
            BoosterType.Peek => 40,
            BoosterType.Mend => 60,
            _ => 90,
        };

        /// <summary>The level that introduces each booster (with 2 free uses).</summary>
        public static int IntroLevel(BoosterType t) => t switch
        {
            BoosterType.Peek => 4,
            BoosterType.Snip => 6,
            _ => 9,
        };

        public const int FreeOnIntro = 2;
    }
}
