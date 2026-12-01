using UnityEngine;

namespace Sisyphus2D
{
    // Repeating outward pulses clear falling pieces and knock the player away.
    // A continuous, weaker radial drift also slowly moves nearby pinned
    // blocks, without unpinning them. World terrain and rest floors are not
    // movable. Settings are identical in Test and Challenge modes.
    public sealed class SisyRepulsorAnchorFeature : SisyPieceFeature
    {
        // No field graphics or active radius before pinning.
        // The effective radius is rolled and frozen at contact.
        [Min(0.1f)] public float minRadius = 3f;
        [Min(0.1f)] public float maxRadius = 8f;
        [Min(0.1f)] public float radius = 8f;
        [Min(0.1f)] public float pulseIntervalSeconds = 1.2f;
        [Min(0.1f)] public float impulse = 9.625f;
        [Range(0f, 2f)] public float playerImpulseMultiplier = 0.8f;
        [Min(0f)] public float pinnedPushSpeed = 1.386f;
        [Min(1)] public int maxPulses = 7;

        public float PulseRemaining { get; private set; }
        public int PulsesFired { get; private set; }
        public bool IsExhausted { get; private set; }

        private readonly Collider2D[] hits = new Collider2D[128];
        private float flashRemaining;
        private SisyPlayer player;
        private SisyRadialFieldVisuals visuals;

        public override void OnRented(FallingPiece piece)
        {
            PulseRemaining = 0f;
            PulsesFired = 0;
            IsExhausted = false;
            flashRemaining = 0f;
            player = null;
            radius = 0f;
            visuals = piece != null
                ? piece.GetComponent<SisyRadialFieldVisuals>() : null;
            // On pool reuse old visual objects must stay hidden until Pin.
            if (visuals != null) visuals.Hide();
            SetColor(piece, new Color(0.98f, 0.86f, 0.20f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            PulseRemaining = Mathf.Max(0.1f, pulseIntervalSeconds);
            PulsesFired = 0;
            IsExhausted = false;
            flashRemaining = 0f;
            SetColor(piece, new Color(1f, 0.92f, 0.28f));
            if (piece == null) return;

            float low = Mathf.Max(0.1f, Mathf.Min(minRadius, maxRadius));
            float high = Mathf.Max(low, Mathf.Max(minRadius, maxRadius));
            radius = Random.Range(low, high);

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
            if (piece == null || !piece.IsActive || !piece.IsPinned ||
                IsExhausted || dt <= 0f)
                return;

            if (visuals != null) visuals.Tick(piece, dt);

            // Unlike falling-piece impulses, pinned blocks move steadily each
            // frame, not in discrete jumps when the pulse timer expires.
            PushPinnedPieces(piece, dt);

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

            // Seventh pulse still affects loose blocks and the player.
            // After that, even the continuous pinned-block drift stops.
            PulsesFired++;
            EmitPulse(piece);
            if (PulsesFired >= Mathf.Max(1, maxPulses))
            {
                Exhaust(piece);
                return;
            }

            flashRemaining = 0.12f;
            SetColor(piece, new Color(1f, 1f, 0.78f, 0.68f));
            if (visuals != null)
            {
                visuals.Pulse();
                visuals.Tick(piece, 0f);
            }
        }

        private void Exhaust(FallingPiece piece)
        {
            IsExhausted = true;
            PulseRemaining = 0f;
            flashRemaining = 0f;
            radius = 0f;
            player = null;
            if (visuals != null) visuals.Hide();
            // Preserve the pinned block, but show it has no active field.
            SetColor(piece, new Color(0.56f, 0.52f, 0.34f));
            SisyPixelPieceArt.SetInactive(piece);
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            PulseRemaining = 0f;
            PulsesFired = 0;
            IsExhausted = false;
            flashRemaining = 0f;
            radius = 0f;
            player = null;
            if (visuals != null) visuals.Hide();
        }

        private void PushPinnedPieces(FallingPiece source, float dt)
        {
            float speed = Mathf.Max(0f, pinnedPushSpeed);
            if (dt <= 0f || speed <= 0f)
                return;

            float fieldRadius = Mathf.Max(0.1f, radius);
            Vector2 center = source.Hitbox != null
                ? (Vector2)source.Hitbox.bounds.center
                : (Vector2)source.transform.position;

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
                if (target == null || target == source ||
                    !target.IsActive || !target.IsPinned)
                    continue;

                Vector2 targetCenter = target.Hitbox != null
                    ? (Vector2)target.Hitbox.bounds.center
                    : (Vector2)target.transform.position;
                Vector2 away = targetCenter - center;
                float distance = away.magnitude;
                if (distance <= 0.001f || distance > fieldRadius)
                    continue;

                float step = Mathf.Min(0.25f,
                    speed * Attenuation(distance, fieldRadius) * dt);
                target.DisplacePinned(away / distance * step);
            }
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
            if (renderer != null) SisyPixelPieceArt.SetTint(renderer, color);
        }
    }
}
