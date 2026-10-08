using UnityEngine;

namespace Sisyphus2D
{
    // First Special piece: once pinned it never becomes completely still.
    // It keeps rotating around its own center, turning a safe platform into a timing surface.
    public sealed class SisyRotatingAnchorFeature : SisyPieceFeature
    {
        [Min(1f)] public float degreesPerSecond = 52f;

        private float direction = 1f;

        public override void OnRented(FallingPiece piece)
        {
            // Alternate direction deterministically so pooled reuse stays predictable.
            direction = piece != null && (piece.SpawnId & 1) == 0 ? -1f : 1f;
            SetColor(piece, new Color(0.96f, 0.34f, 0.28f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            SetColor(piece, new Color(1f, 0.46f, 0.34f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || !piece.IsPinned || dt <= 0f)
                return;

            piece.RotatePinned(direction * degreesPerSecond * dt);
        }

        private static void SetColor(FallingPiece piece, Color color)
        {
            if (piece == null) return;
            SpriteRenderer renderer = piece.visual != null
                ? piece.visual
                : piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
                renderer.color = color;
        }
    }
}
