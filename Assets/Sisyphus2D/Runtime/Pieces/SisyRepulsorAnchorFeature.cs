using UnityEngine;

namespace Sisyphus2D
{
    // Special piece that emits periodic radial pulses after it is pinned.
    // Pulses affect falling pieces only. Player, ground, rest stations and
    // already pinned construction are deliberately untouched.
    public sealed class SisyRepulsorAnchorFeature : SisyPieceFeature
    {
        [Min(0.1f)] public float radius = 5f;
        [Min(0.1f)] public float pulseIntervalSeconds = 1.2f;
        [Min(0.1f)] public float impulse = 4.5f;

        public float PulseRemaining { get; private set; }

        private readonly Collider2D[] hits = new Collider2D[48];
        private float flashRemaining;

        public override void OnRented(FallingPiece piece)
        {
            PulseRemaining = 0f;
            flashRemaining = 0f;
            SetColor(piece, new Color(0.98f, 0.86f, 0.20f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            PulseRemaining = Mathf.Max(0.1f, pulseIntervalSeconds);
            flashRemaining = 0f;
            SetColor(piece, new Color(1f, 0.92f, 0.28f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || !piece.IsPinned || dt <= 0f)
                return;

            if (flashRemaining > 0f)
            {
                flashRemaining = Mathf.Max(0f, flashRemaining - dt);
                if (flashRemaining <= 0f)
                    SetColor(piece, new Color(1f, 0.92f, 0.28f));
            }

            PulseRemaining -= dt;
            if (PulseRemaining > 0f)
                return;

            float interval = Mathf.Max(0.1f, pulseIntervalSeconds);
            while (PulseRemaining <= 0f)
                PulseRemaining += interval;

            EmitPulse(piece);
            flashRemaining = 0.12f;
            SetColor(piece, new Color(1f, 1f, 0.78f));
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            PulseRemaining = 0f;
            flashRemaining = 0f;
        }

        private void EmitPulse(FallingPiece piece)
        {
            float safeRadius = Mathf.Max(0.1f, radius);
            float safeImpulse = Mathf.Max(0.1f, impulse);
            Vector2 center = piece.Hitbox != null
                ? (Vector2)piece.Hitbox.bounds.center
                : (Vector2)piece.transform.position;

            ContactFilter2D filter = new ContactFilter2D().NoFilter();
            filter.useTriggers = false;

            int count = Physics2D.OverlapCircle(center, safeRadius, filter, hits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = hits[i];
                hits[i] = null;
                if (hit == null) continue;

                FallingPiece target = hit.GetComponent<FallingPiece>();
                if (target == null || target == piece ||
                    !target.IsActive || target.IsPinned)
                    continue;

                Vector2 targetCenter = target.Hitbox != null
                    ? (Vector2)target.Hitbox.bounds.center
                    : (Vector2)target.transform.position;

                Vector2 away = targetCenter - center;
                float distance = away.magnitude;
                if (distance <= 0.001f || distance > safeRadius)
                    continue;

                float falloff = 1f - Mathf.Clamp01(distance / safeRadius);
                float strength = safeImpulse * Mathf.Lerp(0.45f, 1f, falloff);
                target.ApplyFallingVelocityDelta(away / distance * strength);
            }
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
