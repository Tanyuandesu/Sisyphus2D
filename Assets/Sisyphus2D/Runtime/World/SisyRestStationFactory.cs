using UnityEngine;

namespace Sisyphus2D
{
    // Shared runtime/editor construction path so generated scenes and compatibility
    // bootstraps create identical rest stations.
    public static class SisyRestStationFactory
    {
        public static SisyRestStation Create(
            Transform parent,
            SisyGameSession session,
            SisyPlayer player,
            SisyGameConfig config,
            int stationIndex,
            float heightMeters)
        {
            if (config == null)
                return null;

            float stationHeight = heightMeters * config.unitsPerMeter;

            GameObject station = new GameObject(
                "REST STATION " + stationIndex.ToString("00") +
                "  /  " + heightMeters.ToString("0") + "m");

            if (parent != null)
                station.transform.SetParent(parent, false);

            station.transform.position = new Vector3(0f, stationHeight, 0f);

            SisyRestStation rest = station.AddComponent<SisyRestStation>();
            rest.stationIndex = Mathf.Max(1, stationIndex);
            rest.session = session;
            rest.player = player;
            rest.stationHeightWorld = stationHeight;
            rest.retireDistanceWorld =
                config.restRetireDistanceMeters * config.unitsPerMeter;
            rest.retireDelaySeconds = config.restRetireDelaySeconds;
            rest.blinkSeconds = config.restBlinkSeconds;
            rest.halfTransparentSeconds = config.restHalfTransparentSeconds;
            rest.fadeRoot = station.transform;

            GameObject platform = new GameObject("One-way rest platform");
            platform.transform.SetParent(station.transform, false);
            platform.transform.localScale =
                new Vector3(config.worldWidth, 0.65f, 1f);

            SpriteRenderer renderer = platform.AddComponent<SpriteRenderer>();
            renderer.color = new Color(0.35f, 0.78f, 0.88f);
            renderer.sortingOrder = 2;

            SisyPaint paint = platform.AddComponent<SisyPaint>();
            paint.tint = renderer.color;

            BoxCollider2D platformCollider = platform.AddComponent<BoxCollider2D>();
            platformCollider.size = Vector2.one;
            platformCollider.isTrigger = false;
            platformCollider.usedByEffector = true;

            PlatformEffector2D effector =
                platform.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            platform.AddComponent<SisyGround>();

            SisyRestPlatform restPlatform =
                platform.AddComponent<SisyRestPlatform>();
            restPlatform.station = rest;

            rest.supportCollider = platformCollider;
            rest.supportEffector = effector;
            rest.supportRoot = platform.transform;

            SisyNpcFactory.CreateRestNpc(station.transform, session, player);
            rest.RefreshFadeRenderers();
            return rest;
        }
    }
}
