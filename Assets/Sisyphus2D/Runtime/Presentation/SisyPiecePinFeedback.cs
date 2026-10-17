using UnityEngine;

namespace Sisyphus2D
{
    // Stage 3: one brief fixation accent. Brightens only the existing pinned
    // silhouette, then emits a handful of tiny pixel dust motes in world space.
    // No gameplay/physics side effects, animation on the original artwork, or
    // allocations on repeat pin/pool cycles after initial particle setup.
    public sealed class SisyPiecePinFeedback : MonoBehaviour
    {
        public const float FlashDuration = 0.12f;
        public const int DustMoteCount = 12;
        private const int MotesPerSide = DustMoteCount / 4;

        private static Texture2D dustTexture;
        private static Material dustMaterial;

        private FallingPiece owner;
        private SpriteRenderer artwork;
        private SisyPinnedEdgeVisual pinnedEdge;
        private ParticleSystem dust;
        private float remaining;

        public float FlashRemaining { get { return remaining; } }
        public bool IsFlashing { get { return remaining > 0f; } }
        public ParticleSystem DustSystem { get { return dust; } }
        public int LastDustCount { get; private set; }

        public void Configure(FallingPiece piece, SpriteRenderer baseArtwork,
            SisyPinnedEdgeVisual edge)
        {
            owner = piece;
            artwork = baseArtwork;
            pinnedEdge = edge;
            ResetForRent();
        }

        public void TriggerOnPin()
        {
            if (owner == null || !owner.IsActive || !owner.IsPinned ||
                pinnedEdge == null || pinnedEdge.EdgeRenderer == null)
                return;

            remaining = FlashDuration;
            pinnedEdge.SetPinFlash(1f);
            EmitDustOnce();
        }

        private void LateUpdate()
        {
            Advance(Time.deltaTime);
        }

        // Can also be stepped deterministically by Unity PlayMode tests.
        public void Advance(float dt)
        {
            if (remaining <= 0f || pinnedEdge == null) return;
            remaining = Mathf.Max(0f, remaining - Mathf.Max(0f, dt));
            pinnedEdge.SetPinFlash(remaining / FlashDuration);
        }

