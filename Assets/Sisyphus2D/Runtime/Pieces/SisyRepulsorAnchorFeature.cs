using UnityEngine;

namespace Sisyphus2D
{
    // Repeating outward pulse clears nearby falling pieces and knocks the
    // player away. Pinned structures, ground and stations stay unaffected.
    // Settings and mechanics are identical in Test and Challenge modes.
    public sealed class SisyRepulsorAnchorFeature : SisyPieceFeature
    {
        [Min(0.1f)] public float radius = 8.5f;
        [Min(0.1f)] public float pulseIntervalSeconds = 0.9f;
        [Min(0.1f)] public float impulse = 12.5f;
        [Range(0f, 2f)] public float playerImpulseMultiplier = 0.8f;

        public float PulseRemaining { get; private set; }

        private readonly Collider2D[] hits = new Collider2D[128];
        private float flashRemaining;
        private SisyPlayer player;
        private SisyRadialFieldVisuals visuals;

        public override void OnRented(FallingPiece piece)
        {
            PulseRemaining = 0f;
            flashRemaining = 0f;
            player = null;
            visuals = piece != null
                ? piece.GetComponent<SisyRadialFieldVisuals>() : null;
            if (visuals != null) visuals.Hide();
            SetColor(piece, new Color(0.98f, 0.86f, 0.20f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            PulseRemaining = Mathf.Max(0.1f, pulseIntervalSeconds);
            flashRemaining = 0f;
            SetColor(piece, new Color(1f, 0.92f, 0.28f));
            if (piece == null) return;

            SisySpawner spawner = piece.GetComponentInParent<SisySpawner>();
            player = spawner != null
                ? spawner.player
                : Object.FindFirstObjectByType<SisyPlayer>();

            visuals = piece.GetComponent<SisyRadialFieldVisuals>();
            if (visuals == null)
                visuals = piece.gameObject.AddComponent<SisyRadialFieldVisuals>();
            visuals.Show(piece, radius, false);
        }

        public static float Attenuation(float distance, float radius)
        {
            return Mathf.Lerp(0.50f, 1f,
                1f - Mathf.Clamp01(distance / Mathf.Max(0.1f, radius)));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || !piece.IsPinned || dt <= 0f)
                return;

            if (visuals != null) visuals.Tick(piece, dt);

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
            if (visuals != null)
            {
                visuals.Pulse();
                visuals.Tick(piece, 0f);
            }
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            PulseRemaining = 0f;
            flashRemaining = 0f;
            player = null;
            if (visuals != null) visuals.Hide();
        }

        private void EmitPulse(FallingPiece piece)
        {
            float fieldRadius = Mathf.Max(0.1f, radius);
            float fieldImpulse = Mathf.Max(0.1f, impulse);
            Vector2 center = piece.Hitbox != null
                ? (Vector2)piece.Hitbox.bounds.center
                : (Vector2)piece.transform.position;

            ContactFilter2D filter = new ContactFilter2D().NoFilter();
            filter.useTriggers = false;

            int count = Physics2D.OverlapCircle(
                center, fieldRadius, filter, hits);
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
                if (distance <= 0.001f || distance > fieldRadius)
                    continue;

                float strength = fieldImpulse *
                    Attenuation(distance, fieldRadius);
                target.ApplyFallingVelocityDelta(
                    away / distance * strength);
            }

            if (player != null && player.isActiveAndEnabled &&
                player.Hitbox != null)
            {
                Vector2 away =
                    (Vector2)player.Hitbox.bounds.center - center;
                float distance = away.magnitude;
                if (distance > 0.001f && distance <= fieldRadius)
                {
                    float strength = fieldImpulse *
                        Mathf.Max(0f, playerImpulseMultiplier) *
                        Attenuation(distance, fieldRadius);
                    player.ApplyRepulsorPulse(away / distance * strength);
                }
            }
        }

        private static void SetColor(FallingPiece piece, Color color)
        {
            if (piece == null) return;
            SpriteRenderer renderer = piece.visual != null
                ? piece.visual : piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null) renderer.color = color;
        }
    }
}
