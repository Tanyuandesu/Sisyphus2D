using UnityEngine;

namespace Sisyphus2D
{
    // Camera-driven geometric ruins at three depths, with deterministic,
    // reusable height chunks and NO physics. Far/mid layers also carry a
    // diffuse recycled stone-rain field so the background reads as ambient
    // world motion rather than local piles or spawn colonies.
    [DefaultExecutionOrder(600)] // after SisyCamera's LateUpdate
    public sealed class SisyBackgroundDirector : MonoBehaviour
    {
        [Header("Parallax factors (1 = foreground, 0 = distant)")]
        [Range(0.01f, 0.95f)] public float extremeDistance = 0.08f;
        [Range(0.01f, 0.95f)] public float farDistance = 0.25f;
        [Range(0.01f, 0.95f)] public float middleDistance = 0.55f;
        [Min(8f)] public float chunkHeightMeters = 22f;

        private const int ShapesPerChunk = 5;
        private const int MaxRadius = 12;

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
        private float previousCameraY;
        private bool hasPreviousCameraY;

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
            public SisyBackgroundStoneField stoneField;
        }

        public bool IsReady { get { return layers != null; } }
        public int LayerCount { get { return layers != null ? layers.Length : 0; } }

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
                        if (layers[l].chunks[i].stoneField != null &&
                            layers[l].chunks[i].stoneField.IsSiteActive)
                            count++;
                return count;
            }
        }

        public SisyBackgroundStoneField FindStoneSite(
            int layer, int chunkIndex)
        {
            Transform chunk = FindVisibleChunk(layer, chunkIndex);
            return chunk != null
                ? chunk.GetComponentInChildren<SisyBackgroundStoneField>(true)
                : null;
        }

        // Every reusable far/mid chunk owns a small pooled rain field.
        // Continuous coverage is cheaper and visually calmer than sparse
        // settlement sites that accumulate into visible colonies.
        public static bool HasStoneSite(int layer, int worldIndex)
        {
            return layer == 1 || layer == 2;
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
            float cameraDeltaY = hasPreviousCameraY
                ? cameraXY.y - previousCameraY
                : 0f;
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
                    // No extra Update dispatch or physics world is needed.
                    if (chunk.stoneField != null &&
                        chunk.stoneField.IsSiteActive)
                    {
                        // Cancel the vertical component of camera/parallax
                        // motion for the rain only. Stones should keep falling
                        // steadily even when the player climbs or drops fast.
                        chunk.stoneField.CompensateCameraMotion(
                            cameraDeltaY,
                            layer.factor,
                            Time.unscaledDeltaTime);
                        chunk.stoneField.Step(Time.deltaTime);
                    }
                }
            }

            previousCameraY = cameraXY.y;
            hasPreviousCameraY = true;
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

                    // Continuous visual-only stone rain at two depths.
                    // No dynamic stones are added to the extreme silhouette layer.
                    if (l == 1 || l == 2)
                    {
                        GameObject site = new GameObject(
                            "Reusable distant stone field");
                        site.transform.SetParent(chunk.root, false);
                        chunk.stoneField =
                            site.AddComponent<SisyBackgroundStoneField>();
                        chunk.stoneField.Initialize(l);
                    }
                }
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

            if (chunk.stoneField != null)
            {
                // Overscan the full viewport width so recycled stones enter
                // from everywhere rather than from one left/right colony.
                float halfWidth = gameCamera.orthographicSize *
                    gameCamera.aspect * 1.18f;

                chunk.stoneField.Bind(
                    worldIndex,
                    heightRange,
                    halfWidth,
                    HasStoneSite(layerIndex, worldIndex));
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
