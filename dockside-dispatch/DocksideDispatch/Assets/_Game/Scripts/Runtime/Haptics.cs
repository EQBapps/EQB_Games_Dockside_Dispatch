using UnityEngine;

namespace Dockside
{
    /// <summary>
    /// Short vibrations (0.8.0): a container tapped, a ship sailing, a win, a blocked move. Android only for now (a one-shot
    /// vibration through the system Vibrator; the VIBRATE permission is in ScreenFeatures.androidlib); a Vibration tile in the pause menu turns them off; iOS needs a small native bridge (UIImpactFeedbackGenerator), still to do.
    /// </summary>
    public static class Haptics
    {
        private const string Key = "dd.haptics";

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Phones and tablets with Android (iOS: still to do; never on TV). Settings only shows the switch here.</summary>
        public static bool Available => !ScreenInfo.IsTv && (Application.platform == RuntimePlatform.Android || Application.isEditor);

        public static void Light() => Vibrate(12, 60);
        public static void Heavy() => Vibrate(35, 180);

        private static void Vibrate(long ms, int amplitude)
        {
            if (!Enabled || ScreenInfo.IsTv) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
                using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                using var oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude);
                vibrator.Call("vibrate", oneShot);
            }
            catch (System.Exception) { }
#endif
        }
    }
}
