using UnityEngine;

namespace Sisyphus2D
{
    // Late-game structure attacker. Once pinned, it periodically infects the
    // nearest pinned construction piece. The victim rotates for a limited time
    // and then freezes at its new angle, permanently deforming the route.
    public sealed class SisyCorruptAnchorFeature : SisyPieceFeature
    {
        [Min(0.1f)] public float radius = 4.5f;
        [Min(0.1f)] public float pulseIntervalSeconds = 2.5f;
        [Min(0.1f)] public float corruptionDurationSeconds = 4f;
        [Min(1f)] public float corruptionDegreesPerSecond = 75f;

        public float PulseRemaining { get; private set; }
        public int LastPulseCorruptedCount { get; private set; }

        private readonly Collider2D[] hits = new Collider2D[48];

        public override void OnRented(FallingPiece piece)
        {
            PulseRemaining = 0f;
            LastPulseCorruptedCount = 0;
            SetColor(piece, new Color(0.48f, 0.10f, 0.62f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            PulseRemaining = Mathf.Max(0.1f, pulseIntervalSeconds);
            LastPulseCorruptedCount = 0;
            SetColor(piece, new Color(0.68f, 0.18f, 0.82f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || !piece.IsPinned || dt <= 0f)
                return;

            PulseRemaining -= dt;

            if (PulseRemaining > 0f)
            {
                if (PulseRemaining <= 0.35f)
                {
                    bool flash = Mathf.FloorToInt(PulseRemaining * 18f) % 2 == 0;
                    SetColor(piece, flash
                        ? new Color(0.82f, 1f, 0.28f, 0.55f)
                        : new Color(0.68f, 0.18f, 0.82f));
                }
                return;
            }

            float interval = Mathf.Max(0.1f, pulseIntervalSeconds);
            while (PulseRemaining <= 0f)
                PulseRemaining += interval;

            LastPulseCorruptedCount = CorruptNearestPinned(piece);
            SetColor(piece, LastPulseCorruptedCount > 0
                ? new Color(0.92f, 1f, 0.34f)
                : new Color(0.68f, 0.18f, 0.82f));
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            PulseRemaining = 0f;
            LastPulseCorruptedCount = 0;
        }

        private int CorruptNearestPinned(FallingPiece source)
        {
            float safeRadius = Mathf.Max(0.1f, radius);
            Vector2 center = source.Hitbox != null
                ? (Vector2)source.Hitbox.bounds.center
                : (Vector2)source.transform.position;

            ContactFilter2D filter = new ContactFilter2D().NoFilter();
            filter.useTriggers = false;

            int count = Physics2D.OverlapCircle(center, safeRadius, filter, hits);

            FallingPiece best = null;
            float bestSqr = float.PositiveInfinity;

            for (int i = 0; i < count; i++)
            {
                Collider2D hit = hits[i];
                hits[i] = null;
                if (hit == null) continue;

                FallingPiece target = hit.GetComponent<FallingPiece>();
                if (target == null || target == source ||
                    !target.IsActive || !target.IsPinned || target.IsCorrupted)
                    continue;

                Vector2 targetCenter = target.Hitbox != null
                    ? (Vector2)target.Hitbox.bounds.center
                    : (Vector2)target.transform.position;

                float sqr = (targetCenter - center).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = target;
                }
            }

            if (best == null)
                return 0;

            return best.ApplyTemporaryCorruption(
                corruptionDurationSeconds,
                corruptionDegreesPerSecond)
                ? 1
                : 0;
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
