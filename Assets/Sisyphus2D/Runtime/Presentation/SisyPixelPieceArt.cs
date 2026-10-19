using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    // Maps five Normal, two Functional, and eight Special pieces to art
    // taken from the user's own PNG package. Each complete sprite is
    // independently stretched in X/Y on a child renderer to fit the original
    // Collider2D dimensions. Does not change physics or spawning logic.
    public static class SisyPixelPieceArt
    {
        // This atlas is derived from the user's 貼圖包.zip. The 5 normal
        // stones are individually separated from their common source sheet;
        // none of the 10 individually provided PNGs is clipped to fit.
        public const string ResourcePath = "Pieces/SisyUserPieceAtlas";
        public const float PixelsPerUnit = 128f;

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

        // Complete-image regions in the replacement RGBA atlas.
        // These Rects SEPARATE PNGs from the atlas; they do not crop any
        // single block's artwork to match the collision dimensions.
        private static readonly Region[] regions =
        {
            new Region("normal_square", 4, 4, 128, 128),
            new Region("normal_rectangle", 138, 4, 208, 96),
            new Region("normal_trapezoid", 352, 4, 160, 128),
            new Region("normal_triangle", 518, 4, 144, 144),
            new Region("normal_circle", 668, 4, 128, 128),
            new Region("temporary_anchor", 802, 4, 151, 92),
            new Region("bounce", 4, 154, 173, 67),
            new Region("rotating_anchor", 183, 154, 275, 49),
            new Region("bomb_anchor", 464, 154, 138, 138),
            new Region("moving_anchor", 608, 154, 237, 59),
            new Region("phase_anchor", 4, 298, 198, 67),
            new Region("magnet_anchor", 208, 298, 148, 148),
            new Region("repulsor_anchor", 362, 298, 151, 151),
            new Region("jester_bomb", 519, 298, 154, 154),
            new Region("corrupt_anchor", 679, 298, 195, 113)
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

            // Collider shape and size stay on the physics parent.
            // Artwork uses its own child transform so stretching can be
            // non-uniform without altering the parent's Collider2D.
            if (renderer.transform == piece.transform)
            {
                Transform child = piece.transform.Find("Sisy User Artwork");
                SpriteRenderer art = child != null
                    ? child.GetComponent<SpriteRenderer>() : null;
                if (art == null)
                {
                    GameObject visualChild = new GameObject("Sisy User Artwork");
                    visualChild.transform.SetParent(piece.transform, false);
                    art = visualChild.AddComponent<SpriteRenderer>();
                }
                art.sortingLayerID = renderer.sortingLayerID;
                art.sortingOrder = renderer.sortingOrder;
                art.sharedMaterial = renderer.sharedMaterial;
                renderer.enabled = false;
                renderer = art;
                piece.visual = art;
            }

            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Simple;
            renderer.enabled = true;
            renderer.color = Color.white;
            StretchFullImageToCollider(piece.Hitbox, renderer, sprite);

            // Stage 2: attach a cached alpha-contour SpriteRenderer as a
            // child of the full-image artwork so it inherits X/Y stretch.
            // No duplicate filled sprite, modified collider or new VFX pulse.
            SisyPinnedEdgeVisual edge = piece.GetComponent<SisyPinnedEdgeVisual>();
            if (edge == null)
                edge = piece.gameObject.AddComponent<SisyPinnedEdgeVisual>();
            edge.Configure(piece, renderer);
            edge.HideForRent();

            // The fixation one-shot is configured on rent but makes its dust
            // emitter only when this particular stone gets pinned.
            SisyPiecePinFeedback feedback =
                piece.GetComponent<SisyPiecePinFeedback>();
            if (feedback == null)
                feedback = piece.gameObject.AddComponent<SisyPiecePinFeedback>();
            feedback.Configure(piece, renderer, edge);
            return true;
        }

        // The complete PNG is fitted to the exact local collider rectangle.
        // There is no center crop and the pivot stays centered. The parent
        // retains its randomized world scale and physics shape unchanged.
        public static void StretchFullImageToCollider(
            Collider2D collider, SpriteRenderer artwork, Sprite sprite)
        {
            if (collider == null || artwork == null || sprite == null)
                return;
            Vector2 center, size;
            if (!TryGetLocalColliderRect(collider, out center, out size))
                return;

            Vector2 spriteSize = sprite.bounds.size;
            if (spriteSize.x < 0.0001f || spriteSize.y < 0.0001f)
                return;

            artwork.transform.localPosition =
                new Vector3(center.x, center.y, 0f);
            artwork.transform.localRotation = Quaternion.identity;
            artwork.transform.localScale = new Vector3(
                size.x / spriteSize.x,
                size.y / spriteSize.y,
                1f);
        }

        public static bool TryGetLocalColliderRect(
            Collider2D collider, out Vector2 center, out Vector2 size)
        {
            center = Vector2.zero;
            size = Vector2.zero;
            if (collider == null) return false;

            BoxCollider2D box = collider as BoxCollider2D;
            if (box != null)
            {
                center = box.offset;
                size = box.size;
                return true;
            }

            CircleCollider2D circle = collider as CircleCollider2D;
            if (circle != null)
            {
                center = circle.offset;
                size = Vector2.one * circle.radius * 2f;
                return true;
            }

            PolygonCollider2D polygon = collider as PolygonCollider2D;
            if (polygon != null)
            {
                Vector2 low = new Vector2(float.PositiveInfinity,
                    float.PositiveInfinity);
                Vector2 high = new Vector2(float.NegativeInfinity,
                    float.NegativeInfinity);
                for (int i = 0; i < polygon.pathCount; i++)
                {
                    Vector2[] points = polygon.GetPath(i);
                    for (int j = 0; j < points.Length; j++)
                    {
                        low = Vector2.Min(low, points[j]);
                        high = Vector2.Max(high, points[j]);
                    }
                }
                if (float.IsInfinity(low.x)) return false;
                size = high - low;
                center = polygon.offset + (low + high) * 0.5f;
                return true;
            }

            return false;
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
                        "Assets/Sisyphus2D/Resources/Pieces/SisyUserPieceAtlas.png. " +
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

        // Stage 1: a restrained common temperature language. Normal stone
        // gets a slightly stronger change; the colored special artwork gets
        // a subtler one so functional symbols remain easy to recognize.
        // Channels are <= 1 because SpriteRenderer tint is multiplicative.
        public static Color StateTemperature(
            SisyPieceRole role, bool pinned)
        {
            if (role == SisyPieceRole.Normal)
                return pinned
                    ? new Color(0.93f, 0.97f, 1f, 1f)
                    : new Color(1f, 0.985f, 0.955f, 1f);

            return pinned
                ? new Color(0.955f, 0.98f, 1f, 1f)
                : new Color(1f, 0.993f, 0.975f, 1f);
        }

        public static void SetTint(SpriteRenderer renderer, Color requested)
        {
            if (renderer == null) return;
            if (!IsPixelArt(renderer.sprite))
            {
                // Preserve the former debug tint on any authored sprites
                // not controlled by this pixel-art system.
                renderer.color = requested;
                return;
            }

            // A renderer may be on the stretched artwork child rather than
            // the physics root; resolve the same owning FallingPiece.
            FallingPiece piece = renderer.GetComponentInParent<FallingPiece>(true);
            Color temperature = piece != null
                ? StateTemperature(piece.Role, piece.IsPinned)
                : Color.white;

            // Gameplay warnings and Phase's intangible state use alpha.
            // Ignore legacy prototype RGB (which would recolor the user's
            // baked green/yellow/pink designs), but preserve alpha exactly.
            temperature.a = requested.a;
            renderer.color = temperature;

            // Phase translucency, temporary-anchor warning flashes and
            // other alpha cues also attenuate the optional pinned border.
            if (piece != null)
            {
                SisyPinnedEdgeVisual edge =
                    piece.GetComponent<SisyPinnedEdgeVisual>();
                if (edge != null) edge.SyncOpacity(requested.a);
            }
        }

        public static void SetInactive(FallingPiece piece)
        {
            if (piece == null) return;
            SpriteRenderer renderer = piece.visual != null
                ? piece.visual : piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer == null || !IsPixelArt(renderer.sprite)) return;
            renderer.color = new Color(0.55f, 0.55f, 0.55f, 1f);

            // Magnet/Repulsor remain physically pinned after seven pulses,
            // but their spent stone must not advertise an active fixed edge.
            SisyPinnedEdgeVisual edge =
                piece.GetComponent<SisyPinnedEdgeVisual>();
            if (edge != null) edge.DisableForExhaustion();
        }
    }
}
