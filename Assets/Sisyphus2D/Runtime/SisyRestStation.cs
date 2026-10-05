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

        public bool HasBeenVisited { get; private set; }
        public bool HasConfirmedLanding { get; private set; }
        public bool HasDepartureJumped { get; private set; }
        public bool IsActiveRest { get; private set; }
        public bool RetirementCountdownStarted { get; private set; }
        public bool IsRetired { get; private set; }
        public float RetirementSecondsRemaining { get; private set; }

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
            EnsurePrototypeNpc();

            if (player != null)
                previousPlayerCenterY = player.transform.position.y;
        }

        void FixedUpdate()
        {
            if (player == null || supportCollider == null)
                return;

            float currentCenterY = player.transform.position.y;

            if (!restFloorSnapUsed && !HasBeenVisited && !HasConfirmedLanding &&
                !IsRetired && supportCollider.enabled)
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
                    player.SnapToRestFloor(this, floorTopY);
                    currentCenterY = player.transform.position.y;
                }
            }

            previousPlayerCenterY = currentCenterY;
        }

        void Update()
        {
            if (session == null || player == null) return;

            if (HasBeenVisited && !RetirementCountdownStarted && !IsRetired &&
                player.transform.position.y >= stationHeightWorld + retireDistanceWorld)
            {
                // Reaching the leave threshold ends REST and starts station retirement.
                if (IsActiveRest)
                {
                    IsActiveRest = false;
                    session.EndRest();
                }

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
        }

        private void EnsurePrototypeNpc()
        {
            if (GetComponentInChildren<SisyNpc>(true) != null || session == null || player == null)
                return;

            GameObject npcObject = new GameObject("NPC 01  /  prototype ability provider");
            npcObject.transform.SetParent(transform, false);
            npcObject.transform.localPosition = new Vector3(-4.5f, 0.90f, 0f);
            npcObject.transform.localScale = new Vector3(0.72f, 1.15f, 1f);

            SpriteRenderer npcRenderer = npcObject.AddComponent<SpriteRenderer>();
            SisyVisual.Setup(npcRenderer, new Color(0.78f, 0.46f, 0.92f), 12);

            SisyNpc npc = npcObject.AddComponent<SisyNpc>();
            npc.session = session;
            npc.player = player;
            npc.npcId = "rest_01_wanderer";
            npc.displayName = "Wanderer";
            npc.oneShot = true;
            npc.requireResting = true;
            npc.interactionRadius = 3f;
            npc.offers = new[]
            {
                CreateUpgradeOffer("rest01_slope_grip", SisyAbilityType.SlopeGrip),
                CreateUpgradeOffer("rest01_jump_power", SisyAbilityType.JumpPower),
                CreateUpgradeOffer("rest01_air_control", SisyAbilityType.AirControl),
                CreateUpgradeOffer("rest01_anchor_capacity", SisyAbilityType.AnchorCapacity),
                CreateUpgradeOffer("rest01_fast_fall", SisyAbilityType.FastFall)
            };

            // Include the runtime-created placeholder in later retirement fading.
            CacheFadeRenderers();
        }

        private void PositionNpcNearPlayer()
        {
            if (player == null || session == null || session.config == null)
                return;

            SisyNpc npc = GetComponentInChildren<SisyNpc>(true);
            if (npc == null)
                return;

            float localPlayerX = player.transform.position.x - transform.position.x;
            float towardCenter = localPlayerX >= 0f ? -1f : 1f;
            float desiredX = localPlayerX + towardCenter * 1.5f;
            float halfWidth = Mathf.Max(1f, session.config.worldWidth * 0.5f - 1f);

            Vector3 local = npc.transform.localPosition;
            local.x = Mathf.Clamp(desiredX, -halfWidth, halfWidth);
            local.y = 0.95f;
            local.z = 0f;
            npc.transform.localPosition = local;
        }

        private static SisyGameplayEffect CreateUpgradeOffer(string id, SisyAbilityType ability)
        {
            return new SisyGameplayEffect
            {
                id = id,
                operation = SisyGameplayEffectOperation.UpgradeAbility,
                ability = ability,
                value = 1
            };
        }

        public void ConfirmPlayerLanded(SisyPlayer standingPlayer)
        {
            if (HasBeenVisited || session == null || player == null) return;
            if (standingPlayer == null || standingPlayer != player) return;

            EnsurePrototypeNpc();
            PositionNpcNearPlayer();

            HasConfirmedLanding = true;
            HasBeenVisited = true;
            HasDepartureJumped = false;
            IsActiveRest = true;

            // Arrival itself is the rest trigger: stop spawning immediately.
            session.BeginRest();
        }

        public void ConfirmFirstJumpAfterLanding(SisyPlayer jumpingPlayer)
        {
            if (!HasBeenVisited || !HasConfirmedLanding || HasDepartureJumped ||
                session == null || player == null)
                return;

            if (jumpingPlayer == null || jumpingPlayer != player) return;

            HasDepartureJumped = true;
            HasConfirmedLanding = false;

            // The first deliberate jump after arrival resumes normal piece spawning.
            // REST/NPC availability remains active until the player reaches +7m.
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
            RetirementCountdownStarted = false;
            RetirementSecondsRemaining = 0f;
            IsRetired = true;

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
