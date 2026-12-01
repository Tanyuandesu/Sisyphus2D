using UnityEngine;

namespace Sisyphus2D
{
    // Test-only launch pad for repeatedly exercising high-altitude movement and recovery.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SisyTestLaunchPad : MonoBehaviour
    {
        [Min(1f)] public float launchHeightMeters = 120f;
        [Min(0f)] public float retriggerCooldownSeconds = 0.35f;

        // Optional user-authored sprite. Leave the original pad visible until
        // this asset exists, so testers can still use the launch pad.
        public const string ArtworkResourcePath = "World/TestLaunchPadAncientBlue";
        public const string ArtworkChildName = "Launch pad visual";

        [Header("Optional artwork (visuals only)")]
        [Min(0.1f)] public float artworkWidthMultiplier = 1f;
        [Range(0f, 1f)] public float artworkSurfaceHeight = 0.44f;
        [Min(0f)] public float launchFlashSeconds = 0.22f;

        // Narrow non-solid landing zone within the visibly glowing deck.
        private const float LandingTriggerWidthFraction = 0.62f;
        private const float LandingTriggerHeightWorld = 0.18f;
        private const float LaunchFromGroundToleranceWorld = 0.48f;
        private const float LaunchFromAboveToleranceWorld = 0.25f;

        private BoxCollider2D padCollider;
        private SpriteRenderer artworkRenderer;
        private Sprite ownedTextureFallbackSprite;
        private float cooldownRemaining;
        private float flashRemaining;

        private static Material cachedUnlitMaterial;

        private static Material GetUnlitArtworkMaterial()
        {
            if (cachedUnlitMaterial != null)
                return cachedUnlitMaterial;

            // Lit sprites can render black in the moonlit test scene, which
            // has no 2D light illuminating this test-only launcher.
            Shader unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlit == null)
                unlit = Shader.Find("Sprites/Default");

            if (unlit == null)
                return null;

            cachedUnlitMaterial = new Material(unlit);
            cachedUnlitMaterial.name = "Sisy Test Launch Pad Unlit";
            cachedUnlitMaterial.hideFlags =
                HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            return cachedUnlitMaterial;
        }

        public bool HasArtwork { get { return artworkRenderer != null && artworkRenderer.sprite != null; } }

        void Awake()
        {
            padCollider = GetComponent<BoxCollider2D>();
            ConfigureLaunchTrigger();

            // Previous builds serialized either 1.0 / 0.5 or 0.65 / 0.44.
            // Bring those legacy defaults to full collider-width artwork.
            // Preserve deliberately customized values.
            bool originalDefaults = Mathf.Approximately(artworkWidthMultiplier, 1f) &&
                Mathf.Approximately(artworkSurfaceHeight, 0.5f);
            bool reducedDefaults = Mathf.Approximately(artworkWidthMultiplier, 0.65f) &&
                Mathf.Approximately(artworkSurfaceHeight, 0.44f);
            if (originalDefaults || reducedDefaults)
            {
                artworkWidthMultiplier = 1f;
                artworkSurfaceHeight = 0.44f;
            }

            RefreshArtwork();
        }

        // Remove the former solid, broad collision box. Retain its upper
        // landing height, but let the player move through the sides.
        private void ConfigureLaunchTrigger()
        {
            if (padCollider == null)
                return;

            float originalTop = padCollider.offset.y + padCollider.size.y * 0.5f;
            float rootHeight = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.0001f);
            float localTriggerHeight = LandingTriggerHeightWorld / rootHeight;

