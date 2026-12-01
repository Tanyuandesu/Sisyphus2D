using System;
using UnityEngine;

namespace Sisyphus2D
{
    // Single-use rest station lifecycle:
    // snap/land -> pause piece spawning -> first fresh jump resumes spawning
    // -> climb 7m above station -> retirement countdown
    // -> countdown ends -> platform/NPC stay at 30% alpha and platform support disappears.
    public sealed class SisyRestStation : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;

        [Header("Identity")]
        [Min(1)] public int stationIndex = 1;

        [Header("Geometry")]
        public float stationHeightWorld;
        public float retireDistanceWorld = 7f;

        [Header("Retirement")]
        public float retireDelaySeconds = 15f;
        public float blinkSeconds = 2f;
        public float halfTransparentSeconds = 1f;

        [Tooltip("Primary player-support collider. Kept as a direct reference for debugging.")]
        public Collider2D supportCollider;

        [Tooltip("Primary one-way effector. Disabled together with the support collider.")]
        public PlatformEffector2D supportEffector;

        [Tooltip("All non-trigger colliders under this root are disabled when the station loses support.")]
        public Transform supportRoot;

        [Tooltip("All renderers under this root become half transparent together. Future NPC visuals should live under this root.")]
        public Transform fadeRoot;

        private readonly SisyRestLifecycle lifecycle = new SisyRestLifecycle();
        public bool HasBeenVisited { get { return lifecycle.HasVisited; } }
        public bool HasConfirmedLanding { get { return lifecycle.Phase == SisyRestPhase.Resting; } }
        public bool HasDepartureJumped { get; private set; }
        public bool IsActiveRest { get { return lifecycle.IsResting; } }
        public bool RetirementCountdownStarted { get { return lifecycle.Phase == SisyRestPhase.Retiring; } }
        public bool IsRetired { get { return lifecycle.Phase == SisyRestPhase.Retired; } }
        public float RetirementSecondsRemaining { get { return lifecycle.SecondsRemaining; } }
        public event Action Landed;
        private SisyPlayer subscribedPlayer;
        private bool playerOnFloor;
        public float PlatformBottom { get { return supportCollider != null ? supportCollider.bounds.min.y : transform.position.y - 0.325f; } }

        private SpriteRenderer[] fadeRenderers;
        private Color[] originalColors;
        private float previousPlayerCenterY;
        private bool restFloorSnapUsed;

        void Awake()
        {
            CacheFadeRenderers();
        }

        void Start()
        {
            // Compatibility fallback for already-generated scenes.
            // The SceneBuilder creates this NPC too, but older committed scenes may not contain it yet.
            var npcHost = GetComponent<SisyRestNpc>();
            if (npcHost == null) npcHost = gameObject.AddComponent<SisyRestNpc>();
            npcHost.Initialize(this);
            SubscribePlayer();
            if (session != null && session.config != null)
            {
                var config = session.config;
                retireDistanceWorld = config.restRetireDistanceMeters * config.unitsPerMeter;
                retireDelaySeconds = config.restRetireDelaySeconds;
                blinkSeconds = config.restBlinkSeconds;
                halfTransparentSeconds = config.restHalfTransparentSeconds;
            }

            if (player != null)
                previousPlayerCenterY = player.transform.position.y;
        }

        void FixedUpdate()
        {
            if (player == null || supportCollider == null)
                return;

            float currentCenterY = player.transform.position.y;

            if (!restFloorSnapUsed && !HasBeenVisited && !HasConfirmedLanding &&
                !IsRetired && supportCollider.enabled && !player.RestSnapBypassActive)
            {
                float floorTopY = supportCollider.bounds.max.y;
                Bounds floorBounds = supportCollider.bounds;
                bool insideHorizontalFloor =
                    player.transform.position.x >= floorBounds.min.x &&
                    player.transform.position.x <= floorBounds.max.x;

                bool crossedFloorUpward =
                    previousPlayerCenterY < floorTopY &&
                    currentCenterY >= floorTopY &&
                    player.VerticalSpeed > 0f;

                if (insideHorizontalFloor && crossedFloorUpward)
                {
                    restFloorSnapUsed = true;
                    player.SnapToFloor(floorTopY);
                    ConfirmPlayerLanded(player);
                    currentCenterY = player.transform.position.y;
                }
            }

            // Falling off without a jump must also release the rain pause.
            if (HasConfirmedLanding && player.Hitbox.bounds.max.y < PlatformBottom - 0.05f)
            {
                lifecycle.Depart();
                playerOnFloor = false;
                player.ClearLandingJumpGate();
                session.ResumeRainDuringRest();
            }
            previousPlayerCenterY = currentCenterY;
        }

