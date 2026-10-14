using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // Switches the existing test scene to a finite challenge without modifying
    // serialized test stations or requiring the scene builder to run again.
    public static class SisyChallengeWorld
    {
        public static void Configure(SisyGameSession session)
        {
            if (session == null || session.config == null || session.player == null)
                return;

            SisyGameConfig config = session.config;
            Transform world = FindWorldRoot();

            SisyRestStation[] testStations =
                Object.FindObjectsByType<SisyRestStation>(FindObjectsSortMode.None);
            for (int i = 0; i < testStations.Length; i++)
            {
                if (testStations[i] == null)
                    continue;
                if (world == null)
                    world = testStations[i].transform.parent;
                testStations[i].gameObject.SetActive(false);
            }

            // The 120m test launch pad bypasses the challenge.
            // The one-shot opening ability NPC is legitimate progression and
            // must remain available in both Test and Challenge modes.
            SisyTestLaunchPad[] pads =
                Object.FindObjectsByType<SisyTestLaunchPad>(FindObjectsSortMode.None);
            for (int i = 0; i < pads.Length; i++)
                pads[i].gameObject.SetActive(false);

            EnsureOpeningNpc(session);

            for (int i = 1; i <= SisyChallengeRules.RestStationCount(config); i++)
            {
                float meters = i * Mathf.Max(1f, config.challengeRestEveryMeters);
                SisyRestStationFactory.Create(
                    world, session, session.player, config, i, meters);
            }

            ExtendSideWalls(world, config);
            AddHeightGuides(world, config);
            Physics2D.SyncTransforms();

            if (session.spawner != null)
                session.spawner.RefreshRestStations();
        }

        private static void EnsureOpeningNpc(SisyGameSession session)
        {
            // Existing authored scene NPC takes priority. This fallback also
            // supports old scenes that were saved before the opening NPC existed.
            SisyNpc[] existing =
                Object.FindObjectsByType<SisyNpc>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                SisyNpc npc = existing[i];
                if (npc == null || npc.session != session ||
                    npc.NpcId != "start_guide")
                    continue;

                npc.player = session.player;
                npc.gameObject.SetActive(true);
                return;
            }

            Transform parent = session.transform.parent != null
                ? session.transform.parent : session.transform;
            SisyNpcFactory.CreateOpeningNpc(
                parent, session, session.player);
        }

        private static Transform FindWorldRoot()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
                return null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                if (roots[i].name.StartsWith("WORLD"))
                    return roots[i].transform;
            return null;
        }

        private static void ExtendSideWalls(Transform world, SisyGameConfig config)
        {
            if (world == null)
                return;

            float requiredTop = config.challengeGoalMeters * config.unitsPerMeter + 12f;
            foreach (Transform child in world)
            {
                if (child.name != "Left limit" && child.name != "Right limit")
                    continue;

                BoxCollider2D collider = child.GetComponent<BoxCollider2D>();
                if (collider == null || collider.bounds.max.y >= requiredTop)
                    continue;

                float oldHeight = Mathf.Max(0.001f, collider.bounds.size.y);
                float bottom = collider.bounds.min.y;
                float newHeight = requiredTop - bottom;
                Vector3 scale = child.localScale;
                scale.y *= newHeight / oldHeight;
                child.localScale = scale;

                Vector3 position = child.position;
                position.y = bottom + newHeight * 0.5f;
                child.position = position;
            }
        }

        private static void AddHeightGuides(Transform world, SisyGameConfig config)
        {
            if (world == null)
                return;

            int first = Mathf.FloorToInt(config.generatedWorldHeightMeters / 10f) + 1;
            int last = Mathf.FloorToInt(config.challengeGoalMeters / 10f);

            for (int ten = first; ten <= last; ten++)
            {
                int meters = ten * 10;
                GameObject guide = new GameObject(
                    meters.ToString() + "m / challenge guide");
                guide.transform.SetParent(world, false);
                guide.transform.localPosition =
                    new Vector3(0f, meters * config.unitsPerMeter, 0f);
                guide.transform.localScale =
                    new Vector3(config.worldWidth, 0.018f, 1f);
                SpriteRenderer renderer = guide.AddComponent<SpriteRenderer>();
                SisyVisual.Setup(renderer, new Color(0.22f, 0.42f, 0.47f), 0);
            }
        }
    }
}
