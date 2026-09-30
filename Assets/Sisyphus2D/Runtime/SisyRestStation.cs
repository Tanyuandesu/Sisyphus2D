using UnityEngine;

namespace Sisyphus2D
{
    // Single-use rest station lifecycle:
    // visit -> rest -> leave -> 15s countdown -> flash -> half transparent
    // -> remove physical support -> fade station/NPC visuals away.
    public sealed class SisyRestStation : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;

        [Header("Geometry")]
        public float stationHeightWorld;
        public float resumeHeightWorld = 2.5f;
        public float retireDistanceWorld = 5f;

        [Header("Retirement")]
        public float retireDelaySeconds = 15f;
        public float blinkSeconds = 2f;
        public float halfTransparentSeconds = 1f;
        public float fadeSeconds = 2f;

        [Tooltip("Primary player-support collider. Kept as a direct reference for debugging.")]
        public Collider2D supportCollider;

        [Tooltip("Primary one-way effector. Disabled together with the support collider.")]
        public PlatformEffector2D supportEffector;

        [Tooltip("All non-trigger colliders under this root are disabled when the station loses support.")]
        public Transform supportRoot;

        [Tooltip("All renderers under this root fade together. Future NPC visuals should live under this root.")]
        public Transform fadeRoot;

        public bool HasBeenVisited { get; private set; }
        public bool IsActiveRest { get; private set; }
        public bool RetirementCountdownStarted { get; private set; }
        public bool IsRetired { get; private set; }
        public float RetirementSecondsRemaining { get; private set; }

        private float fadeElapsed;
        private SpriteRenderer[] fadeRenderers;
        private Color[] originalColors;

        void Awake()
        {
            CacheFadeRenderers();
        }

        void Update()
        {
            if (session == null || player == null) return;

            if (IsActiveRest && player.transform.position.y >= stationHeightWorld + resumeHeightWorld)
            {
                IsActiveRest = false;
                session.EndRest();
            }

            if (HasBeenVisited && !RetirementCountdownStarted && !IsRetired &&
                player.transform.position.y >= stationHeightWorld + retireDistanceWorld)
            {
                RetirementCountdownStarted = true;
                RetirementSecondsRemaining = Mathf.Max(0f, retireDelaySeconds);
                CacheFadeRenderers();
                SetVisualAlpha(1f);
            }

            if (RetirementCountdownStarted && !IsRetired)
            {
                RetirementSecondsRemaining =
                    Mathf.Max(0f, RetirementSecondsRemaining - Time.deltaTime);

                TickPreCollapseWarning();

                if (RetirementSecondsRemaining <= 0f)
                    CollapseSupport();
            }

            if (IsRetired)
                TickPostCollapseFade();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (HasBeenVisited || session == null || player == null) return;

            SisyPlayer enteringPlayer = other.GetComponent<SisyPlayer>();
            if (enteringPlayer == null || enteringPlayer != player) return;

            HasBeenVisited = true;
            IsActiveRest = true;
            session.BeginRest();
        }

        private void TickPreCollapseWarning()
        {
            float halfPhase = Mathf.Max(0f, halfTransparentSeconds);
            float blinkPhase = Mathf.Max(0f, blinkSeconds);
            float warningWindow = halfPhase + blinkPhase;

            if (RetirementSecondsRemaining > warningWindow)
            {
                SetVisualAlpha(1f);
                return;
            }

            if (RetirementSecondsRemaining > halfPhase)
            {
                // Flash between full and strongly dimmed during the warning phase.
                float blinkClock = (blinkPhase - (RetirementSecondsRemaining - halfPhase)) * 7f;
                bool bright = Mathf.FloorToInt(blinkClock) % 2 == 0;
                SetVisualAlpha(bright ? 1f : 0.28f);
                return;
            }

            // Final warning: stop flashing and remain visibly half-transparent
            // while the collider is still fully active.
            if (RetirementSecondsRemaining > 0f)
                SetVisualAlpha(0.5f);
        }

        private void CollapseSupport()
        {
            RetirementCountdownStarted = false;
            RetirementSecondsRemaining = 0f;
            IsRetired = true;
            fadeElapsed = 0f;

            // Remove the actual landing surface first. Dynamic pieces and the player now fall
            // naturally; pinned pieces remain static by design.
            DisableSupportPhysics();

            // Hold the station at half transparency on the collapse frame, then fade to zero.
            SetVisualAlpha(0.5f);
        }

        private void DisableSupportPhysics()
        {
            Transform root = supportRoot != null
                ? supportRoot
                : supportCollider != null ? supportCollider.transform : null;

            if (root != null)
            {
                Collider2D[] colliders = root.GetComponentsInChildren<Collider2D>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    Collider2D collider = colliders[i];
                    if (collider != null && !collider.isTrigger)
                        collider.enabled = false;
                }

                PlatformEffector2D[] effectors = root.GetComponentsInChildren<PlatformEffector2D>(true);
                for (int i = 0; i < effectors.Length; i++)
                {
                    if (effectors[i] != null)
                        effectors[i].enabled = false;
                }
            }

            // Explicit fallbacks ensure an older generated scene also loses support.
            if (supportCollider != null)
                supportCollider.enabled = false;

            if (supportEffector != null)
                supportEffector.enabled = false;

            Physics2D.SyncTransforms();
        }

        private void TickPostCollapseFade()
        {
            if (fadeRenderers == null || fadeRenderers.Length == 0) return;

            fadeElapsed += Time.deltaTime;
            float duration = Mathf.Max(0.01f, fadeSeconds);
            float t = Mathf.Clamp01(fadeElapsed / duration);
            SetVisualAlpha(Mathf.Lerp(0.5f, 0f, t));
        }

        private void SetVisualAlpha(float multiplier)
        {
            if (fadeRenderers == null || fadeRenderers.Length == 0)
                CacheFadeRenderers();

            if (fadeRenderers == null) return;

            float alphaMultiplier = Mathf.Clamp01(multiplier);

            for (int i = 0; i < fadeRenderers.Length; i++)
            {
                SpriteRenderer renderer = fadeRenderers[i];
                if (renderer == null) continue;

                Color baseColor = i < originalColors.Length ? originalColors[i] : renderer.color;
                baseColor.a *= alphaMultiplier;
                renderer.color = baseColor;
            }
        }

        private void CacheFadeRenderers()
        {
            Transform root = fadeRoot != null ? fadeRoot : transform.parent;
            if (root == null) root = transform;

            fadeRenderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            originalColors = new Color[fadeRenderers.Length];

            for (int i = 0; i < fadeRenderers.Length; i++)
                originalColors[i] = fadeRenderers[i] != null
                    ? new Color(fadeRenderers[i].color.r, fadeRenderers[i].color.g,
                        fadeRenderers[i].color.b, 1f)
                    : Color.white;
        }
    }
}
