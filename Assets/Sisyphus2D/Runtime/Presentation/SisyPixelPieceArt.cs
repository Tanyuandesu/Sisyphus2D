using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    // Maps all five Normal shapes plus both Functional and eight Special
    // roles to the correct pixel-art silhouette. One compact atlas is shipped
    // under Resources/Pieces/SisyPieceAtlas.png at 64 pixels per world unit.
    // Does not change any physics, shape, collider or piece spawning logic.
    public static class SisyPixelPieceArt
    {
        public const string ResourcePath = "Pieces/SisyPieceAtlas";
        public const float PixelsPerUnit = 64f;

        private struct Region
        {
            public readonly string id;
            public readonly int left, top, width, height;

            public Region(string id, int left, int top, int width, int height)
            {
                this.id = id;
                this.left = left;
                this.top = top;
                this.width = width;
                this.height = height;
            }
        }

        // Top-left atlas coordinates; script converts to Unity bottom-left
        // Sprite.Create rectangles. Explicit sizes avoid any 1x1 squeezing.
        private static readonly Region[] regions =
        {
            new Region("normal_square", 0, 0, 64, 64),
            new Region("normal_rectangle", 66, 0, 104, 48),
            new Region("normal_trapezoid", 172, 0, 80, 64),
            new Region("normal_triangle", 254, 0, 72, 72),
            new Region("normal_circle", 328, 0, 64, 64),
            new Region("temporary_anchor", 0, 74, 76, 46),
            new Region("bounce", 78, 74, 86, 33),
            new Region("rotating_anchor", 166, 74, 138, 24),
            new Region("bomb_anchor", 306, 74, 69, 69),
            new Region("moving_anchor", 377, 74, 118, 29),
            new Region("phase_anchor", 0, 145, 99, 33),
            new Region("magnet_anchor", 101, 145, 74, 74),
            new Region("repulsor_anchor", 177, 145, 76, 76),
            new Region("jester_bomb", 255, 145, 77, 77),
            new Region("corrupt_anchor", 334, 145, 97, 56)
        };

        private static readonly Dictionary<string, Sprite> cache =
            new Dictionary<string, Sprite>();
        private static Texture2D atlas;
        private static bool atlasAttempted;

        public static string IdentityOf(FallingPiece piece)
        {
            if (piece == null) return null;

            // Feature identity, not a reused rectangle/square shape, chooses
            // the art. Prefab overrides with these components work too.
            if (piece.GetComponent<SisyTemporaryAnchorFeature>() != null)
                return "temporary_anchor";
            if (piece.GetComponent<SisyBounceFeature>() != null)
                return "bounce";
            if (piece.GetComponent<SisyRotatingAnchorFeature>() != null)
                return "rotating_anchor";
            if (piece.GetComponent<SisyBombAnchorFeature>() != null)
                return "bomb_anchor";
            if (piece.GetComponent<SisyMovingAnchorFeature>() != null)
                return "moving_anchor";
            if (piece.GetComponent<SisyPhaseAnchorFeature>() != null)
                return "phase_anchor";
            if (piece.GetComponent<SisyMagnetAnchorFeature>() != null)
                return "magnet_anchor";
            if (piece.GetComponent<SisyRepulsorAnchorFeature>() != null)
                return "repulsor_anchor";
            if (piece.GetComponent<SisyJesterBombFeature>() != null)
                return "jester_bomb";
            if (piece.GetComponent<SisyCorruptAnchorFeature>() != null)
                return "corrupt_anchor";

            // Unknown non-normal piece types should keep existing sprites
            // until they receive intentionally authored artwork.
            if (piece.Role != SisyPieceRole.Normal)
                return null;

            switch (piece.Shape)
            {
                case SisyPieceShape.Rectangle: return "normal_rectangle";
                case SisyPieceShape.Trapezoid: return "normal_trapezoid";
                case SisyPieceShape.Triangle: return "normal_triangle";
                case SisyPieceShape.Circle: return "normal_circle";
                default: return "normal_square";
            }
        }

        public static bool IsPixelArt(Sprite sprite)
        {
            return sprite != null &&
                sprite.name.StartsWith("SisyPixel/", StringComparison.Ordinal);
        }

        private static bool IsReplaceable(Sprite sprite)
        {
            return sprite == null || IsPixelArt(sprite) ||
                sprite.name.StartsWith("Sisyphus procedural ",
                    StringComparison.Ordinal);
        }

        public static bool TryApply(FallingPiece piece)
        {
            if (piece == null) return false;
            SpriteRenderer renderer = piece.visual != null
                ? piece.visual : piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer == null || !IsReplaceable(renderer.sprite))
                return false;

            string key = IdentityOf(piece);
            if (string.IsNullOrEmpty(key)) return false;
            Sprite sprite = GetSprite(key);
            if (sprite == null) return false;

            renderer.sprite = sprite;
            renderer.color = Color.white;
            return true;
        }

        public static Sprite GetSprite(string key)
        {
            Sprite sprite;
            if (cache.TryGetValue(key, out sprite) && sprite != null)
                return sprite;

            if (!atlasAttempted)
            {
                atlasAttempted = true;
                atlas = Resources.Load<Texture2D>(ResourcePath);
                if (atlas == null)
                {
                    Sprite single = Resources.Load<Sprite>(ResourcePath);
                    if (single != null) atlas = single.texture;
                }
                if (atlas != null)
                {
                    atlas.filterMode = FilterMode.Point;
                    atlas.wrapMode = TextureWrapMode.Clamp;
                }
                else
                {
                    Debug.LogWarning(
                        "Sisyphus pixel tileset is missing: " +
                        "Assets/Sisyphus2D/Resources/Pieces/SisyPieceAtlas.png. " +
                        "Keeping procedural placeholders.");
                }
            }
            if (atlas == null) return null;

            for (int i = 0; i < regions.Length; i++)
            {
                Region r = regions[i];
                if (r.id != key) continue;
                Rect rect = new Rect(r.left,
                    atlas.height - r.top - r.height, r.width, r.height);
                if (rect.y < 0f || rect.xMax > atlas.width)
                    return null;

                sprite = Sprite.Create(atlas, rect,
                    new Vector2(0.5f, 0.5f),
                    PixelsPerUnit, 0, SpriteMeshType.FullRect);
                sprite.name = "SisyPixel/" + r.id;
                cache[key] = sprite;
                return sprite;
            }
            return null;
        }

        public static void SetTint(SpriteRenderer renderer, Color requested)
        {
            if (renderer == null) return;
            if (!IsPixelArt(renderer.sprite))
            {
                renderer.color = requested;
                return;
            }

            // Preserve authored green/yellow/pink glyphs rather than
            // multiplying the entire atlas art by prototype debug colors.
            // Opacity is still honored for phase blocks / fading.
            renderer.color = new Color(1f, 1f, 1f, requested.a);
        }

        public static void SetInactive(FallingPiece piece)
        {
            if (piece == null) return;
            SpriteRenderer renderer = piece.visual != null
                ? piece.visual : piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer == null || !IsPixelArt(renderer.sprite)) return;
            renderer.color = new Color(0.55f, 0.55f, 0.55f, 1f);
        }
    }
}
