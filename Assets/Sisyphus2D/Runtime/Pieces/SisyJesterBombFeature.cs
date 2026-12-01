using UnityEngine;

namespace Sisyphus2D
{
    // Late-game autonomous bomb. Its fuse starts as soon as it is rented and
    // continues regardless of whether the player pins it. The last warning
    // window flashes rapidly, then the blast destroys both pinned and falling
    // pieces in range and kicks the player away.
    public sealed class SisyJesterBombFeature : SisyPieceFeature
    {
        [Min(0.1f)] public float minFuseSeconds = 5f;
        [Min(0.1f)] public float maxFuseSeconds = 12f;
        [Min(0.05f)] public float warningSeconds = 0.8f;
        [Min(0.1f)] public float explosionRadius = 3.2f;
        [Min(0f)] public float playerKnockbackSpeed = 12f;

        public float FuseRemaining { get; private set; }
        public float RolledFuseSeconds { get; private set; }

        private bool detonated;

        public override void OnRented(FallingPiece piece)
        {
            float min = Mathf.Max(0.1f, Mathf.Min(minFuseSeconds, maxFuseSeconds));
            float max = Mathf.Max(min, Mathf.Max(minFuseSeconds, maxFuseSeconds));

            RolledFuseSeconds = Random.Range(min, max);
            FuseRemaining = RolledFuseSeconds;
            detonated = false;

            SetColor(piece, new Color(0.86f, 0.16f, 0.72f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            // Intentionally do not reset or pause the fuse.
            SetColor(piece, new Color(1f, 0.24f, 0.78f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (detonated || piece == null || !piece.IsActive || dt <= 0f)
                return;

            FuseRemaining -= dt;

            float warning = Mathf.Max(0.05f, warningSeconds);
            if (FuseRemaining > 0f && FuseRemaining <= warning)
            {
                SpriteRenderer renderer = GetRenderer(piece);
                if (renderer != null)
                {
                    bool flash = Mathf.FloorToInt(FuseRemaining * 24f) % 2 == 0;
                    SisyPixelPieceArt.SetTint(renderer, flash
                        ? new Color(1f, 0.96f, 0.72f, 0.55f)
                        : new Color(1f, 0.05f, 0.48f));
                }
            }

            if (FuseRemaining > 0f)
                return;

            detonated = true;
            FuseRemaining = 0f;

            Vector2 center = piece.Hitbox != null
                ? (Vector2)piece.Hitbox.bounds.center
                : (Vector2)piece.transform.position;

            SisyExplosion.Detonate(
                center,
                explosionRadius,
                playerKnockbackSpeed,
                true);

            // Normally the explosion catches itself. Keep this fallback so a
            // temporarily disabled collider cannot leave a spent bomb alive.
            if (piece.IsActive)
                piece.RecycleNow();
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            FuseRemaining = 0f;
            RolledFuseSeconds = 0f;
            detonated = false;
        }

        private static SpriteRenderer GetRenderer(FallingPiece piece)
        {
            if (piece == null) return null;
            return piece.visual != null
                ? piece.visual
                : piece.GetComponentInChildren<SpriteRenderer>();
        }

        private static void SetColor(FallingPiece piece, Color color)
        {
            SpriteRenderer renderer = GetRenderer(piece);
            if (renderer != null)
                SisyPixelPieceArt.SetTint(renderer, color);
        }
    }
}
