using System.Collections;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Ad consent through Google's User Messaging Platform (UMP) on Android (ConsentBridge.java). AdMob only allows
    /// personalised ads in the EEA, the UK and Switzerland when consent comes from a Google-certified consent tool
    /// (IAB TCF); UMP is one. It decides from the player's location (not the phone's region setting) whether a message
    /// is needed, shows the message set up in AdMob > Privacy & messaging, and stores the answer where LevelPlay and its
    /// ad networks read it (LevelPlay 7.7.0+ picks up UMP consent by itself, so nothing is passed on by hand).
    /// Elsewhere (iOS, which has no AdMob yet, and the Editor) Privacy's own question is used instead.
    /// </summary>
    public static class Consent
    {
        /// <summary>True where UMP handles consent (Android devices).</summary>
        public static bool UsesUmp =>
#if UNITY_ANDROID && !UNITY_EDITOR
            true;
#else
            false;
#endif

        /// <summary>The consent check has run this session (whatever its outcome).</summary>
        public static bool Gathered { get; private set; }

        /// <summary>Ads may be requested: the player has answered, or no consent is needed where they are.</summary>
        public static bool CanRequestAds { get; private set; }

        /// <summary>The player must be able to reopen the consent message: Settings shows "Ad privacy choices".</summary>
        public static bool PrivacyOptionsRequired { get; private set; }

        /// <summary>
        /// Refreshes the consent status and shows Google's consent message if the player still has to answer it. Finishes
        /// when the message is closed (or straight away when none is needed). Ads start only if CanRequestAds is then true;
        /// otherwise the check runs again on the next launch.
        /// </summary>
        public static IEnumerator Gather()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var cb = new Callback();
            try
            {
                using var bridge = Bridge();
                using var activity = Activity();
                // Test-tools builds act as if in the EEA, so the message can be checked from anywhere.
                bridge.CallStatic("gather", activity, BuildFlags.TestTools, cb);
            }
            catch (System.Exception e) { cb.done(e.Message); }
            // The player may take their time reading the message; never hold ads back for more than 10 minutes.
            float until = Time.realtimeSinceStartup + 600f;
            while (!cb.Finished && Time.realtimeSinceStartup < until) yield return null;
            int status = 0;
            try
            {
                using var bridge = Bridge();
                using var activity = Activity();
                CanRequestAds = bridge.CallStatic<bool>("canRequestAds", activity);
                PrivacyOptionsRequired = bridge.CallStatic<bool>("privacyOptionsRequired", activity);
                status = bridge.CallStatic<int>("consentStatus", activity);
            }
            catch (System.Exception e) { cb.Error ??= e.Message; }
            if (cb.Error != null) Analytics.Error(false, "consent", cb.Error);
            Analytics.Event("privacy_consent", ("ump_status", Describe(status)), ("can_request_ads", CanRequestAds));
#else
            CanRequestAds = true;
            yield return null;
#endif
            Gathered = true;
        }

        /// <summary>Reopens Google's consent message (Settings > Ad privacy choices); finishes when it is closed.</summary>
        public static IEnumerator ShowPrivacyOptions()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var cb = new Callback();
            try
            {
                using var bridge = Bridge();
                using var activity = Activity();
                bridge.CallStatic("showPrivacyOptions", activity, cb);
            }
            catch (System.Exception e) { cb.done(e.Message); }
            float until = Time.realtimeSinceStartup + 600f;
            while (!cb.Finished && Time.realtimeSinceStartup < until) yield return null;
            if (cb.Error != null) Analytics.Error(false, "consent", cb.Error);
            try
            {
                using var bridge = Bridge();
                using var activity = Activity();
                CanRequestAds = bridge.CallStatic<bool>("canRequestAds", activity);
                Analytics.Event("privacy_options", ("ump_status", Describe(bridge.CallStatic<int>("consentStatus", activity))));
            }
            catch (System.Exception e) { Analytics.Error(false, "consent", e.Message); }
#else
            yield return null;
#endif
        }

        /// <summary>Test tools: forget the stored answer, so the consent message comes back on the next launch.</summary>
        public static void DevReset()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var bridge = Bridge();
                using var activity = Activity();
                bridge.CallStatic("reset", activity);
            }
            catch (System.Exception e) { Debug.LogWarning($"[KnotLoose] Consent reset failed: {e.Message}"); }
#endif
        }

        private static string Describe(int status) => status switch
        {
            1 => "not_required",
            2 => "required",
            3 => "obtained",
            _ => "unknown",
        };

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaClass Bridge() => new AndroidJavaClass("com.eqbbusiness.knotloose.ConsentBridge");

        private static AndroidJavaObject Activity()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        /// <summary>ConsentBridge.Callback. Java calls it on the Android UI thread; the coroutines above only read the flags.</summary>
        private sealed class Callback : AndroidJavaProxy
        {
            public volatile bool Finished;
            public volatile string Error;
            public Callback() : base("com.eqbbusiness.knotloose.ConsentBridge$Callback") { }
            public void done(string error) { Error = error; Finished = true; }
        }
#endif
    }
}
