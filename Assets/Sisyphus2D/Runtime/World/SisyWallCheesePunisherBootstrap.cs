using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // Adds anti-wall-cheese punishment to existing generated scenes without
    // requiring the editor scene generator to be run again.
    public static class SisyWallCheesePunisherBootstrap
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

            SisyWallCheesePunisher existing =
                Object.FindFirstObjectByType<SisyWallCheesePunisher>();
            if (existing != null)
                return;

            SisyGameSession session =
                Object.FindFirstObjectByType<SisyGameSession>();
            if (session == null || session.config == null || session.player == null)
                return;

            GameObject go = new GameObject("ANTI-CHEESE  /  wall fist");
            SisyWallCheesePunisher punisher =
                go.AddComponent<SisyWallCheesePunisher>();
            punisher.session = session;
            punisher.player = session.player;
            punisher.worldGround = SisyWorldGeometry.FindGround();
        }
    }
}
