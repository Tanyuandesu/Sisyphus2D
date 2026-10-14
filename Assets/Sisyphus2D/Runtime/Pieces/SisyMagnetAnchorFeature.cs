using UnityEngine;

namespace Sisyphus2D
{
    // Special piece that bends the local piece rain after it is pinned.
    // It affects falling pieces only: player, ground, rest stations and already
    // pinned construction are deliberately untouched.
    public sealed class SisyMagnetAnchorFeature : SisyPieceFeature
    {
        [Min(0.1f)] public float radius = 5f;
        [Min(0.1f)] public float acceleration = 7f;

        private readonly Collider2D[] hits = new Collider2D[48];

        public override void OnRented(FallingPiece piece)
        {
            SetColor(piece, new Color(0.34f, 0.92f, 0.42f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            SetColor(piece, new Color(0.42f, 1f, 0.48f));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || !piece.IsPinned || dt <= 0f)
                return;

            float safeRadius = Mathf.Max(0.1f, radius);
            float safeAcceleration = Mathf.Max(0.1f, acceleration);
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

                Vector2 offset = center - targetCenter;
                float distance = offset.magnitude;
                if (distance <= 0.001f || distance > safeRadius)
                    continue;

                float falloff = 1f - Mathf.Clamp01(distance / safeRadius);
                // Keep a useful pull near the edge instead of making the outer
                // half of the field visually irrelevant.
                float strength = safeAcceleration * Mathf.Lerp(0.35f, 1f, falloff);
                target.ApplyFallingVelocityDelta(offset / distance * strength * dt);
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
