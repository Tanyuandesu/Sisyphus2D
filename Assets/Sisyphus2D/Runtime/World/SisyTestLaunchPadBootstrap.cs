using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // Restores the 700m test launch pad in already-generated scenes.
    // Newly generated scenes serialize one directly through SisySceneBuilder.
    public static class SisyTestLaunchPadBootstrap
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

            GameObject[] roots = scene.GetRootGameObjects();
            SisyGameSession session = null;
            Transform worldParent = null;

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponentInChildren<SisyTestLaunchPad>(true) != null)
                    return;

                if (session == null)
                    session = roots[i].GetComponentInChildren<SisyGameSession>(true);

                if (worldParent == null && roots[i].name.StartsWith("WORLD"))
                    worldParent = roots[i].transform;
            }

            if (session == null || session.config == null)
                return;

            SisyTestLaunchPadFactory.Create(
                worldParent,
                session.config,
                SisyTestLaunchPadFactory.DefaultLaunchHeightMeters);
        }
    }
}
