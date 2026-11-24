using UnityEngine;

namespace ShadowBlade.Core
{
    /// <summary>Oyun açılırken bir kez çalışan genel ayarlar.</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Application.targetFrameRate = 60;

            // Yalnızca yatay: cihaz iki yatay yön arasında dönebilir, dikeye geçmez.
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.AutoRotation;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
        }
    }
}
