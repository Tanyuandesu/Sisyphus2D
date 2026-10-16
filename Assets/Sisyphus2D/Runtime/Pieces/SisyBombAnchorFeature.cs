using UnityEngine;

namespace Sisyphus2D
{
    // Contact-triggered Special bomb. Falling is harmless; Pin starts a fixed fuse.
    // When it detonates, nearby pinned construction pieces are recycled and the player
    // is kicked away. There is deliberately no health damage in the current game loop.
    public sealed class SisyBombAnchorFeature : SisyPieceFeature
    {
        [Min(0.1f)] public float fuseSeconds = 3f;
        [Min(0.05f)] public float warningSeconds = 1f;
        [Min(0.1f)] public float explosionRadius = 2.8f;
        [Min(0f)] public float playerKnockbackSpeed = 11f;

        public float FuseRemaining { get; private set; }
        public bool FuseStarted { get; private set; }

        private bool detonated;

        public override void OnRented(FallingPiece piece)
        {
            FuseRemaining = 0f;
            FuseStarted = false;
            detonated = false;
            SetColor(piece, new Color(0.80f, 0.18f, 0.12f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            FuseStarted = true;
            FuseRemaining = Mathf.Max(0.1f, fuseSeconds);
            detonated = false;
            SetColor(piece, new Color(1f, 0.42f, 0.10f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (detonated || !FuseStarted || piece == null ||
                !piece.IsActive || !piece.IsPinned || dt <= 0f)
                return;

            FuseRemaining -= dt;

            float warning = Mathf.Clamp(warningSeconds, 0.05f, fuseSeconds);
            if (FuseRemaining <= warning && FuseRemaining > 0f)
            {
                SpriteRenderer renderer = GetRenderer(piece);
                if (renderer != null)
                {
                    bool flash = Mathf.FloorToInt(FuseRemaining * 18f) % 2 == 0;
                    SisyPixelPieceArt.SetTint(renderer, flash
                        ? new Color(1f, 0.96f, 0.62f, 0.55f)
                        : new Color(1f, 0.18f, 0.08f));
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
                false);
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            FuseRemaining = 0f;
            FuseStarted = false;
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
