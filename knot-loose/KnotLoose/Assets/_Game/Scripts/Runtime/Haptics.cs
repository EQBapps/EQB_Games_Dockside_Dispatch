using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Vibration, one pattern per moment (GDD: "haptics can be turned off"): a tick for a small action, a click as a rope
    /// comes free or a Tie-it step is done, a firm double buzz for a pull that can't be made (and a wet rope swelling, a
    /// wrong Tie-it lane), a longer double buzz when the deck jams or the hearts run out, a heavy click for a cleared deck
    /// or a knot pulled tight. Played by Plugins/Android/HapticsBridge.java (Android's tuned effects where the phone has
    /// them; the VIBRATE permission is in ScreenFeatures.androidlib). The single short pulse used before was too weak to
    /// feel on many phones (found in Dockside's test, 30 Nov). Settings has a Vibration switch; never on TV; iOS still to
    /// do (UIImpactFeedbackGenerator).
    /// </summary>
    public static class Haptics
    {
        private const string Key = "kl.haptics";
        private const int TapKind = 0, SailKind = 1, WrongKind = 2, FailKind = 3, WinKind = 4;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Phones and tablets with Android (iOS: still to do; never on TV). Settings only shows the switch here.</summary>
        public static bool Available => !ScreenInfo.IsTv && (Application.platform == RuntimePlatform.Android || Application.isEditor);

        public static void Tap() => Play(TapKind);
        public static void Sail() => Play(SailKind);
        public static void Wrong() => Play(WrongKind);
        public static void Fail() => Play(FailKind);
        public static void Win() => Play(WinKind);

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaClass _bridge;
        private static AndroidJavaObject _activity;
        private static bool _broken;
#endif

        private static void Play(int kind)
        {
            if (!Enabled || ScreenInfo.IsTv) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_broken) return;
            try
            {
                if (_bridge == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    _activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _bridge = new AndroidJavaClass("com.eqbbusiness.knotloose.HapticsBridge");
                }
                _bridge.CallStatic("play", _activity, kind);
            }
            catch (System.Exception e)
            {
                _broken = true;   // say why once, then stay quiet
                Debug.LogWarning("[KnotLoose] Haptics unavailable: " + e.Message);
            }
#endif
        }
    }
}
