using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Turns on edge-to-edge display at start-up (EdgeToEdgeBridge.java, androidx's EdgeToEdge.enable), as Android 15
    /// expects of apps targeting SDK 35+, so older Android versions match. The UI already keeps to Screen.safeArea.
    /// </summary>
    public static class EdgeToEdge
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void Enable()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge = new AndroidJavaClass("com.eqbbusiness.knotloose.EdgeToEdgeBridge");
                bridge.CallStatic("enable", activity);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[KnotLoose] Edge to edge: " + e.Message);
            }
#endif
        }
    }
}
