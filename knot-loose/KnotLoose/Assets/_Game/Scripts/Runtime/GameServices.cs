using System;
using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif
#if UNITY_IOS && !UNITY_EDITOR
using UnityEngine.SocialPlatforms.GameCenter;
#endif

// Game Center goes through Unity's Social API, deprecated in Unity 6 but still working. When Unity removes it, move to
// Apple's GameKit plugin for Unity (github.com/apple/unityplugins).
#pragma warning disable CS0618

namespace KnotLoose
{
    /// <summary>
    /// Achievements through the platform's game service: Google Play Games on Android, Game Center on iOS.
    /// The service never blocks the game: if sign-in fails or the player declines, everything works as before and
    /// progress is still counted on the device. What is earned is kept locally (PlayerPrefs) and unlocked again on every
    /// sign-in (unlocking twice is harmless), so anything earned while signed out or offline is sent later, and players
    /// from before Play Games get credit for the levels and knots they already have.
    /// Achievements are named here by their Play Console resource names (achievement_first_pull...); <see cref="PlayIds"/>
    /// maps them to their Play Games IDs, which the Play Games plugin generates into GPGSIds from Play Console's resources
    /// XML (Window > Google Play Games > Setup > Android setup; the XML is kept in ProjectSettings/GooglePlayGameSettings.txt).
    /// </summary>
    public static class GameServices
    {
        private const string EarnedPrefix = "kl.ach.";
        public const int KnotKeeperKnots = 10, MasterRiggerKnots = 20, LongHaulLevel = 200;

        public const string FirstPull = "achievement_first_pull", SetoHarbour = "achievement_seto_harbour",
            LanternBay = "achievement_lantern_bay", KujiraPoint = "achievement_kujira_point", HoshiReef = "achievement_hoshi_reef",
            LongHaul = "achievement_long_haul", FirstKnot = "achievement_first_knot", KnotKeeper = "achievement_knot_keeper",
            MasterRigger = "achievement_master_rigger", CleanSweep = "achievement_clean_sweep", DailyTie = "achievement_daily_tie";

        private static readonly string[] All =
            { FirstPull, SetoHarbour, LanternBay, KujiraPoint, HoshiReef, LongHaul, FirstKnot, KnotKeeper, MasterRigger, CleanSweep, DailyTie };

        /// <summary>Play Games achievement IDs (generated GPGSIds; Play Console > Play Games Services > Achievements > Get resources).</summary>
        public static readonly Dictionary<string, string> PlayIds = new Dictionary<string, string>
        {
            { FirstPull, GPGSIds.achievement_first_pull },
            { SetoHarbour, GPGSIds.achievement_seto_harbour },
            { LanternBay, GPGSIds.achievement_lantern_bay },
            { KujiraPoint, GPGSIds.achievement_kujira_point },
            { HoshiReef, GPGSIds.achievement_hoshi_reef },
            { LongHaul, GPGSIds.achievement_long_haul },
            { FirstKnot, GPGSIds.achievement_first_knot },
            { KnotKeeper, GPGSIds.achievement_knot_keeper },
            { MasterRigger, GPGSIds.achievement_master_rigger },
            { CleanSweep, GPGSIds.achievement_clean_sweep },
            { DailyTie, GPGSIds.achievement_daily_tie },
        };

        /// <summary>Game Center achievement IDs (App Store Connect > Game Center): to be created with these names.</summary>
        private static string GameCenterId(string key) => "knotloose." + key.Substring("achievement_".Length);

        public static bool SignedIn { get; private set; }

        /// <summary>What players call the service, for messages ("Couldn't sign in to Game Center").</summary>
#if UNITY_IOS
        public const string ServiceName = "Game Center";
        public const string SignInHint = "Sign in under Settings > Game Center";
#else
        public const string ServiceName = "Play Games";
        public const string SignInHint = "Check your connection and try again";
#endif

