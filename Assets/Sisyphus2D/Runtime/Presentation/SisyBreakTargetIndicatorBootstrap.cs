using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // Keeps old generated scenes compatible: the white C target indicator
    // works in both endless test and finite challenge modes automatically.
    public static class SisyBreakTargetIndicatorBootstrap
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

        private static void EnsureInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return;

            SisyBreakTargetIndicator existing =
                Object.FindFirstObjectByType<SisyBreakTargetIndicator>();
            if (existing != null)
                return;

            SisyGameSession session =
                Object.FindFirstObjectByType<SisyGameSession>();
            if (session == null || session.player == null ||
                session.spawner == null)
                return;

            GameObject go = new GameObject(
                "C BREAK TARGET / white uppercase C");
            SisyBreakTargetIndicator indicator =
                go.AddComponent<SisyBreakTargetIndicator>();
            indicator.session = session;
            indicator.player = session.player;
            indicator.spawner = session.spawner;
        }
    }
}
