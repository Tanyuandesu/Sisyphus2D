using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // Add the living procedural background plus the authored extreme-distance
    // plate to existing saved scenes without editing their YAML.
    // Test and 300m Challenge use the same SisyCamera.
    public static class SisyBackgroundBootstrap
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

        public static SisyBackgroundDirector EnsureInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                SisyCamera cameraRig =
                    roots[i].GetComponentInChildren<SisyCamera>(true);
                if (cameraRig == null) continue;

                Camera camera = cameraRig.GetComponent<Camera>();
                if (camera == null || !camera.orthographic)
                    return null;

                SisyArtBackgroundPlate artPlate =
                    cameraRig.GetComponent<SisyArtBackgroundPlate>();
                if (artPlate == null)
                    artPlate = cameraRig.gameObject
                        .AddComponent<SisyArtBackgroundPlate>();

                artPlate.Initialize(camera, cameraRig, cameraRig.config);

                SisyBackgroundDirector director =
                    cameraRig.GetComponent<SisyBackgroundDirector>();
                if (director == null)
                    director = cameraRig.gameObject
                        .AddComponent<SisyBackgroundDirector>();

                director.Initialize(camera, cameraRig.config);
                return director;
            }

            return null;
        }
    }
}
