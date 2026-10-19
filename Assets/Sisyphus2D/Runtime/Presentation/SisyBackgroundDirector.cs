using UnityEngine;

namespace Sisyphus2D
{
    // Stage 1 living-world prototype: camera-driven geometric ruins at three
    // depths, with deterministic, reusable height chunks and NO physics.
    // Later phases can add falling stones and authored height landmarks.
    [DefaultExecutionOrder(600)] // after SisyCamera's LateUpdate
    public sealed class SisyBackgroundDirector : MonoBehaviour
    {
        [Header("Parallax factors (1 = foreground, 0 = distant)")]
        [Range(0.01f, 0.95f)] public float extremeDistance = 0.08f;
        [Range(0.01f, 0.95f)] public float farDistance = 0.25f;
        [Range(0.01f, 0.95f)] public float middleDistance = 0.55f;
        [Min(8f)] public float chunkHeightMeters = 22f;

        [Header("Stage 3 / persistent height landmarks")]
        [Tooltip("Toggle the large 0–300m silhouettes independently from Stage 2.5.")]
        public bool showLandmarks = true;
        [Range(0f, 1f)] public float landmarkOpacity = 0.90f;

        private const int ShapesPerChunk = 5;
        private const int MaxRadius = 12;
        public const int FarSiteSlotsPerChunk = 3;
        public const int MidSiteSlotsPerChunk = 2;

        private static readonly Color[] Palette =
        {
            new Color(0.20f, 0.29f, 0.35f, 0.23f),
            new Color(0.24f, 0.34f, 0.38f, 0.33f),
            new Color(0.31f, 0.39f, 0.41f, 0.36f)
        };
        private static readonly string[] LayerNames =
            { "01 Distant silhouettes", "02 Far ruins", "03 Midground fragments" };
        private static readonly int[] SortOrders = { -90, -65, -40 };

        private Camera gameCamera;
        private SisyGameConfig config;
        private GameObject sceneryRoot;
        private Layer[] layers;
        private SisyBackgroundDriftLayer[] driftLayers;
        private SisyBackgroundLandmark[] landmarks;

        private sealed class Layer
        {
            public Transform root;
            public float factor;
            public int radius;
            public Chunk[] chunks;
        }

        private sealed class Chunk
        {
            public int index = int.MinValue;
            public Transform root;
            public SpriteRenderer[] shapes;
            public SisyBackgroundStoneField[] stoneFields;
        }

        public bool IsReady { get { return layers != null; } }
        public int LayerCount { get { return layers != null ? layers.Length : 0; } }
        public int DriftLayerCount
        {
            get { return driftLayers == null ? 0 : driftLayers.Length; }
        }

        public int LandmarkCount
        {
            get { return landmarks == null ? 0 : landmarks.Length; }
        }

        public int VisibleLandmarkCount
        {
            get
            {
                if (landmarks == null) return 0;
                int count = 0;
                for (int i = 0; i < landmarks.Length; i++)
                    if (landmarks[i].IsShown) count++;
                return count;
            }
        }

        public SisyBackgroundLandmark GetLandmark(int index)
        {
            return landmarks != null && index >= 0 &&
                index < landmarks.Length ? landmarks[index] : null;
        }
        public SisyBackgroundDriftLayer GetDriftLayer(int index)
        {
            return driftLayers != null && index >= 0 && index < driftLayers.Length
                ? driftLayers[index] : null;
        }

        public void Initialize(Camera camera, SisyGameConfig worldConfig = null)
        {
            if (camera == null) return;
            gameCamera = camera;
            config = worldConfig;
            if (layers == null)
                BuildLayers();
            Refresh();
        }

        private void Start()
        {
            if (gameCamera != null) return;
            Camera camera = GetComponent<Camera>();
            SisyCamera rig = GetComponent<SisyCamera>();
            Initialize(camera, rig != null ? rig.config : null);
        }

        // Parallax is recomputed from the camera's ABSOLUTE pose each frame.
        // No accumulated drift after look-down, camera teleports or restart.
        public static Vector2 CameraOffset(Vector2 cameraXY, float factor)
        {
            return (1f - Mathf.Clamp01(factor)) * cameraXY;
        }

        public static Vector2 ProjectWorldPoint(
            Vector2 authoredPoint, Vector2 cameraXY, float factor)
        {
            float p = Mathf.Clamp01(factor);
            return cameraXY * (1f - p) + authoredPoint * p;
        }

        public static int ChunkAtHeight(float cameraY, float chunkHeight)
        {
            return Mathf.FloorToInt(cameraY / Mathf.Max(0.001f, chunkHeight));
        }

