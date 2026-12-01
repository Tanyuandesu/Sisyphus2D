using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // Restores and retunes the 120m test launch pad in already-generated scenes.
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

            SisyTestLaunchPad existingPad = null;

            for (int i = 0; i < roots.Length; i++)
            {
                if (existingPad == null)
                    existingPad = roots[i].GetComponentInChildren<SisyTestLaunchPad>(true);

                if (session == null)
                    session = roots[i].GetComponentInChildren<SisyGameSession>(true);

                if (worldParent == null && roots[i].name.StartsWith("WORLD"))
                    worldParent = roots[i].transform;
            }

            if (session == null || session.config == null)
                return;

            if (existingPad != null)
            {
                existingPad.launchHeightMeters =
                    SisyTestLaunchPadFactory.DefaultLaunchHeightMeters;
                existingPad.gameObject.name =
                    "TEST LAUNCH PAD  /  +" +
                    SisyTestLaunchPadFactory.DefaultLaunchHeightMeters.ToString("0") +
                    "m apex";
                return;
            }

            SisyTestLaunchPadFactory.Create(
                worldParent,
                session.config,
                SisyTestLaunchPadFactory.DefaultLaunchHeightMeters);
        }
    }
}