        void OnEnable() { SubscribePlayer(); }

        void OnDisable()
        {
            if (subscribedPlayer != null) subscribedPlayer.Jumped -= OnPlayerJumped;
            subscribedPlayer = null;
            if (playerOnFloor && player != null) player.ClearLandingJumpGate();
            playerOnFloor = false;
        }

        private void SubscribePlayer()
        {
            if (subscribedPlayer == player) return;
            if (subscribedPlayer != null) subscribedPlayer.Jumped -= OnPlayerJumped;
            subscribedPlayer = player;
            if (subscribedPlayer != null) subscribedPlayer.Jumped += OnPlayerJumped;
        }

        void Update()
        {
            if (session == null || player == null || !session.IsPlaying) return;
            // Geometry comes from the actual station, not a second baked height.
            float height = supportCollider != null ? supportCollider.bounds.center.y : transform.position.y;
            if (IsActiveRest && player.transform.position.y >= height + retireDistanceWorld)
            {
                lifecycle.BeginRetirement(retireDelaySeconds);
                session.EndRest();
                CacheFadeRenderers();
                SetVisualAlpha(1f);
            }

            if (RetirementCountdownStarted)
            {
                bool collapsed = lifecycle.Tick(Time.deltaTime);
                TickPreCollapseWarning();
                if (collapsed) CollapseSupport();
            }
        }

        public void ConfirmPlayerLanded(SisyPlayer standingPlayer)
        {
            if (session == null || standingPlayer == null || standingPlayer != player || IsRetired || !IsStandingOnTop(standingPlayer))
                return;
            if ((lifecycle.Phase == SisyRestPhase.Unvisited || HasConfirmedLanding) && !playerOnFloor)
            {
                playerOnFloor = true;
                player.RequireFreshJumpAfterLanding();
            }
            if (!lifecycle.Land()) return;
            session.BeginRest();
            Landed?.Invoke();
        }

        private bool IsStandingOnTop(SisyPlayer target)
        {
            if (supportCollider == null || !supportCollider.enabled || target.Hitbox == null) return false;
            Bounds floor = supportCollider.bounds;
            Bounds actor = target.Hitbox.bounds;
            float overlap = Mathf.Min(actor.max.x, floor.max.x) - Mathf.Max(actor.min.x, floor.min.x);
            float feetAboveTop = actor.min.y - floor.max.y;
            return overlap > 0.02f && feetAboveTop >= -0.05f && feetAboveTop <= 0.08f &&
                target.VerticalSpeed <= 0.5f;
        }

        public bool NeedsRainBelow(SisyPlayer target)
        {
            return target != null && target.Hitbox != null && supportCollider != null &&
                supportCollider.enabled && !IsRetired &&
                target.Hitbox.bounds.min.y < supportCollider.bounds.max.y - 0.05f;
        }

        public void ConfirmPlayerLeftFloor(SisyPlayer leavingPlayer)
        {
            if (leavingPlayer != player || !playerOnFloor) return;
            playerOnFloor = false;
            player.ClearLandingJumpGate();
        }

        private void OnPlayerJumped()
        {
            if (!playerOnFloor || !lifecycle.Depart()) return;
            playerOnFloor = false;
            HasDepartureJumped = true;
            session.ResumeRainDuringRest();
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
                float blinkClock = (blinkPhase - (RetirementSecondsRemaining - halfPhase)) * 7f;
                bool bright = Mathf.FloorToInt(blinkClock) % 2 == 0;
                SetVisualAlpha(bright ? 1f : 0.28f);
                return;
            }

            if (RetirementSecondsRemaining > 0f)
                SetVisualAlpha(0.5f);
        }

        private void CollapseSupport()
        {
            // Keep the retired platform and NPC permanently visible at 30% alpha.
            SetVisualAlpha(0.3f);

            // Remove only physical support. Dynamic pieces and the player now fall naturally.
            DisableSupportPhysics();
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

            if (supportCollider != null)
                supportCollider.enabled = false;

            if (supportEffector != null)
                supportEffector.enabled = false;

            Physics2D.SyncTransforms();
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

        public void RefreshFadeRenderers() { CacheFadeRenderers(); }

        private void CacheFadeRenderers()
        {
            Transform root = fadeRoot != null ? fadeRoot : transform;
            if (root == null) return;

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
