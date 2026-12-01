using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    // Confirms a real landing on the one-way rest floor.
    // Landing begins rest. The next fresh jump resumes piece rain.
    public sealed class SisyRestPlatform : MonoBehaviour
    {
        public const string ArtworkChildName = "Night desert rest platform art";
        public SisyRestStation station;

        void Awake()
        {
            // Runs for both serialized legacy rest stations and new stations
            // created through SisyRestStationFactory. Never touches physics.
            EnsureArtwork();
        }

        public bool EnsureArtwork()
        {
            // Avoid decorating other SisyGround markers or test fixtures.
            if (gameObject.name != "One-way rest platform")
                return false;

            return SisyRestPlatformArtwork.Apply(transform,
                GetComponent<SpriteRenderer>(), GetComponent<BoxCollider2D>());
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            ConfirmLanding(collision);
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            ConfirmLanding(collision);
        }

        void OnCollisionExit2D(Collision2D collision)
        {
            if (station == null || collision == null) return;

            SisyPlayer player = collision.gameObject != null
                ? collision.gameObject.GetComponent<SisyPlayer>()
                : null;

            if (player != null)
                station.ConfirmPlayerLeftFloor(player);
        }

        private void ConfirmLanding(Collision2D collision)
        {
            if (station == null || collision == null) return;

            SisyPlayer player = collision.gameObject != null
                ? collision.gameObject.GetComponent<SisyPlayer>()
                : null;

            if (player == null) return;

            if (station.supportCollider == null) return;
            float top = station.supportCollider.bounds.max.y;
            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);
                if (Mathf.Abs(contact.point.y - top) > 0.08f ||
                    Mathf.Abs(contact.normal.y) < 0.5f)
                    continue;

                station.ConfirmPlayerLanded(player);
                return;
            }
        }
    }

    // Purely visual, deterministic moonlit sandstone. Kept in this source file
    // so old scenes gain the new look without reauthoring Unity prefabs.
    internal static class SisyRestPlatformArtwork
    {
        private const int PixelsPerUnit = 64;
        private static readonly Dictionary<Vector2Int, Sprite> cachedSprites =
            new Dictionary<Vector2Int, Sprite>();
        private static Material cachedMaterial;

        public static bool Apply(Transform platform, SpriteRenderer original,
            BoxCollider2D collider)
        {
            if (platform == null || original == null || collider == null)
                return false;

            Material material = GetUnlitMaterial();
            if (material == null)
            {
                Debug.LogWarning("[SisyRestPlatform] No unlit sprite shader available.",
                    platform);
                return false;
            }

            int width = Mathf.Clamp(Mathf.RoundToInt(
                Mathf.Abs(platform.lossyScale.x * collider.size.x) *
                PixelsPerUnit), 16, 4096);
            int height = Mathf.Clamp(Mathf.RoundToInt(
                Mathf.Abs(platform.lossyScale.y * collider.size.y) *
                PixelsPerUnit), 12, 256);
            Sprite sprite = GetOrCreateSprite(width, height);

            Transform art = platform.Find(SisyRestPlatform.ArtworkChildName);
            if (art == null)
            {
                art = new GameObject(SisyRestPlatform.ArtworkChildName).transform;
                art.SetParent(platform, false);
            }

            art.localPosition = new Vector3(collider.offset.x, collider.offset.y, 0f);
            art.localRotation = Quaternion.identity;
            // Compensate for texture rounding, keeping all edges exactly
            // flush with the original one-way support collider.
            art.localScale = new Vector3(
                collider.size.x * PixelsPerUnit / width,
                collider.size.y * PixelsPerUnit / height, 1f);

            SpriteRenderer renderer = art.GetComponent<SpriteRenderer>();
            if (renderer == null)
                renderer = art.gameObject.AddComponent<SpriteRenderer>();

            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingLayerID = original.sortingLayerID;
            renderer.sortingOrder = original.sortingOrder;
            renderer.color = Color.white;
            renderer.enabled = true;
            original.enabled = false;
            return true;
        }

        private static Material GetUnlitMaterial()
        {
            if (cachedMaterial != null)
                return cachedMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader == null)
                return null;

            cachedMaterial = new Material(shader);
            cachedMaterial.name = "Sisy Moonlit Sandstone Unlit";
            cachedMaterial.hideFlags =
                HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            return cachedMaterial;
        }

        private static Sprite GetOrCreateSprite(int width, int height)
        {
            Vector2Int key = new Vector2Int(width, height);
            Sprite sprite;
            if (cachedSprites.TryGetValue(key, out sprite) && sprite != null)
                return sprite;

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "Sisy moonlit rest sandstone";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                int depth = height - 1 - y;
                for (int x = 0; x < width; x++)
                {
                    // Very low saturation blue-grey, matching the desert
                    // ground. Broad mottling and fine sand grain stay subtle.
                    int broad = Hash(x / 22, y / 7, 17) % 9 - 4;
                    int grain = Hash(x / 4, y / 3, 29) % 7 - 3;
                    int value = broad + grain;
                    int light = depth <= 2 ? 17 : depth <= 5 ? 9 : 0;
                    int shade = y <= 2 ? -11 : 0;
                    pixels[y * width + x] = new Color32(
                        (byte)Mathf.Clamp(43 + value + light + shade, 0, 255),
                        (byte)Mathf.Clamp(49 + value + light + shade, 0, 255),
                        (byte)Mathf.Clamp(64 + value + light + shade, 0, 255),
                        255);
                }
            }

            // Cut-stone seams spaced far apart, not a busy tiled pattern.
            for (int cell = 1; cell * 245 < width; cell++)
            {
                int x = cell * 245 + Hash(cell, 3, 43) % 19 - 9;
                for (int y = 4; y < height - 5; y++)
                {
                    int stagger = (y / 7) % 3 - 1;
                    Shade(pixels, width, height, x + stagger, y, -12);
                    if (y % 7 == 0)
                        Shade(pixels, width, height, x + stagger + 1, y, -6);
                }
            }

            // Very sparse natural cracks and tiny stone flecks.
            for (int cell = 0; cell * 93 < width; cell++)
            {
                int x = cell * 93 + Hash(cell, 1, 53) % 48;
                int y = 5 + Hash(cell, 2, 59) % Mathf.Max(1, height - 11);
                int len = 3 + Hash(cell, 3, 61) % 9;
                for (int j = 0; j < len; j++)
                {
                    Shade(pixels, width, height, x + j,
                        y + (j / 3) % 2, -8);
                }
                int pebbleX = cell * 93 + Hash(cell, 4, 71) % 75;
                int pebbleY = 5 + Hash(cell, 5, 73) % Mathf.Max(1, height - 10);
                Shade(pixels, width, height, pebbleX, pebbleY, 9);
                Shade(pixels, width, height, pebbleX + 1, pebbleY - 1, -6);
            }

            // Restrained, shallow-carved geometric markers. Their desaturated
            // blue-teal tint separates a safe rest platform from desert soil.
            for (int x = 145; x < width - 90; x += 320)
            {
                int cy = Mathf.Clamp(height / 2, 5, height - 6);
                for (int k = -3; k <= 3; k++)
                {
                    int gap = 3 - Mathf.Abs(k);
                    Tint(pixels, width, height, x + k, cy + gap);
                    Tint(pixels, width, height, x + k, cy - gap);
                }
                Tint(pixels, width, height, x, cy);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            sprite = Sprite.Create(texture, new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = "Sisy moonlit rest platform";
            cachedSprites[key] = sprite;
            return sprite;
        }

        private static void Shade(Color32[] pixels, int width, int height,
            int x, int y, int change)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            int index = y * width + x;
            Color32 c = pixels[index];
            pixels[index] = new Color32(
                (byte)Mathf.Clamp(c.r + change, 0, 255),
                (byte)Mathf.Clamp(c.g + change, 0, 255),
                (byte)Mathf.Clamp(c.b + change, 0, 255), 255);
        }

        private static void Tint(Color32[] pixels, int width, int height,
            int x, int y)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            pixels[y * width + x] = new Color32(78, 103, 113, 255);
        }

        private static int Hash(int x, int y, int salt)
        {
            unchecked
            {
                uint value = (uint)x * 374761393u +
                    (uint)y * 668265263u + (uint)salt * 1274126177u;
                value = (value ^ (value >> 13)) * 1274126177u;
                return (int)((value ^ (value >> 16)) & 65535u);
            }
        }
    }
}
