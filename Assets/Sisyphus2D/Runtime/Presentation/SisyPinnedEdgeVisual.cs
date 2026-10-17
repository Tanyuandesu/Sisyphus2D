using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    // Stage 2: a restrained, actual silhouette edge for pinned artwork.
    // Unlike a duplicated/scaled SpriteRenderer, the generated pixels contain
    // ONLY transparent-space pixels outside the original PNG's alpha shape.
    // The original full-image nonuniform stretching and collider are untouched.
    public sealed class SisyPinnedEdgeVisual : MonoBehaviour
    {
        private const int Padding = 3;
        private const int EdgeThicknessPixels = 2;
        private const byte SolidAlphaThreshold = 72;

        // Warm muted orange, distinct from the baked-in functional block colors.
        // Preserve the restrained opacity difference between stone roles.
        private static readonly Color NormalEdge =
            new Color(0.94f, 0.64f, 0.36f, 0.20f);
        private static readonly Color SpecialEdge =
            new Color(0.94f, 0.64f, 0.36f, 0.15f);

        private static readonly Dictionary<Sprite, Sprite> outlineSprites =
            new Dictionary<Sprite, Sprite>();
        private static Texture2D cachedSourceTexture;
        private static Color32[] cachedSourcePixels;

        private FallingPiece owner;
        private SpriteRenderer artwork;
        private SpriteRenderer edge;
        private bool inactive;
        private float pinFlash;

        public SpriteRenderer EdgeRenderer { get { return edge; } }

        public void Configure(FallingPiece piece, SpriteRenderer baseArt)
        {
            if (piece == null || baseArt == null ||
                !SisyPixelPieceArt.IsPixelArt(baseArt.sprite))
                return;

            Sprite silhouette = GetSilhouetteBorder(baseArt.sprite);
            if (silhouette == null) return;

            owner = piece;
            artwork = baseArt;
            if (edge == null)
            {
                Transform existing = baseArt.transform.Find("Sisy Pinned Edge");
                if (existing != null)
                    edge = existing.GetComponent<SpriteRenderer>();
                if (edge == null)
                {
                    GameObject border = new GameObject("Sisy Pinned Edge");
                    border.transform.SetParent(baseArt.transform, false);
                    edge = border.AddComponent<SpriteRenderer>();
                }
            }

            // The original image's 128 PPU and the outline's identical 128 PPU
            // share a center pivot. The outline gets the same X/Y stretch by
            // inheriting the original artwork transform, even after rotation.
            edge.transform.localPosition = Vector3.zero;
            edge.transform.localRotation = Quaternion.identity;
            edge.transform.localScale = Vector3.one;
            edge.sprite = silhouette;
            edge.sharedMaterial = artwork.sharedMaterial;
            edge.sortingLayerID = artwork.sortingLayerID;
            edge.sortingOrder = artwork.sortingOrder - 1;
            edge.maskInteraction = artwork.maskInteraction;
            edge.enabled = false;
            inactive = false;
            pinFlash = 0f;
            SyncOpacity(artwork.color.a);
        }

        public void HideForRent()
        {
            inactive = false;
            SetPinFlash(0f);
            if (edge != null) edge.enabled = false;
        }

        public void ShowPinned()
        {
            if (edge == null || owner == null || artwork == null || inactive)
                return;
            edge.enabled = true;
            SyncOpacity(artwork.color.a);
        }

        // The pulse brightens ONLY the existing silhouette edge, not the
        // entire functional sprite or its collider. It expires in 0.12s.
        public void SetPinFlash(float intensity)
        {
            pinFlash = Mathf.Clamp01(intensity);
            if (edge == null) return;
            // A tiny outline-only punch. Neither parent nor artwork scales.
            edge.transform.localScale = Vector3.one * (1f + 0.025f * pinFlash);
            SyncOpacity(artwork != null ? artwork.color.a : 1f);
        }

        public void SyncOpacity(float artOpacity)
        {
            if (edge == null || owner == null) return;
            Color c = owner.Role == SisyPieceRole.Normal
                ? NormalEdge : SpecialEdge;
            c = Color.Lerp(c,
                new Color(1f, 0.94f, 0.82f, 0.42f), pinFlash);
            c.a *= Mathf.Clamp01(artOpacity);
            edge.color = c;
        }

        public void DisableForExhaustion()
        {
            inactive = true;
            SetPinFlash(0f);
            if (edge != null) edge.enabled = false;
        }

        public void HideForPool()
        {
            inactive = false;
            SetPinFlash(0f);
            if (edge != null) edge.enabled = false;
        }

        private static Sprite GetSilhouetteBorder(Sprite source)
        {
            if (source == null || source.texture == null) return null;
            Sprite cached;
            if (outlineSprites.TryGetValue(source, out cached) &&
                cached != null)
                return cached;

            Texture2D texture = source.texture;
            Color32[] pixels;
            try
            {
                if (cachedSourceTexture != texture || cachedSourcePixels == null)
                {
                    cachedSourcePixels = texture.GetPixels32();
                    cachedSourceTexture = texture;
                }
                pixels = cachedSourcePixels;
            }
            catch (UnityException)
            {
                // Older imported assets may disable Read/Write. Do not change
                // gameplay, remove the original art, or spam per-frame logs.
                Debug.LogWarning(
                    "Sisy pinned edge requires Read/Write Enabled on: " +
                    texture.name);
                return null;
            }

            Rect region = source.rect;
            int srcWidth = Mathf.RoundToInt(region.width);
            int srcHeight = Mathf.RoundToInt(region.height);
            int left = Mathf.RoundToInt(region.x);
            int bottom = Mathf.RoundToInt(region.y);
            if (srcWidth <= 0 || srcHeight <= 0) return null;

            int width = srcWidth + Padding * 2;
            int height = srcHeight + Padding * 2;
            bool[] filled = new bool[width * height];
            bool[] exterior = new bool[filled.Length];

            // Sprite atlas rectangles are indexed in bottom-left coordinates.
            // Do not crop a single pixel from the authored graphic.
            int atlasWidth = texture.width;
            for (int y = 0; y < srcHeight; y++)
                for (int x = 0; x < srcWidth; x++)
                    filled[(y + Padding) * width + x + Padding] =
                        pixels[(bottom + y) * atlasWidth + left + x].a >=
                        SolidAlphaThreshold;

            // Flood only from outside the source silhouette. Transparent holes
            // inside drawn symbols remain blank instead of getting bright
            // distracting rings around every interior detail.
            int[] queue = new int[filled.Length];
            int head = 0, tail = 0;
            exterior[0] = true;
            queue[tail++] = 0;
            while (head < tail)
            {
                int index = queue[head++];
                int x = index % width, y = index / width;
                if (x > 0) Enqueue(index - 1, filled, exterior, queue, ref tail);
                if (x + 1 < width)
                    Enqueue(index + 1, filled, exterior, queue, ref tail);
                if (y > 0) Enqueue(index - width, filled, exterior, queue, ref tail);
                if (y + 1 < height)
                    Enqueue(index + width, filled, exterior, queue, ref tail);
            }

            Color32[] output = new Color32[filled.Length];
            Color32 white = new Color32(255, 255, 255, 255);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    if (!exterior[index] || filled[index]) continue;

                    // Only two pixel layers along the *outside* alpha edge.
                    // No copy of the texture interior is ever drawn.
                    bool nearSilhouette = false;
                    for (int dy = -EdgeThicknessPixels;
                        dy <= EdgeThicknessPixels && !nearSilhouette; dy++)
                    {
                        int ny = y + dy;
                        if (ny < 0 || ny >= height) continue;
                        for (int dx = -EdgeThicknessPixels;
                            dx <= EdgeThicknessPixels; dx++)
                        {
                            int nx = x + dx;
                            if (nx < 0 || nx >= width) continue;
                            if (dx * dx + dy * dy >
                                EdgeThicknessPixels * EdgeThicknessPixels)
                                continue;
                            if (filled[ny * width + nx])
                            {
                                nearSilhouette = true;
                                break;
                            }
                        }
                    }
                    if (nearSilhouette) output[index] = white;
                }
            }

            Texture2D outline = new Texture2D(
                width, height, TextureFormat.RGBA32, false);
            outline.name = "Sisy pinned edge / " + source.name;
            outline.filterMode = FilterMode.Point;
            outline.wrapMode = TextureWrapMode.Clamp;
            outline.SetPixels32(output);
            // Tiny cached outline textures stay CPU-readable for diagnostics
            // and edit-mode alpha-only regression tests.
            outline.Apply(false, false);

            Sprite sprite = Sprite.Create(
                outline, new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f), source.pixelsPerUnit,
                0, SpriteMeshType.FullRect);
            sprite.name = "SisyPinnedEdge/" + source.name;
            outlineSprites[source] = sprite;
            return sprite;
        }

        private static void Enqueue(int index, bool[] filled,
            bool[] exterior, int[] queue, ref int tail)
        {
            if (filled[index] || exterior[index]) return;
            exterior[index] = true;
            queue[tail++] = index;
        }
    }
}
