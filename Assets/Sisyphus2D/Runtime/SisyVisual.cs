using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    // Runtime placeholder sprites for the white-box phase.
    // Production art is never overwritten: if a SpriteRenderer already has a non-procedural
    // sprite (for example a future PixelLab asset), that sprite remains authoritative.
    public static class SisyVisual
    {
        private const float PixelsPerUnit = 64f;
        private const string ProceduralPrefix = "Sisyphus procedural ";

        private static readonly Dictionary<SisyPieceShape, Sprite> pieceSprites =
            new Dictionary<SisyPieceShape, Sprite>();

        private static Sprite square;

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    Texture2D source = Texture2D.whiteTexture;
                    square = Sprite.Create(source, new Rect(0f, 0f, source.width, source.height),
                        new Vector2(0.5f, 0.5f), source.width);
                    square.name = ProceduralPrefix + "square";
                }
                return square;
            }
        }

        public static SpriteRenderer Setup(SpriteRenderer renderer, Color color, int sortingOrder)
        {
            if (renderer == null) return null;

            if (renderer.sprite == null)
            {
                renderer.sprite = Square;
                renderer.color = color;
            }

            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        public static SpriteRenderer SetupPieceShape(SpriteRenderer renderer, SisyPieceShape shape,
            Color color, int sortingOrder)
        {
            if (renderer == null) return null;

            if (renderer.sprite == null || IsProcedural(renderer.sprite))
            {
                renderer.sprite = GetPieceSprite(shape);
                renderer.color = color;
            }

            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static bool IsProcedural(Sprite sprite)
        {
            return sprite != null && sprite.name.StartsWith(ProceduralPrefix);
        }

        private static Sprite GetPieceSprite(SisyPieceShape shape)
        {
            Sprite cached;
            if (pieceSprites.TryGetValue(shape, out cached) && cached != null)
                return cached;

            int width;
            int height;
            GetPixelDimensions(shape, out width, out height);

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = ProceduralPrefix + shape.ToString().ToLowerInvariant() + " texture";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32 opaque = new Color32(255, 255, 255, 255);
            Color32 clear = new Color32(255, 255, 255, 0);
            Color32[] pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    float ny = ((y + 0.5f) / height) * 2f - 1f;
                    pixels[y * width + x] = IsInsideShape(shape, nx, ny) ? opaque : clear;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f), PixelsPerUnit);
            sprite.name = ProceduralPrefix + shape.ToString().ToLowerInvariant();
            pieceSprites[shape] = sprite;
            return sprite;
        }

        private static void GetPixelDimensions(SisyPieceShape shape, out int width, out int height)
        {
            switch (shape)
            {
                case SisyPieceShape.Rectangle:
                    width = 104;
                    height = 48;
                    return;
                case SisyPieceShape.Trapezoid:
                    width = 80;
                    height = 64;
                    return;
                case SisyPieceShape.Triangle:
                    width = 72;
                    height = 72;
                    return;
                case SisyPieceShape.Circle:
                case SisyPieceShape.Square:
                default:
                    width = 64;
                    height = 64;
                    return;
            }
        }

        private static bool IsInsideShape(SisyPieceShape shape, float nx, float ny)
        {
            switch (shape)
            {
                case SisyPieceShape.Circle:
                    return nx * nx + ny * ny <= 1f;

                case SisyPieceShape.Triangle:
                    // Apex at top, horizontal base at bottom.
                    return ny >= -1f && ny <= 1f &&
                        Mathf.Abs(nx) <= (1f - ny) * 0.5f;

                case SisyPieceShape.Trapezoid:
                    // Broad base, narrower top. The silhouette matches the PolygonCollider2D.
                    float t = (ny + 1f) * 0.5f;
                    float halfWidth = Mathf.Lerp(1f, 0.67f, t);
                    return Mathf.Abs(nx) <= halfWidth;

                case SisyPieceShape.Rectangle:
                case SisyPieceShape.Square:
                default:
                    return true;
            }
        }
    }
}
