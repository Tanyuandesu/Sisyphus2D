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
        public const int DustMoteCount = 5;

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

            float y = bounds.min.y +
                Mathf.Min(0.07f, bounds.size.y * 0.18f);
            for (int i = 0; i < DustMoteCount; i++)
            {
                // Reproducible short lateral drift. This neither consumes
                // gameplay Random state nor follows the pinned platform.
                float t = (i + 0.5f) / DustMoteCount;
                float dx = (t - 0.5f) * 0.66f;
                var param = new ParticleSystem.EmitParams
                {
                    position = new Vector3(
                        Mathf.Lerp(bounds.min.x, bounds.max.x, t),
                        y, owner.transform.position.z),
                    velocity = new Vector3(dx, 0.20f +
                        (i % 2) * 0.08f, 0f),
                    startColor = new Color(0.88f, 0.83f, 0.76f, 0.40f),
                    startLifetime = 0.22f + (i % 3) * 0.025f,
                    startSize = 0.026f + (i % 3) * 0.007f
                };
                dust.Emit(param, 1);
            }
            LastDustCount = DustMoteCount;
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
            main.maxParticles = 8;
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
