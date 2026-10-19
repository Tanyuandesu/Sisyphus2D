using System;
using System.Text;
using UnityEngine;

namespace Sisyphus2D
{
    // Extreme-distance authored backdrop for the first 100m.
    // The plate follows the camera almost completely, leaving only a tiny
    // residual parallax so the desert reads as kilometres away instead of
    // a world-space poster. Colour progression is driven by the highest
    // reached height, so falling does not rewind the night toward darkness.
    [DefaultExecutionOrder(580)] // after SisyCamera, before procedural layers
    public sealed class SisyArtBackgroundPlate : MonoBehaviour
    {
        private const string ResourcePrefix =
            "Background/Encoded/BG_DesertNight_0_100_";
        private const int EncodedPartCount = 6;
        private const int SortingOrder = -130;

        [Header("Extreme-distance motion")]
        [Range(0f, 0.10f)] public float horizontalParallax = 0.020f;
        [Range(0f, 0.05f)] public float verticalParallax = 0.008f;
        [Range(1f, 1.15f)] public float overscan = 1.035f;

        [Header("0-100m colour progression")]
        [Min(1f)] public float dawnStartMeters = 15f;
        [Min(1f)] public float dawnEndMeters = 100f;
        [Min(0.1f)] public float colourResponseSeconds = 4f;
        public Color bottomColdTint = new Color(0.78f, 0.86f, 1f, 1f);
        public Color upperTint = new Color(1f, 0.96f, 0.91f, 1f);

        private Camera gameCamera;
        private SisyCamera cameraRig;
        private SisyGameConfig config;
        private Transform plateRoot;
        private SpriteRenderer plateRenderer;
        private Texture2D runtimeTexture;
        private Sprite runtimeSprite;
        private float highestReachedMeters;
        private float visualDawn01;

        public bool IsReady { get { return plateRenderer != null && runtimeSprite != null; } }
        public float HighestReachedMeters { get { return highestReachedMeters; } }
        public float VisualDawn01 { get { return visualDawn01; } }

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
            runtimeTexture = DecodeTexture();
            if (runtimeTexture == null)
            {
                Debug.LogWarning(
                    "SisyArtBackgroundPlate: encoded desert backdrop was not found.");
                return;
            }

            runtimeTexture.name = "BG Desert Night 0-100m (runtime)";
            runtimeTexture.filterMode = FilterMode.Point;
            runtimeTexture.wrapMode = TextureWrapMode.Clamp;
            runtimeTexture.anisoLevel = 0;

            runtimeSprite = Sprite.Create(
                runtimeTexture,
                new Rect(0f, 0f, runtimeTexture.width, runtimeTexture.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            runtimeSprite.name = "BG Desert Night 0-100m";

            GameObject root = new GameObject("SISY ART BACKGROUND / 0-100m desert night");
            plateRoot = root.transform;

            GameObject visual = new GameObject("Extreme-distance authored plate");
            visual.transform.SetParent(plateRoot, false);
            plateRenderer = visual.AddComponent<SpriteRenderer>();
            plateRenderer.sprite = runtimeSprite;
            plateRenderer.sortingOrder = SortingOrder;
            plateRenderer.color = bottomColdTint;
        }

        private Texture2D DecodeTexture()
        {
            StringBuilder encoded = new StringBuilder(36000);
            for (int i = 0; i < EncodedPartCount; i++)
            {
                TextAsset part = Resources.Load<TextAsset>(
                    ResourcePrefix + i.ToString("00"));
                if (part == null)
                    return null;
                encoded.Append(part.text.Trim());
            }

            try
            {
                byte[] bytes = Convert.FromBase64String(encoded.ToString());
                Texture2D texture = new Texture2D(
                    2, 2, TextureFormat.RGBA32, false, false);
                if (!ImageConversion.LoadImage(texture, bytes, true))
                {
                    Destroy(texture);
                    return null;
                }
                return texture;
            }
            catch (FormatException exception)
            {
                Debug.LogError(
                    "SisyArtBackgroundPlate: invalid encoded image. " +
                    exception.Message);
                return null;
            }
        }

        private void Refresh(bool immediate)
        {
            if (gameCamera == null || plateRoot == null ||
                plateRenderer == null || runtimeSprite == null)
                return;

            Vector2 cameraXY = gameCamera.transform.position;
            Vector2 position = PlatePosition(
                cameraXY, horizontalParallax, verticalParallax);
            plateRoot.position = new Vector3(position.x, position.y, 0f);

            FitToCamera();

            float currentMeters = GetCurrentHeightMeters();
            highestReachedMeters = Mathf.Max(highestReachedMeters, currentMeters);
            float targetDawn = HeightProgress(
                highestReachedMeters, dawnStartMeters, dawnEndMeters);

            if (immediate)
            {
                visualDawn01 = targetDawn;
            }
            else
            {
                float rate = 1f / Mathf.Max(0.1f, colourResponseSeconds);
                visualDawn01 = Mathf.MoveTowards(
                    visualDawn01, targetDawn, rate * Time.unscaledDeltaTime);
            }

            plateRenderer.color = Color.Lerp(
                bottomColdTint, upperTint, visualDawn01);
        }

        private float GetCurrentHeightMeters()
        {
            float worldY = gameCamera.transform.position.y;
            if (cameraRig != null && cameraRig.target != null)
                worldY = cameraRig.target.transform.position.y;

            float units = config != null
                ? Mathf.Max(0.01f, config.unitsPerMeter)
                : 1f;
            return Mathf.Max(0f, worldY / units);
        }

        private void FitToCamera()
        {
            float viewHeight = gameCamera.orthographicSize * 2f;
            float viewWidth = viewHeight * gameCamera.aspect;
            Vector2 spriteSize = runtimeSprite.bounds.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f) return;

            float scale = Mathf.Max(
                viewWidth / spriteSize.x,
                viewHeight / spriteSize.y) * overscan;
            plateRenderer.transform.localScale =
                new Vector3(scale, scale, 1f);
        }

        private void OnDestroy()
        {
            if (plateRoot != null)
            {
                if (Application.isPlaying)
                    Destroy(plateRoot.gameObject);
                else
                    DestroyImmediate(plateRoot.gameObject);
            }

            if (runtimeSprite != null)
            {
                if (Application.isPlaying)
                    Destroy(runtimeSprite);
                else
                    DestroyImmediate(runtimeSprite);
            }

            if (runtimeTexture != null)
            {
                if (Application.isPlaying)
                    Destroy(runtimeTexture);
                else
                    DestroyImmediate(runtimeTexture);
            }
        }
    }
}
