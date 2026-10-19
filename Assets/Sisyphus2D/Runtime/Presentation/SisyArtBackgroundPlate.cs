using UnityEngine;

namespace Sisyphus2D
{
    // Authored extreme-distance backdrop for the first 0-100m.
    //
    // The artwork is a normal Sprite asset placed at:
    // Assets/Sisyphus2D/Resources/Background/BG_MoonValley_0_100.png
    //
    // Presentation rules:
    // - very small parallax so the valley reads as kilometres away;
    // - 0m starts zoomed into the centre of the composition;
    // - approaching 100m gradually reveals the full 16:9 artwork;
    // - zoom/reframing follow CURRENT height, so falling reverses them;
    // - tint alone uses the highest reached height, so atmosphere does not
    //   flicker backward while the spatial framing remains physically readable.
    [DefaultExecutionOrder(580)] // after SisyCamera, before procedural layers
    public sealed class SisyArtBackgroundPlate : MonoBehaviour
    {
        private const int SortingOrder = -130;

        [Header("Resource")]
        [Tooltip("Resources.Load<Sprite> path, without extension.")]
        public string spriteResourcePath = "Background/BG_MoonValley_0_100";

        [Header("Extreme-distance motion")]
        [Range(0f, 0.10f)] public float horizontalParallax = 0.020f;
        [Range(0f, 0.05f)] public float verticalParallax = 0.008f;
        [Range(1f, 1.15f)] public float overscan = 1.03f;

        [Header("0-100m composition reveal")]
        [Min(0f)] public float revealStartMeters = 0f;
        [Min(1f)] public float revealEndMeters = 100f;
        [Range(1f, 1.60f)] public float bottomZoomScale = 1.35f;
        [Range(1f, 1.20f)] public float topZoomScale = 1.00f;
        [Min(0.1f)] public float revealResponseSeconds = 3.5f;

        [Header("0-100m vertical framing")]
        [Min(0f)] public float framingStartMeters = 0f;
        [Min(1f)] public float framingEndMeters = 100f;
        [Tooltip("0 = lowest safe framing, 1 = highest safe framing.")]
        [Range(0f, 1f)] public float bottomFraming01 = 0.02f;
        [Tooltip("Higher values reveal more of the moon/sky by 100m.")]
        [Range(0f, 1f)] public float topFraming01 = 0.82f;
        [Min(0.1f)] public float framingResponseSeconds = 3.5f;

        [Header("0-100m colour progression")]
        [Min(0f)] public float tintStartMeters = 18f;
        [Min(1f)] public float tintEndMeters = 100f;
        [Min(0.1f)] public float tintResponseSeconds = 4f;
        public Color bottomColdTint = new Color(0.82f, 0.88f, 1.00f, 1f);
        public Color upperNightTint = new Color(0.98f, 0.97f, 0.94f, 1f);

        private Camera gameCamera;
        private SisyCamera cameraRig;
        private SisyGameConfig config;
        private Transform plateRoot;
        private SpriteRenderer plateRenderer;
        private Sprite loadedSprite;
        private float highestReachedMeters;
        private float visualReveal01;
        private float visualFraming01;
        private float visualTint01;

        public bool IsReady { get { return plateRenderer != null && loadedSprite != null; } }
        public float HighestReachedMeters { get { return highestReachedMeters; } }
        public float VisualReveal01 { get { return visualReveal01; } }
        public float VisualFraming01 { get { return visualFraming01; } }
        public float VisualTint01 { get { return visualTint01; } }

        public void Initialize(Camera camera, SisyCamera rig, SisyGameConfig worldConfig)
        {
            if (camera == null) return;

            gameCamera = camera;
            cameraRig = rig;
            config = worldConfig;

            if (plateRoot == null)
                BuildPlate();

            Refresh(true);
        }

        private void Start()
        {
            if (gameCamera != null) return;

            Camera camera = GetComponent<Camera>();
            SisyCamera rig = GetComponent<SisyCamera>();
            Initialize(camera, rig, rig != null ? rig.config : null);
        }

        private void LateUpdate()
        {
            Refresh(false);
        }

        public static float HeightProgress(float meters, float start, float end)
        {
            if (end <= start) return meters >= end ? 1f : 0f;

            float t = Mathf.InverseLerp(start, end, meters);
            return t * t * (3f - 2f * t);
        }

        public static float ZoomScale(
            float meters, float start, float end,
            float bottomScale, float topScale)
        {
            return Mathf.Lerp(
                bottomScale,
                topScale,
                HeightProgress(meters, start, end));
        }

        public static Vector2 PlatePosition(
            Vector2 cameraXY, float horizontalFactor, float verticalFactor)
        {
            float px = Mathf.Clamp01(horizontalFactor);
            float py = Mathf.Clamp01(verticalFactor);

            return new Vector2(
                cameraXY.x * (1f - px),
                cameraXY.y * (1f - py));
        }

