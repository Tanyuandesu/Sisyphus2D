using UnityEngine;

namespace Sisyphus2D
{
    // First functional piece: behaves like a normal pinned platform, but only temporarily.
    // The countdown starts when the player pins it. The final warning reuses FallingPiece's
    // existing blink/recycle path so pooling and anchor-capacity eviction remain consistent.
    public sealed class SisyTemporaryAnchorFeature : SisyPieceFeature
    {
        [Min(0.5f)] public float pinnedLifetimeSeconds = 5f;
        [Min(0.1f)] public float warningSeconds = 2f;

        private FallingPiece owner;
        private float remaining;
        private bool countdownActive;
        private bool warningStarted;

        public override void OnRented(FallingPiece piece)
        {
            owner = piece;
            remaining = 0f;
            countdownActive = false;
            warningStarted = false;
            SetColor(piece, new Color(0.35f, 0.78f, 1f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            owner = piece;
            remaining = Mathf.Max(0.5f, pinnedLifetimeSeconds);
            countdownActive = true;
            warningStarted = false;
            SetColor(piece, new Color(0.48f, 0.92f, 1f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (!countdownActive || piece == null || !piece.IsActive || !piece.IsPinned)
                return;

            remaining = Mathf.Max(0f, remaining - Mathf.Max(0f, dt));

            float warning = Mathf.Clamp(warningSeconds, 0.1f, pinnedLifetimeSeconds);
            if (!warningStarted && remaining <= warning)
            {
                warningStarted = true;
                piece.BeginWarning(Mathf.Max(0.02f, remaining));
            }
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            owner = null;
            remaining = 0f;
            countdownActive = false;
            warningStarted = false;
        }

        private static void SetColor(FallingPiece piece, Color color)
        {
            if (piece == null) return;
            SpriteRenderer renderer = piece.visual != null
                ? piece.visual
                : piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
                SisyPixelPieceArt.SetTint(renderer, color);
        }
    }
}