        public float WorldChunkHeight
        {
            get
            {
                float scale = config != null
                    ? Mathf.Max(0.01f, config.unitsPerMeter) : 1f;
                return Mathf.Max(0.1f, chunkHeightMeters * scale);
            }
        }

        public Transform GetLayerRoot(int layer)
        {
            return layers != null && layer >= 0 && layer < layers.Length
                ? layers[layer].root : null;
        }

        public int VisibleStoneSiteCount
        {
            get
            {
                if (layers == null) return 0;
                int count = 0;
                for (int l = 1; l < layers.Length; l++)
                    for (int i = 0; i < layers[l].chunks.Length; i++)
                    {
                        SisyBackgroundStoneField[] sites =
                            layers[l].chunks[i].stoneFields;
                        if (sites == null) continue;
                        for (int j = 0; j < sites.Length; j++)
                            if (sites[j].IsSiteActive) count++;
                    }
                return count;
            }
        }

        public SisyBackgroundStoneField FindStoneSite(
            int layer, int chunkIndex, int slot = 0)
        {
            if (layers == null || layer < 0 || layer >= layers.Length)
                return null;
            Chunk[] chunks = layers[layer].chunks;
            for (int i = 0; i < chunks.Length; i++)
                if (chunks[i].index == chunkIndex)
                {
                    SisyBackgroundStoneField[] sites = chunks[i].stoneFields;
                    return sites != null && slot >= 0 && slot < sites.Length
                        ? sites[slot] : null;
                }
            return null;
        }

        public int StoneSiteSlots(int layer)
        {
            if (layer == 1) return FarSiteSlotsPerChunk;
            if (layer == 2) return MidSiteSlotsPerChunk;
            return 0;
        }

        // Sites appear on alternate absolute height bands and are recycled
        // with their chunk; the same layout works beyond the 300m goal.
        public static bool HasStoneSite(int layer, int worldIndex,
            int siteSlot = 0)
        {
            if (layer != 1 && layer != 2) return false;
            int limit = layer == 1 ? FarSiteSlotsPerChunk : MidSiteSlotsPerChunk;
            if (siteSlot < 0 || siteSlot >= limit) return false;
            // Preserve the former anchor positions as stable landmarks.
            if (siteSlot == 0 && layer == 1 && worldIndex % 3 == 0)
                return true;
            if (siteSlot == 0 && layer == 2 && (worldIndex + 1) % 3 == 0)
                return true;
            float threshold = layer == 1
                ? (siteSlot == 0 ? 0.62f : siteSlot == 1 ? 0.58f : 0.40f)
                : (siteSlot == 0 ? 0.42f : 0.32f);
            return Variation(worldIndex, layer, 500 + siteSlot * 29) <
                threshold;
        }

        public static float SiteHorizontalFraction(
            int layer, int worldIndex, int siteSlot)
        {
            int count = layer == 1 ? FarSiteSlotsPerChunk
                : MidSiteSlotsPerChunk;
            float jitter = Variation(worldIndex, layer,
                610 + siteSlot * 47);
            return (siteSlot + 0.18f + 0.64f * jitter) / count;
        }

        public Transform FindVisibleChunk(int layer, int chunkIndex)
        {
            if (layers == null || layer < 0 || layer >= layers.Length)
                return null;
            Chunk[] chunks = layers[layer].chunks;
            for (int i = 0; i < chunks.Length; i++)
                if (chunks[i].index == chunkIndex)
                    return chunks[i].root;
            return null;
        }

        private void LateUpdate()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (gameCamera == null || layers == null) return;
            Vector2 cameraXY = gameCamera.transform.position;
            float height = WorldChunkHeight;
            int center = ChunkAtHeight(cameraXY.y, height);

            for (int layerIndex = 0; layerIndex < layers.Length; layerIndex++)
            {
                Layer layer = layers[layerIndex];
                Vector2 offset = CameraOffset(cameraXY, layer.factor);
                layer.root.position = new Vector3(offset.x, offset.y, 0f);

                for (int i = 0; i < layer.chunks.Length; i++)
                {
                    int worldIndex = center + i - layer.radius;
                    Chunk chunk = layer.chunks[i];
                    chunk.root.localPosition =
                        new Vector3(0f, worldIndex * height * layer.factor, 0f);
                    if (chunk.index != worldIndex)
                        ConfigureChunk(chunk, worldIndex, layerIndex,
                            layer.factor, height);

                    // World time is zero while paused / title / completed.
                    // Every sparse site's lifetime is bounded by its chunk.
                    if (chunk.stoneFields != null)
                        for (int site = 0; site < chunk.stoneFields.Length; site++)
                            if (chunk.stoneFields[site].IsSiteActive)
                                chunk.stoneFields[site].Step(Time.deltaTime);
                }
            }

