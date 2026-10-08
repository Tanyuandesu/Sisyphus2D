using UnityEngine;

namespace Sisyphus2D
{
    // Runtime white-box sources keep already-generated scenes playable while v0.6
    // functional pieces are still prototypes. Authored prefab arrays take priority.
    public static class SisyFunctionalPieceFactory
    {
        public static FallingPiece CreateTemporaryAnchorTemplate(Transform parent, SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Functional_TemporaryAnchor");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 6;

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.18f, 0.72f);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.7f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyTemporaryAnchorFeature feature = root.AddComponent<SisyTemporaryAnchorFeature>();
            feature.pinnedLifetimeSeconds = config != null
                ? config.temporaryAnchorLifetimeSeconds
                : 5f;
            feature.warningSeconds = config != null
                ? config.temporaryAnchorWarningSeconds
                : 2f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Rectangle;
            piece.role = SisyPieceRole.Functional;
            piece.visual = renderer;

            return piece;
        }
        public static FallingPiece CreateBounceTemplate(Transform parent, SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Functional_Bounce");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 6;

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.35f, 0.52f);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.7f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyBounceFeature feature = root.AddComponent<SisyBounceFeature>();
            feature.launchSpeed = config != null
                ? config.bouncePieceLaunchSpeed
                : 14.5f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Rectangle;
            piece.role = SisyPieceRole.Functional;
            piece.visual = renderer;

            return piece;
        }

    }
}
