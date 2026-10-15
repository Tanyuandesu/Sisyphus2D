using UnityEngine;

namespace Sisyphus2D
{
    // Continuous attraction toward a pinned green anchor. In both game modes
    // it draws falling pieces into clusters and also tugs on the player.
    // Existing pinned architecture, rest floors and terrain stay anchored.
    public sealed class SisyMagnetAnchorFeature : SisyPieceFeature
    {
        // The 3-8m limits are shared by both modes. The active radius is
        // rolled at pin time; the airborne ring is only a moving preview.
        [Min(0.1f)] public float minRadius = 3f;
        [Min(0.1f)] public float maxRadius = 8f;
        [Min(0.1f)] public float radius = 8f;
        [Min(0.1f)] public float acceleration = 22f;
        [Range(0f, 2f)] public float playerForceMultiplier = 0.75f;

        private readonly Collider2D[] hits = new Collider2D[128];
        private SisyPlayer player;
        private SisyRadialFieldVisuals visuals;

        public override void OnRented(FallingPiece piece)
        {
            player = null;
            radius = Mathf.Max(0.1f, maxRadius);
            visuals = piece != null
                ? piece.GetComponent<SisyRadialFieldVisuals>() : null;
            if (piece != null && visuals == null)
                visuals = piece.gameObject.AddComponent<SisyRadialFieldVisuals>();
            if (visuals != null) visuals.Preview(
                piece, minRadius, maxRadius, true);
            SetColor(piece, new Color(0.34f, 0.92f, 0.42f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            SetColor(piece, new Color(0.42f, 1f, 0.48f));
            if (piece == null) return;

            // Random at contact, not at spawn: the visual preview cannot
            // predict or disclose the actual field radius.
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
            visuals.Show(piece, radius, true);
        }

        // Multiplier is intentionally substantial at the rim so nearby falling
        // blocks bend visibly instead of leaving the field almost unaffected.
        public static float Attenuation(float distance, float radius)
        {
            return Mathf.Lerp(0.45f, 1f,
                1f - Mathf.Clamp01(distance / Mathf.Max(0.1f, radius)));
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || dt <= 0f)
                return;

            if (visuals != null) visuals.Tick(piece, dt);
            if (!piece.IsPinned) return;

            float fieldRadius = Mathf.Max(0.1f, radius);
            float fieldAcceleration = Mathf.Max(0.1f, acceleration);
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

                Vector2 toward = center - targetCenter;
                float distance = toward.magnitude;
                if (distance <= 0.001f || distance > fieldRadius)
                    continue;

                float strength = fieldAcceleration *
                    Attenuation(distance, fieldRadius);
                target.ApplyFallingVelocityDelta(
                    toward / distance * strength * dt);
            }

            if (player != null && player.isActiveAndEnabled &&
                player.Hitbox != null)
            {
                Vector2 toward = center -
                    (Vector2)player.Hitbox.bounds.center;
                float distance = toward.magnitude;
                if (distance > 0.001f && distance <= fieldRadius)
                {
                    float strength = fieldAcceleration *
                        Mathf.Max(0f, playerForceMultiplier) *
                        Attenuation(distance, fieldRadius);
                    player.ApplyMagneticFieldVelocity(
                        toward / distance * strength * dt);
                }
            }
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            if (visuals != null) visuals.Hide();
            player = null;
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