            // Ultra-small airborne fragments inhabit the entire viewport,
            // not just the few local rock piles. World-time freezes on pause.
            if (driftLayers != null)
                for (int i = 0; i < driftLayers.Length; i++)
                    driftLayers[i].Refresh(cameraXY, Time.time);

            // Fixed world-height landmarks move with their parent parallax
            // roots; only visibility/opacity changes here, never positions.
            // Their shapes continue across 50m stations without hard cuts.
            if (landmarks != null)
                for (int i = 0; i < landmarks.Length; i++)
                    landmarks[i].UpdateForCamera(
                        cameraXY, gameCamera.orthographicSize,
                        showLandmarks, landmarkOpacity);
        }

        private void BuildLayers()
        {
            // Detached world-space root: parenting directly under the camera
            // would apply camera translation a second time.
            sceneryRoot = new GameObject("SISY BACKGROUND / stage-1 parallax");
            layers = new Layer[3];
            float[] factors = { extremeDistance, farDistance, middleDistance };
            float height = WorldChunkHeight;

            for (int l = 0; l < layers.Length; l++)
            {
                Layer layer = new Layer();
                layers[l] = layer;
                layer.factor = Mathf.Clamp(factors[l], 0.01f, 0.95f);
                // Include one extra chunk beyond the visible vertical span.
                layer.radius = Mathf.Clamp(Mathf.CeilToInt(
                    (gameCamera.orthographicSize + 6f) /
                    (layer.factor * height)) + 1, 2, MaxRadius);
                GameObject layerObject = new GameObject(LayerNames[l]);
                layer.root = layerObject.transform;
                layer.root.SetParent(sceneryRoot.transform, false);
                int count = layer.radius * 2 + 1;
                layer.chunks = new Chunk[count];

                for (int i = 0; i < count; i++)
                {
                    Chunk chunk = new Chunk();
                    layer.chunks[i] = chunk;
                    GameObject segment = new GameObject(
                        "Reusable backdrop segment " + i);
                    chunk.root = segment.transform;
                    chunk.root.SetParent(layer.root, false);
                    chunk.shapes = new SpriteRenderer[ShapesPerChunk];
                    for (int j = 0; j < ShapesPerChunk; j++)
                    {
                        GameObject shape = new GameObject(
                            "Geometric ruin " + j);
                        shape.transform.SetParent(chunk.root, false);
                        SpriteRenderer renderer =
                            shape.AddComponent<SpriteRenderer>();
                        renderer.sortingOrder = SortOrders[l] + j;
                        chunk.shapes[j] = renderer;
                    }

                    // Several tiny settlements in different horizontal and
                    // vertical positions replace the old single hotspot.
                    // Each slot is allocated once and recycled by the chunk.
                    int sites = l == 1 ? FarSiteSlotsPerChunk
                        : l == 2 ? MidSiteSlotsPerChunk : 0;
                    if (sites > 0)
                    {
                        chunk.stoneFields = new SisyBackgroundStoneField[sites];
                        for (int siteSlot = 0; siteSlot < sites; siteSlot++)
                        {
                            GameObject field = new GameObject(
                                "Distant settlement " + siteSlot);
                            field.transform.SetParent(chunk.root, false);
                            var simulator =
                                field.AddComponent<SisyBackgroundStoneField>();
                            simulator.Initialize(l);
                            chunk.stoneFields[siteSlot] = simulator;
                        }
                    }
                }
            }

            driftLayers = new SisyBackgroundDriftLayer[3];
            for (int l = 0; l < driftLayers.Length; l++)
            {
                GameObject drifting = new GameObject(
                    "Diffuse airborne fragments / depth " + l);
                drifting.transform.SetParent(sceneryRoot.transform, false);
                var field = drifting.AddComponent<SisyBackgroundDriftLayer>();
                int columns = l == 0 ? 8 : l == 1 ? 6 : 4;
                int rows = l == 0 ? 4 : 3;
                field.Initialize(gameCamera, factors[l], l,
                    columns, rows);
                driftLayers[l] = field;
            }

            // Prebuild fixed route-spanning landmarks once. Unlike the small
            // procedurally recycled ruins, these keep a stable absolute
            // height and silhouette across the entire 300m ascent.
            landmarks = new SisyBackgroundLandmark[
                SisyBackgroundLandmark.RouteCount];
            float unitsPerMeter = config != null
                ? Mathf.Max(0.01f, config.unitsPerMeter) : 1f;
            for (int i = 0; i < landmarks.Length; i++)
            {
                SisyBackgroundLandmark.LandmarkSpec spec =
                    SisyBackgroundLandmark.RouteAt(i);
                GameObject landmark = new GameObject(
                    "HEIGHT LANDMARK / " + spec.name);
                landmark.transform.SetParent(
                    layers[spec.depthLayer].root, false);
                SisyBackgroundLandmark visual =
                    landmark.AddComponent<SisyBackgroundLandmark>();
                visual.Configure(spec, gameCamera, unitsPerMeter,
                    layers[spec.depthLayer].factor);
                landmarks[i] = visual;
            }
        }

