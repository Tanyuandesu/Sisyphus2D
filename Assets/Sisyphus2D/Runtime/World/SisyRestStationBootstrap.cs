using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // Keeps already-generated test scenes compatible with newly added rest stations.
    public static class SisyRestStationBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureSecondRest(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureSecondRest(scene);
        }

        private static void EnsureSecondRest(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return;

            GameObject[] roots = scene.GetRootGameObjects();
            SisyGameSession session = null;
            Transform worldParent = null;

            for (int i = 0; i < roots.Length; i++)
            {
                if (session == null)
                    session = roots[i].GetComponentInChildren<SisyGameSession>(true);

                if (worldParent == null && roots[i].name.StartsWith("WORLD"))
                    worldParent = roots[i].transform;
            }

            if (session == null || session.config == null || session.player == null)
                return;

            float targetHeight =
                session.config.secondRestMeters * session.config.unitsPerMeter;

            SisyRestStation[] stations =
                Object.FindObjectsByType<SisyRestStation>(FindObjectsSortMode.None);

            float firstHeight =
                session.config.firstRestMeters * session.config.unitsPerMeter;

            for (int i = 0; i < stations.Length; i++)
            {
                SisyRestStation station = stations[i];
                if (station == null) continue;

                if (Mathf.Abs(station.transform.position.y - firstHeight) < 0.1f)
                    station.stationIndex = 1;

                if (station.stationIndex == 2 ||
                    Mathf.Abs(station.transform.position.y - targetHeight) < 0.1f)
                {
                    station.stationIndex = 2;
                    return;
                }
            }

            SisyRestStationFactory.Create(
                worldParent,
                session,
                session.player,
                session.config,
                2,
                session.config.secondRestMeters);
        }
    }
}
