using UnityEngine;

namespace Sisyphus2D
{
    // Gameplay ground marker. Only the initial named Ground receives terrain art.
    public sealed class SisyGround : MonoBehaviour
    {
        private Texture2D terrainTexture;
        private Sprite terrainSprite;

        void Awake()
        {
            if (gameObject.name != "Ground")
                return;

            var original = GetComponent<SpriteRenderer>();
            var collider = GetComponent<BoxCollider2D>();
            if (original == null || collider == null || collider.isTrigger)
                return;

            // Sample in world-sized pixels, not in the stretched 1x1 root space.
            int width = Mathf.Clamp(Mathf.RoundToInt(
                Mathf.Abs(transform.lossyScale.x * collider.size.x) * 64f), 16, 4096);
            int height = Mathf.Clamp(Mathf.RoundToInt(
                Mathf.Abs(transform.lossyScale.y * collider.size.y) * 64f), 16, 256);

            terrainTexture = BuildTerrain(width, height);
            terrainSprite = Sprite.Create(terrainTexture,
                new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f),
                64f, 0, SpriteMeshType.FullRect);
            terrainSprite.name = "Night desert ground";

            var art = new GameObject("Night desert ground art");
            art.transform.SetParent(transform, false);
            art.transform.localPosition = collider.offset;
            art.transform.localScale = new Vector3(
                collider.size.x * 64f / width,
                collider.size.y * 64f / height, 1f);

            var renderer = art.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = original.sharedMaterial;
            renderer.sortingLayerID = original.sortingLayerID;
            renderer.sortingOrder = original.sortingOrder;
            renderer.sprite = terrainSprite;
            renderer.color = Color.white;
            original.enabled = false;
        }

        private static Texture2D BuildTerrain(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "Night desert terrain texture";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];

            // Muted blue-grey sandstone; slightly lighter moonlit surface.
            for (int y = 0; y < height; y++)
            {
                int depth = height - 1 - y;
                for (int x = 0; x < width; x++)
                {
                    float broad = Noise(x / 19, y / 9, 11) * 2f - 1f;
                    float small = Noise(x / 4, y / 3, 29) * 2f - 1f;
                    float grain = Noise(x, y, 47) * 2f - 1f;
                    float light = broad * 5f + small * 3f + grain * 1.5f;
                    float surface = Mathf.Clamp01(1f - depth / 8f);
                    int r = Mathf.RoundToInt(39 + light + surface * 17);
                    int g = Mathf.RoundToInt(46 + light + surface * 15);
                    int b = Mathf.RoundToInt(62 + light + surface * 17);
                    pixels[y * width + x] = new Color32((byte)r, (byte)g, (byte)b, 255);
                }
            }

            // Short, irregular fissures and sparse small stones. No gameplay RNG.
            for (int cell = 0; cell * 37 < width; cell++)
            {
                int x = cell * 37 + 5 + (int)(Noise(cell, 0, 71) * 24);
                int y = 5 + (int)(Noise(cell, 1, 71) * Mathf.Max(1, height - 12));
                int length = 5 + (int)(Noise(cell, 2, 71) * 12);
                for (int i = 0; i < length; i++)
                {
                    Shade(pixels, width, height, x + i, y, -8);
                    if (i % 3 == 0)
                        y += Noise(cell, i, 83) > 0.5f ? 1 : -1;
                }
                int px = cell * 37 + 2 + (int)(Noise(cell, 3, 71) * 28);
                int py = 3 + (int)(Noise(cell, 4, 71) * Mathf.Max(1, height - 8));
                Shade(pixels, width, height, px, py, 9);
                Shade(pixels, width, height, px + 1, py, 7);
                Shade(pixels, width, height, px + 1, py - 1, -6);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void Shade(Color32[] pixels, int width, int height, int x, int y, int amount)
        {
            if (x < 0 || x >= width || y < 0 || y >= height)
                return;
            int index = y * width + x;
            Color32 c = pixels[index];
            pixels[index] = new Color32(
                (byte)Mathf.Clamp(c.r + amount, 0, 255),
                (byte)Mathf.Clamp(c.g + amount, 0, 255),
                (byte)Mathf.Clamp(c.b + amount, 0, 255), 255);
        }

        private static float Noise(int x, int y, int salt)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)salt * 1274126177u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 65535u) / 65535f;
            }
        }

        void OnDestroy()
        {
            if (terrainSprite != null) Destroy(terrainSprite);
            if (terrainTexture != null) Destroy(terrainTexture);
        }
    }
}