        private static uint Hash(int value)
        {
            unchecked
            {
                uint h = (uint)value;
                h ^= h >> 16;
                h *= 0x7feb352d;
                h ^= h >> 15;
                h *= 0x846ca68b;
                h ^= h >> 16;
                return h;
            }
        }

        public static float Variation(int heightIndex, int layer, int salt)
        {
            uint seed = Hash(heightIndex * 1013 + layer * 6991 + salt * 31337);
            return (seed & 0xffff) / 65535f;
        }

        private void ConfigureChunk(
            Chunk chunk, int worldIndex, int layerIndex,
            float factor, float worldChunkHeight)
        {
            chunk.index = worldIndex;
            float width = Mathf.Max(11f,
                gameCamera.orthographicSize * gameCamera.aspect * 1.7f);
            float heightRange = worldChunkHeight * factor;
            for (int i = 0; i < chunk.shapes.Length; i++)
            {
                float spread = Variation(worldIndex, layerIndex, i * 4 + 1);
                float rise = Variation(worldIndex, layerIndex, i * 4 + 2);
                float size = Variation(worldIndex, layerIndex, i * 4 + 3);
                float tone = Variation(worldIndex, layerIndex, i * 4 + 4);
                Transform transform = chunk.shapes[i].transform;
                float x = Mathf.Lerp(-width, width, spread);
                float y = (rise - 0.5f) * heightRange * 0.8f;
                transform.localPosition = new Vector3(x, y, 0f);
                transform.localRotation = Quaternion.identity;

                // Pillars, lintels and fractured stone silhouettes. Geometric
                // white-box placeholders only; no authored PNGs or physics.
                Vector3 scale;
                switch (i)
                {
                    case 0: // wide ruin foundation
                        scale = new Vector3(5f + size * 5f,
                            1.5f + size * 1.5f, 1f);
                        break;
                    case 1: // standing ancient pillar
                        scale = new Vector3(1f + size * 1.2f,
                            4f + size * 5f, 1f);
                        break;
                    case 2: // cracked bridge slab
                        scale = new Vector3(3f + size * 5f,
                            0.35f + size * 0.35f, 1f);
                        break;
                    case 3: // sharp collapsed spire
                        scale = new Vector3(2f + size * 3f,
                            2f + size * 4f, 1f);
                        break;
                    default: // worn stone remnant
                        scale = new Vector3(1.2f + size * 2f,
                            0.6f + size * 1.7f, 1f);
                        break;
                }
                // Density, opacity and silhouette size fall with depth:
                // distant scenery must not look like interactive blocks or
                // paint an opaque curtain across the screen.
                bool visible = layerIndex == 0
                    ? i == 1 || i == 3
                    : layerIndex == 1 || i != 4;
                chunk.shapes[i].enabled = visible;
                float depthScale = layerIndex == 0 ? 0.42f
                    : layerIndex == 1 ? 0.65f : 0.85f;
                transform.localScale = scale * depthScale;
                Color color = Palette[layerIndex];
                color.a *= Mathf.Lerp(0.65f, 1f, tone);
                if (i == 3)
                    SisyVisual.SetupPieceShape(chunk.shapes[i],
                        SisyPieceShape.Triangle, color, SortOrders[layerIndex] + i);
                else
                    SisyVisual.Setup(chunk.shapes[i], color,
                        SortOrders[layerIndex] + i);
                chunk.shapes[i].color = color;
            }

            if (chunk.stoneFields != null)
            {
                float halfWidth = gameCamera.orthographicSize *
                    gameCamera.aspect;
                for (int slot = 0; slot < chunk.stoneFields.Length; slot++)
                {
                    float fraction = SiteHorizontalFraction(
                        layerIndex, worldIndex, slot);
                    float horizontal = Mathf.Lerp(
                        -halfWidth * 1.08f, halfWidth * 1.08f, fraction);
                    float vertical = (Variation(worldIndex, layerIndex,
                        820 + slot * 37) - 0.5f) * heightRange * 0.7f;
                    chunk.stoneFields[slot].Bind(worldIndex,
                        heightRange * 0.75f, horizontal,
                        HasStoneSite(layerIndex, worldIndex, slot),
                        slot, vertical);
                }
            }
        }

        private void OnDestroy()
        {
            if (sceneryRoot == null) return;
            if (Application.isPlaying)
                Destroy(sceneryRoot);
            else
                DestroyImmediate(sceneryRoot);
        }
    }
}