        /// <summary>Call once at startup: activates the plugin and tries the silent, automatic sign-in.</summary>
        public static void Init()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (ScreenInfo.IsTv) return;   // Play Games has no sign-in on Android TV
            PlayGamesPlatform.DebugLogEnabled = Debug.isDebugBuild;
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnSignIn);
#elif UNITY_IOS && !UNITY_EDITOR
            // Game Center shows its own "Welcome back" banner, or its sign-in sheet once per launch.
            GameCenterPlatform.ShowDefaultAchievementCompletionBanner(true);
            Social.localUser.Authenticate(ok =>
            {
                SignedIn = ok;
                Analytics.Event("gamecenter_signin", ("status", ok ? "Success" : "Failed"));
                if (SignedIn) SyncAll();
            });
#else
            Debug.Log("[KnotLoose] Play Games: editor, sign-in skipped (achievements are only counted locally).");
#endif
        }

        /// <summary>Whether this device can show the achievements list (not on TV, where Play Games doesn't sign in).</summary>
        public static bool Available => !ScreenInfo.IsTv;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void OnSignIn(SignInStatus status)
        {
            SignedIn = status == SignInStatus.Success;
            Analytics.Event("gpgs_signin", ("status", status.ToString()));
            if (SignedIn) SyncAll();
        }
#endif

        /// <summary>
        /// Settings > Achievements: shows the platform's list. Android signs in first if the automatic sign-in didn't
        /// happen; iOS can't show Game Center's sign-in again in the same launch, so it reports failure and the player is
        /// pointed to Settings.
        /// </summary>
        public static void ShowAchievements(Action signInFailed = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (SignedIn) { PlayGamesPlatform.Instance.ShowAchievementsUI(); return; }
            PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
            {
                OnSignIn(status);
                if (SignedIn) PlayGamesPlatform.Instance.ShowAchievementsUI();
                else signInFailed?.Invoke();
            });
#elif UNITY_IOS && !UNITY_EDITOR
            if (SignedIn && Social.localUser.authenticated) Social.ShowAchievementsUI();
            else signInFailed?.Invoke();
#else
            Debug.Log("[KnotLoose] Play Games: achievements list (device only). Earned: " + string.Join(", ", Earned()));
#endif
        }

        // ------------------------------------------------------------------ game hooks
        /// <summary>After a level is won.</summary>
        public static void OnLevelWon(int level, bool hard, int heartsLost)
        {
            FromProgress(level);
            if (hard && heartsLost == 0) Earn(CleanSweep);
            PlayerPrefs.Save();
        }

        /// <summary>After a Tie-it is finished (the knot is already saved as learned).</summary>
        public static void OnKnotTied(bool daily)
        {
            FromKnots(SaveData.KnotsLearned());
            if (daily) Earn(DailyTie);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ internals
        /// <summary>The level and port achievements for a player who has cleared levels 1..<paramref name="cleared"/>.</summary>
        private static void FromProgress(int cleared)
        {
            if (cleared >= 1) Earn(FirstPull);
            if (cleared >= Curriculum.ChapterLength) Earn(SetoHarbour);
            if (cleared >= Curriculum.ChapterLength * 2) Earn(LanternBay);
            if (cleared >= Curriculum.ChapterLength * 3) Earn(KujiraPoint);
            if (cleared >= Curriculum.ChapterLength * 4) Earn(HoshiReef);
            if (cleared >= LongHaulLevel) Earn(LongHaul);
        }

        private static void FromKnots(int learned)
        {
            if (learned >= 1) Earn(FirstKnot);
            if (learned >= KnotKeeperKnots) Earn(KnotKeeper);
            if (learned >= MasterRiggerKnots) Earn(MasterRigger);
        }

        private static bool IsEarned(string key) => PlayerPrefs.GetInt(EarnedPrefix + key, 0) == 1;

        private static void Earn(string key)
        {
            if (IsEarned(key)) return;
            PlayerPrefs.SetInt(EarnedPrefix + key, 1);
            Analytics.Event("achievement", ("id", key));
            Unlock(key);
        }

        /// <summary>On sign-in: everything earned so far, from the local record and from saved progress.</summary>
        private static void SyncAll()
        {
            FromProgress(SaveData.Level - 1);
            FromKnots(SaveData.KnotsLearned());
            PlayerPrefs.Save();
            foreach (var key in All)
                if (IsEarned(key)) Unlock(key);
        }

        private static IEnumerable<string> Earned()
        {
            foreach (var key in All)
                if (IsEarned(key)) yield return key;
        }

        private static void Unlock(string key)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (SignedIn && PlayIds.TryGetValue(key, out var id) && !string.IsNullOrEmpty(id))
                PlayGamesPlatform.Instance.UnlockAchievement(id);
#elif UNITY_IOS && !UNITY_EDITOR
            if (SignedIn) Social.ReportProgress(GameCenterId(key), 100.0, _ => { });
#endif
        }
    }
}
