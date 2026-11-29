using UnityEngine;

namespace Sisyphus2D
{
    // Special piece that becomes a horizontally moving platform after Pin.
    // Speed and initial direction are rolled only at contact, so the player
    // cannot know in advance how aggressively it will move.
    public sealed class SisyMovingAnchorFeature : SisyPieceFeature
    {
        [Min(0.05f)] public float minSpeed = 0.75f;
        [Min(0.05f)] public float maxSpeed = 2.8f;
        [Min(0.1f)] public float travelDistance = 2.6f;

        public float CurrentSpeed { get; private set; }
        public int CurrentDirection { get; private set; }

        private float originX;

        public override void OnRented(FallingPiece piece)
        {
            CurrentSpeed = 0f;
            CurrentDirection = 0;
            originX = piece != null ? piece.transform.position.x : 0f;
            SetColor(piece, new Color(0.30f, 0.80f, 1f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            if (piece == null) return;

            float min = Mathf.Max(0.05f, Mathf.Min(minSpeed, maxSpeed));
            float max = Mathf.Max(min, Mathf.Max(minSpeed, maxSpeed));

            CurrentSpeed = Random.Range(min, max);
            CurrentDirection = Random.value < 0.5f ? -1 : 1;
            originX = piece.GetComponent<Rigidbody2D>().position.x;

            piece.SetPinnedKinematicVelocity(
                new Vector2(CurrentDirection * CurrentSpeed, 0f));

            SetColor(piece, new Color(0.20f, 0.96f, 1f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || !piece.IsPinned ||
                CurrentDirection == 0 || CurrentSpeed <= 0f)
                return;

            float range = Mathf.Max(0.1f, travelDistance);
            // Rigidbody2D.position is authoritative; interpolated transforms
            // may still show the previous frame after a physics pose change.
            float x = piece.GetComponent<Rigidbody2D>().position.x;

            if (CurrentDirection > 0 && x >= originX + range)
            {
                CurrentDirection = -1;
                piece.SetPinnedPositionX(originX + range);
            }
            else if (CurrentDirection < 0 && x <= originX - range)
            {
                CurrentDirection = 1;
                piece.SetPinnedPositionX(originX - range);
            }

            piece.SetPinnedKinematicVelocity(
                new Vector2(CurrentDirection * CurrentSpeed, 0f));
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            CurrentSpeed = 0f;
            CurrentDirection = 0;
            originX = 0f;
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
