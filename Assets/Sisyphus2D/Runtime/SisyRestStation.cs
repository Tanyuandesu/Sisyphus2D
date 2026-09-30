using UnityEngine;

namespace Sisyphus2D
{
    // Single-use rest station lifecycle:
    // visit -> rest -> leave -> retire countdown -> lose support -> fade visuals.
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
        public float fadeSeconds = 2f;

        [Tooltip("Collider that supports the player. Disabled when retirement countdown completes.")]
        public Collider2D supportCollider;

        [Tooltip("All renderers under this root fade together. Future NPC visuals should be parented under this root.")]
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
            }

            if (RetirementCountdownStarted && !IsRetired)
            {
                RetirementSecondsRemaining = Mathf.Max(0f, RetirementSecondsRemaining - Time.deltaTime);
                if (RetirementSecondsRemaining <= 0f)
                    Retire();
            }

            if (IsRetired)
                TickFade();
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

        private void Retire()
        {
            IsRetired = true;
            RetirementCountdownStarted = false;
            RetirementSecondsRemaining = 0f;
            fadeElapsed = 0f;

            // From this frame onward, the player can fall straight through the old station.
            if (supportCollider != null)
                supportCollider.enabled = false;

            CacheFadeRenderers();
        }

        private void TickFade()
        {
            if (fadeRenderers == null || fadeRenderers.Length == 0) return;

            fadeElapsed += Time.deltaTime;
            float duration = Mathf.Max(0.01f, fadeSeconds);
            float alpha = 1f - Mathf.Clamp01(fadeElapsed / duration);

            for (int i = 0; i < fadeRenderers.Length; i++)
            {
                SpriteRenderer renderer = fadeRenderers[i];
                if (renderer == null) continue;

                Color baseColor = i < originalColors.Length ? originalColors[i] : renderer.color;
                baseColor.a *= alpha;
                renderer.color = baseColor;
            }
        }

        private void CacheFadeRenderers()
        {
            Transform root = fadeRoot != null ? fadeRoot : transform.root;
            if (root == null) return;

            fadeRenderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            originalColors = new Color[fadeRenderers.Length];

            for (int i = 0; i < fadeRenderers.Length; i++)
                originalColors[i] = fadeRenderers[i] != null ? fadeRenderers[i].color : Color.white;
        }
    }
}