        private void BuildPlate()
        {
            loadedSprite = Resources.Load<Sprite>(spriteResourcePath);

            if (loadedSprite == null)
            {
                Debug.LogWarning(
                    "SisyArtBackgroundPlate: missing Sprite at Resources/" +
                    spriteResourcePath +
                    ". Expected file: Assets/Sisyphus2D/Resources/" +
                    spriteResourcePath + ".png");
                return;
            }

            GameObject root =
                new GameObject("SISY ART BACKGROUND / 0-100m moon valley");
            plateRoot = root.transform;

            GameObject visual =
                new GameObject("Extreme-distance authored plate");
            visual.transform.SetParent(plateRoot, false);

            plateRenderer = visual.AddComponent<SpriteRenderer>();
            plateRenderer.sprite = loadedSprite;
            plateRenderer.sortingOrder = SortingOrder;
            plateRenderer.color = bottomColdTint;
        }

        private void Refresh(bool immediate)
        {
            if (gameCamera == null ||
                plateRoot == null ||
                plateRenderer == null ||
                loadedSprite == null)
                return;

            Vector2 cameraXY = gameCamera.transform.position;
            Vector2 position = PlatePosition(
                cameraXY,
                horizontalParallax,
                verticalParallax);

            plateRoot.position =
                new Vector3(position.x, position.y, 0f);

            float currentMeters = GetCurrentHeightMeters();
            highestReachedMeters =
                Mathf.Max(highestReachedMeters, currentMeters);

            // Spatial presentation follows CURRENT height. On ascent this is
            // identical to the previous behaviour; on descent it smoothly
            // returns toward the lower-height crop and framing.
            float targetReveal = HeightProgress(
                currentMeters,
                revealStartMeters,
                revealEndMeters);

            float targetFraming = Mathf.Lerp(
                bottomFraming01,
                topFraming01,
                HeightProgress(
                    currentMeters,
                    framingStartMeters,
                    framingEndMeters));

            // Atmosphere remains progression-based, so falling does not make
            // the world repeatedly jump between earlier/later colour states.
            float targetTint = HeightProgress(
                highestReachedMeters,
                tintStartMeters,
                tintEndMeters);

            if (immediate)
            {
                visualReveal01 = targetReveal;
                visualFraming01 = targetFraming;
                visualTint01 = targetTint;
            }
            else
            {
                float revealRate =
                    1f / Mathf.Max(0.1f, revealResponseSeconds);
                float framingRate =
                    1f / Mathf.Max(0.1f, framingResponseSeconds);
                float tintRate =
                    1f / Mathf.Max(0.1f, tintResponseSeconds);

                visualReveal01 = Mathf.MoveTowards(
                    visualReveal01,
                    targetReveal,
                    revealRate * Time.unscaledDeltaTime);

                visualFraming01 = Mathf.MoveTowards(
                    visualFraming01,
                    targetFraming,
                    framingRate * Time.unscaledDeltaTime);

                visualTint01 = Mathf.MoveTowards(
                    visualTint01,
                    targetTint,
                    tintRate * Time.unscaledDeltaTime);
            }

            float zoom = Mathf.Lerp(
                bottomZoomScale,
                topZoomScale,
                visualReveal01);

            FitToCamera(zoom, visualFraming01);

            plateRenderer.color = Color.Lerp(
                bottomColdTint,
                upperNightTint,
                visualTint01);
        }

        private float GetCurrentHeightMeters()
        {
            float worldY = gameCamera.transform.position.y;

            // Use player height when available, because SisyCamera intentionally
            // applies vertical framing and look-down offsets.
            if (cameraRig != null && cameraRig.target != null)
                worldY = cameraRig.target.transform.position.y;

            float units = config != null
                ? Mathf.Max(0.01f, config.unitsPerMeter)
                : 1f;

            return Mathf.Max(0f, worldY / units);
        }

        private void FitToCamera(float zoomScale, float framing01)
        {
            float viewHeight = gameCamera.orthographicSize * 2f;
            float viewWidth = viewHeight * gameCamera.aspect;
            Vector2 spriteSize = loadedSprite.bounds.size;

            if (spriteSize.x <= 0f || spriteSize.y <= 0f)
                return;

            // Always cover the full viewport first. The square background has
            // extra vertical image area on a widescreen camera, which becomes
            // the safe travel range used for height-based composition drift.
            float coverScale = Mathf.Max(
                viewWidth / spriteSize.x,
                viewHeight / spriteSize.y);

            float finalScale =
                coverScale * overscan * Mathf.Max(1f, zoomScale);

            Transform visual = plateRenderer.transform;
            visual.localScale =
                new Vector3(finalScale, finalScale, 1f);

            // Only use image area that exists outside the viewport.
            // framing01 = 0 shows the lowest safe portion of the artwork
            // (sprite moves upward). framing01 = 1 shows the highest safe
            // portion (sprite moves downward). This prevents exposed edges.
            float scaledHeight = spriteSize.y * finalScale;
            float safeHalfTravel =
                Mathf.Max(0f, (scaledHeight - viewHeight) * 0.5f);

            float safeY = Mathf.Lerp(
                safeHalfTravel,
                -safeHalfTravel,
                Mathf.Clamp01(framing01));

            visual.localPosition =
                new Vector3(0f, safeY, 0f);
        }

        private void OnDestroy()
        {
            if (plateRoot == null) return;

            if (Application.isPlaying)
                Destroy(plateRoot.gameObject);
            else
                DestroyImmediate(plateRoot.gameObject);
        }
    }
}
