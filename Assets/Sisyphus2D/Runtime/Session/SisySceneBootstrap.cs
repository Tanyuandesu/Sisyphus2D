using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // Start here when asking "who creates this object?". The helpers keep old
    // saved scenes playable; only this class subscribes to scene loading.
    public static class SisySceneBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureInScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureInScene(scene);
        }

        public static void EnsureInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;

            // World -> interaction -> interface -> scenery. Each helper checks
            // for existing objects so restart never creates a second copy.
            SisyRestStationBootstrap.EnsureSecondRest(scene);
            SisyOpeningNpcBootstrap.EnsureOpeningNpc();
            SisyTestLaunchPadBootstrap.EnsureInScene(scene);
            SisyWallCheesePunisherBootstrap.EnsureInScene(scene);
            SisyBreakTargetIndicatorBootstrap.EnsureInScene(scene);
            SisySystemPauseMenuBootstrap.EnsureInScene(scene);
            SisyBackgroundBootstrap.EnsureInScene(scene);
        }
    }
}