        public void ResetForRent()
        {
            remaining = 0f;
            LastDustCount = 0;
            if (pinnedEdge != null) pinnedEdge.SetPinFlash(0f);
            if (dust != null)
                dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void ResetForPool()
        {
            ResetForRent();
        }

        private void OnDisable()
        {
            // Root pooled objects deactivate immediately; no trailing glow
            // may survive or flash at the next spawn point.
            ResetForPool();
        }

        private void EmitDustOnce()
        {
            if (owner == null || owner.Hitbox == null) return;
            EnsureDustSystem();
            if (dust == null) return;

            Bounds bounds = owner.Hitbox.bounds;
            if (bounds.size.x <= 0f || bounds.size.y <= 0f) return;

            for (int i = 0; i < DustMoteCount; i++)
            {
                // Three motes per side, evenly spread around all four
                // edges rather than rising only from underneath the block.
                // Project bounding-box samples onto the actual collider:
                // circles, trapezoids and rotated pieces also puff from
                // their real surface rather than floating at empty corners.
                Vector2 sample = PerimeterSample(bounds, i);
                Vector2 surface = owner.Hitbox.ClosestPoint(sample);
                Vector2 outward = sample - (Vector2)bounds.center;
                if (outward.sqrMagnitude < 0.0001f)
                    outward = Vector2.up;
                outward.Normalize();

                // A slight gap keeps motes visible beside the stone without
                // making them look like constant glowing corner markers.
                Vector2 origin = surface + outward * 0.018f;
                float speed = 0.22f + (i % MotesPerSide) * 0.045f;
                Vector2 drift = outward * speed + Vector2.up * 0.025f;
                var param = new ParticleSystem.EmitParams
                {
                    position = new Vector3(
                        origin.x, origin.y, owner.transform.position.z),
                    velocity = new Vector3(drift.x, drift.y, 0f),
                    startColor = new Color(0.88f, 0.83f, 0.76f, 0.40f),
                    startLifetime = 0.22f + (i % 3) * 0.025f,
                    startSize = 0.026f + (i % 3) * 0.007f
                };
                dust.Emit(param, 1);
            }
            LastDustCount = DustMoteCount;
        }

        // Pure distribution helper used by the PlayMode perimeter tests.
        // The sample is intentionally just beyond the bounds so that
        // Collider2D.ClosestPoint finds the actual outer silhouette.
        public static Vector2 PerimeterSample(Bounds bounds, int index)
        {
            int side = (index % DustMoteCount) / MotesPerSide;
            // Small deterministic asymmetry avoids a rigid three-point grid.
            // No calls to UnityEngine.Random (gameplay RNG stays untouched).
            float t = ((index % MotesPerSide) + 0.5f) / MotesPerSide;
            t += (((index * 7) % 5) - 2) * 0.028f;
            t = Mathf.Clamp(t, 0.08f, 0.92f);
            const float outwardOffset = 0.06f;
            switch (side)
            {
                case 0: // upper edge, left to right
                    return new Vector2(
                        Mathf.Lerp(bounds.min.x, bounds.max.x, t),
                        bounds.max.y + outwardOffset);
                case 1: // right edge, bottom to top
                    return new Vector2(
                        bounds.max.x + outwardOffset,
                        Mathf.Lerp(bounds.min.y, bounds.max.y, t));
                case 2: // lower edge, right to left
                    return new Vector2(
                        Mathf.Lerp(bounds.max.x, bounds.min.x, t),
                        bounds.min.y - outwardOffset);
                default: // left edge, top to bottom
                    return new Vector2(
                        bounds.min.x - outwardOffset,
                        Mathf.Lerp(bounds.max.y, bounds.min.y, t));
            }
        }

        private void EnsureDustSystem()
        {
            if (dust != null) return;
            if (owner == null || artwork == null) return;

            GameObject holder = new GameObject("Sisy Pin Dust");
            holder.SetActive(false);
            holder.transform.SetParent(owner.transform, false);
            dust = holder.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = dust.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.32f;
            main.maxParticles = 16;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startLifetime = 0.28f;
            main.startSpeed = 0f;
            main.startSize = 0.035f;
            main.gravityModifier = 0.08f;

            ParticleSystem.EmissionModule emission = dust.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = dust.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule overLife =
                dust.colorOverLifetime;
            overLife.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            overLife.color = new ParticleSystem.MinMaxGradient(fade);

            ParticleSystemRenderer renderer =
                holder.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingLayerID = artwork.sortingLayerID;
            renderer.sortingOrder = artwork.sortingOrder + 1;
            if (GetDustMaterial() != null)
                renderer.sharedMaterial = dustMaterial;

            holder.SetActive(true);
        }

        private static Material GetDustMaterial()
        {
            if (dustMaterial != null) return dustMaterial;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) return null;

            if (dustTexture == null)
            {
                dustTexture = new Texture2D(
                    2, 2, TextureFormat.RGBA32, false);
                dustTexture.name = "Sisy pin dust pixel";
                dustTexture.filterMode = FilterMode.Point;
                dustTexture.wrapMode = TextureWrapMode.Clamp;
                dustTexture.SetPixels(new[]
                {
                    Color.white, Color.white,
                    Color.white, Color.white
                });
                dustTexture.Apply(false, true);
            }

            dustMaterial = new Material(shader);
            dustMaterial.name = "Sisy pin pixel dust";
            if (dustMaterial.HasProperty("_MainTex"))
                dustMaterial.SetTexture("_MainTex", dustTexture);
            if (dustMaterial.HasProperty("_BaseMap"))
                dustMaterial.SetTexture("_BaseMap", dustTexture);
            return dustMaterial;
        }
    }
}