            Vector2 size = new Vector2(
                Mathf.Min(padCollider.size.x, LandingTriggerWidthFraction),
                Mathf.Min(padCollider.size.y, localTriggerHeight));
            padCollider.size = size;
            padCollider.offset = new Vector2(padCollider.offset.x,
                originalTop - size.y * 0.5f);
            padCollider.isTrigger = true;
        }

        // This is safe to call again after a sprite is assigned: reuse the
        // same visual child, without adding colliders.
        public bool RefreshArtwork()
        {
            Sprite sprite = Resources.Load<Sprite>(ArtworkResourcePath);

            // Older Unity imports sliced the whole PNG into dozens of parts;
            // never display one of those partial sprites as the complete pad.
            if (sprite != null && sprite.texture != null &&
                (Mathf.Abs(sprite.rect.width - sprite.texture.width) > 0.5f ||
                 Mathf.Abs(sprite.rect.height - sprite.texture.height) > 0.5f))
            {
                sprite = null;
            }

            if (sprite == null)
            {
                // A bare PNG dropped into Resources may still import as Texture.
                // Support it without demanding manual Sprite Editor setup.
                Texture2D texture = Resources.Load<Texture2D>(ArtworkResourcePath);
                if (texture != null && texture.width > 0 && texture.height > 0)
                {
                    if (ownedTextureFallbackSprite == null ||
                        ownedTextureFallbackSprite.texture != texture)
                    {
                        if (ownedTextureFallbackSprite != null)
                            Destroy(ownedTextureFallbackSprite);
                        ownedTextureFallbackSprite = Sprite.Create(texture,
                            new Rect(0f, 0f, texture.width, texture.height),
                            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                        ownedTextureFallbackSprite.name = "Ancient blue launch pad (texture fallback)";
                    }
                    sprite = ownedTextureFallbackSprite;
                }
            }

            bool applied = ApplyArtwork(sprite);
            if (!applied)
            {
                Debug.LogWarning("[SisyTestLaunchPad] Cannot display " +
                    "Resources/" + ArtworkResourcePath +
                    ". Keeping the original visible placeholder.", this);
            }
            return applied;
        }

        // Separately callable for art iteration and regression tests.
        public bool ApplyArtwork(Sprite sprite)
        {
            if (sprite == null || sprite.bounds.size.x <= 0f ||
                sprite.bounds.size.y <= 0f)
                return false;

            if (padCollider == null)
                padCollider = GetComponent<BoxCollider2D>();
            if (padCollider == null)
                return false;

            SpriteRenderer original = GetComponent<SpriteRenderer>();
            if (original == null)
                return false;

            Material unlit = GetUnlitArtworkMaterial();
            if (unlit == null)
            {
                Debug.LogError("[SisyTestLaunchPad] No unlit sprite shader was " +
                    "found. The original pad remains visible.", this);
                return false;
            }

            Transform art = transform.Find(ArtworkChildName);
            if (art == null)
            {
                art = new GameObject(ArtworkChildName).transform;
                art.SetParent(transform, false);
            }

            artworkRenderer = art.GetComponent<SpriteRenderer>();
            if (artworkRenderer == null)
                artworkRenderer = art.gameObject.AddComponent<SpriteRenderer>();

            // The collision root is 3.2 x 0.36. Counteract this non-uniform
            // scaling on the child and use one world-space art scale for X/Y.
            float rootX = Mathf.Max(Mathf.Abs(transform.lossyScale.x), 0.0001f);
            float rootY = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.0001f);
            // Art still fills the original 3.2-unit body, independently
            // of the new, narrower interaction trigger.
            float visualWorldWidth = rootX;
            float widthRatio = artworkWidthMultiplier > 0f ? artworkWidthMultiplier : 1f;
            float uniformWorldScale = visualWorldWidth * widthRatio / sprite.bounds.size.x;
            art.localScale = new Vector3(uniformWorldScale / rootX,
                uniformWorldScale / rootY, 1f);

            // Align the intended stone landing surface with the ORIGINAL
            // collider top, regardless of sprite pivot, size or aspect ratio.
            float surfaceY = sprite.bounds.min.y +
                sprite.bounds.size.y * Mathf.Clamp01(artworkSurfaceHeight);
            art.localPosition = new Vector3(
                padCollider.offset.x - sprite.bounds.center.x * art.localScale.x,
                padCollider.offset.y + padCollider.size.y * 0.5f -
                    surfaceY * art.localScale.y, 0f);

            artworkRenderer.sprite = sprite;
            artworkRenderer.color = Color.white;
            artworkRenderer.sortingLayerID = original.sortingLayerID;
            artworkRenderer.sortingOrder = original.sortingOrder;
            artworkRenderer.sharedMaterial = unlit;
            artworkRenderer.enabled = true;
            original.enabled = false;
            return true;
        }

        void Update()
        {
            if (artworkRenderer == null)
                return;

            if (flashRemaining > 0f)
                flashRemaining = Mathf.Max(0f, flashRemaining - Time.deltaTime);

            float amount = launchFlashSeconds > 0f
                ? flashRemaining / launchFlashSeconds
                : 0f;
            artworkRenderer.color = Color.Lerp(Color.white,
                new Color(0.60f, 1f, 1f, 1f), amount * 0.55f);
        }

        void OnDestroy()
        {
            if (ownedTextureFallbackSprite != null)
            {
                if (Application.isPlaying)
                    Destroy(ownedTextureFallbackSprite);
                else
                    DestroyImmediate(ownedTextureFallbackSprite);
            }
        }

        void FixedUpdate()
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.fixedDeltaTime);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            TryLaunchFromTrigger(other);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            TryLaunchFromTrigger(other);
        }

        private void TryLaunchFromTrigger(Collider2D other)
        {
            if (cooldownRemaining > 0f || other == null || padCollider == null)
                return;

            SisyPlayer player = other.GetComponent<SisyPlayer>();
            if (player == null)
                player = other.GetComponentInParent<SisyPlayer>();
            if (player == null || player.Hitbox == null)
                return;

            // Fire for landing from above or approaching the stone deck
            // from ground level, never for a far-below passerby.
            float top = padCollider.bounds.max.y;
            float playerBottom = player.Hitbox.bounds.min.y;
            if (playerBottom < top - LaunchFromGroundToleranceWorld ||
                playerBottom > top + LaunchFromAboveToleranceWorld)
                return;

            player.LaunchUpToHeightMeters(launchHeightMeters);
            cooldownRemaining = retriggerCooldownSeconds;
            flashRemaining = launchFlashSeconds;
        }
    }

    public static class SisyTestLaunchPadFactory
    {
        public const float DefaultLaunchHeightMeters = 120f;

        public static SisyTestLaunchPad Create(
            Transform parent,
            SisyGameConfig config,
            float launchHeightMeters = DefaultLaunchHeightMeters)
        {
            if (config == null) return null;

            float x = -Mathf.Min(6f, config.worldWidth * 0.25f);

            GameObject pad = new GameObject(
                "TEST LAUNCH PAD  /  +" + launchHeightMeters.ToString("0") + "m apex");

            if (parent != null)
                pad.transform.SetParent(parent, false);

            pad.transform.position = new Vector3(x, 0.18f, 0f);
            pad.transform.localScale = new Vector3(3.2f, 0.36f, 1f);

            SpriteRenderer sr = pad.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.35f, 1f, 0.48f);
            sr.sortingOrder = 3;

            SisyPaint paint = pad.AddComponent<SisyPaint>();
            paint.tint = sr.color;

            BoxCollider2D collider = pad.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = true; // Never block approach from the side.

            pad.AddComponent<SisyGround>();

            SisyTestLaunchPad launcher = pad.AddComponent<SisyTestLaunchPad>();
            launcher.launchHeightMeters = launchHeightMeters;
            launcher.retriggerCooldownSeconds = 0.35f;
            return launcher;
        }
    }
}
