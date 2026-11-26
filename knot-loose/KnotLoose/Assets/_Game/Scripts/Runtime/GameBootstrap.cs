using UnityEngine;

namespace KnotLoose
{
    /// <summary>Entry point in the Main scene: frame rate, an orthographic camera for the board, then the game.</summary>
    public class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Analytics.Initialize();   // GameAnalytics, once Knot Loose's keys are configured

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
            }
            gameObject.AddComponent<GameController>().Init(cam);
        }
    }
}
