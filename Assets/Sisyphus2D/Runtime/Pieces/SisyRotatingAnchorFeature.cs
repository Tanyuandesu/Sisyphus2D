using UnityEngine;

namespace Sisyphus2D
{
    // First Special piece: once pinned it never becomes completely still.
    // Its post-pin speed is intentionally unknown until contact: every pin rolls
    // a fresh speed inside the configured range, from "snail" to "electric fan".
    public sealed class SisyRotatingAnchorFeature : SisyPieceFeature
    {
        [Min(1f)] public float minDegreesPerSecond = 18f;
        [Min(1f)] public float maxDegreesPerSecond = 130f;

        public float CurrentDegreesPerSecond { get; private set; }

        private float direction = 1f;

        public override void OnRented(FallingPiece piece)
        {
            // Keep the same visual before contact so the player cannot read the result.
            CurrentDegreesPerSecond = 0f;
            direction = piece != null && (piece.SpawnId & 1) == 0 ? -1f : 1f;
            SetColor(piece, new Color(0.96f, 0.34f, 0.28f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            float min = Mathf.Max(1f, Mathf.Min(minDegreesPerSecond, maxDegreesPerSecond));
            float max = Mathf.Max(min, Mathf.Max(minDegreesPerSecond, maxDegreesPerSecond));
            CurrentDegreesPerSecond = Random.Range(min, max);

            SetColor(piece, new Color(1f, 0.46f, 0.34f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || !piece.IsPinned || dt <= 0f)
                return;

            piece.RotatePinned(direction * CurrentDegreesPerSecond * dt);
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            CurrentDegreesPerSecond = 0f;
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
