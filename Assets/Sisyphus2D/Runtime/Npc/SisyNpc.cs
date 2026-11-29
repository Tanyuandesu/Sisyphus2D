using UnityEngine;

namespace Sisyphus2D
{
    // Thin NPC interaction shell. It only exposes offers and proximity.
    // All actual player changes still go through SisyGameplayEffect -> SisyGameSession.
    public sealed class SisyNpc : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;
        public SisyNpcDefinition definition;

        [Header("Identity")]
        public string npcId = "npc";
        public string displayName = "Wanderer";

        [Header("Interaction")]
        public bool oneShot = true;
        [Min(0.5f)] public float interactionRadius = 3f;
        public bool requireResting = true;

        [Header("Gameplay effect offers")]
        public SisyGameplayEffect[] offers;

        public bool IsConsumed { get; private set; }
        // Legacy serialized fields above remain valid for hand-authored NPCs.
        public string NpcId { get { return definition != null ? definition.npcId : npcId; } }
        public string DisplayName { get { return definition != null ? definition.displayName : displayName; } }
        private SisyGameplayEffect[] cachedBaseOffers;
        private SisyGameplayEffect[] cachedChallengeOffers;

        public SisyGameplayEffect[] Offers
        {
            get
            {
                SisyGameplayEffect[] baseOffers =
                    definition != null ? definition.offers : offers;

                if (session == null || !session.IsChallenge ||
                    baseOffers == null || baseOffers.Length == 0)
                    return baseOffers;

                if (cachedChallengeOffers == null ||
                    !ReferenceEquals(cachedBaseOffers, baseOffers))
                {
                    cachedBaseOffers = baseOffers;
                    bool alreadyPresent = false;
                    for (int i = 0; i < baseOffers.Length; i++)
                        if (baseOffers[i] != null &&
                            baseOffers[i].ability == SisyAbilityType.BreakCooldown)
                            alreadyPresent = true;

                    if (alreadyPresent)
                    {
                        cachedChallengeOffers = baseOffers;
                    }
                    else
                    {
                        cachedChallengeOffers =
                            new SisyGameplayEffect[baseOffers.Length + 1];
                        System.Array.Copy(baseOffers, cachedChallengeOffers, baseOffers.Length);
                        cachedChallengeOffers[baseOffers.Length] = new SisyGameplayEffect
                        {
                            id = "challenge_c_cooldown",
                            ability = SisyAbilityType.BreakCooldown,
                            operation = SisyGameplayEffectOperation.UpgradeAbility,
                            value = 1
                        };
                    }
                }

                return cachedChallengeOffers;
            }
        }
        private bool OneShot { get { return definition != null ? definition.oneShot : oneShot; } }
        private bool RequireResting { get { return definition != null ? definition.requireResting : requireResting; } }
        private float Radius { get { return definition != null ? definition.interactionRadius : interactionRadius; } }

        void OnEnable() { SisyNpcInteraction.Register(this); }
        void OnDisable() { SisyNpcInteraction.Unregister(this); }

        private const string TravelerResource = "Npc/TravelerIdleSouth";
        private const int TravelerFrameWidth = 65;
        private const int TravelerFrameHeight = 90;
        private const int TravelerFrameCount = 9;
        private const float TravelerPixelsPerUnit = 105.26316f;
        private const float TravelerIdleFps = 4f;

        private SpriteRenderer travelerRenderer;
        private Sprite[] travelerFrames;
        private float travelerAnimationTime;
        private int currentTravelerFrame;

        void Awake()
        {
            if (!TryApplyTravelerVisual())
            {
                Debug.LogError("[Sisyphus NPC] Could not load the 585x90 traveler animation strip.", this);
                EnsurePrototypeVisual();
            }
        }

        void Update()
        {
            AdvanceTravelerIdle(Time.deltaTime);
        }

        private void AdvanceTravelerIdle(float deltaTime)
        {
            if (travelerRenderer == null || travelerFrames == null)
                return;

            travelerAnimationTime = Mathf.Repeat(travelerAnimationTime + deltaTime,
                TravelerFrameCount / TravelerIdleFps);
            int nextFrame = Mathf.Min(TravelerFrameCount - 1,
                Mathf.FloorToInt(travelerAnimationTime * TravelerIdleFps));
            if (nextFrame == currentTravelerFrame)
                return;

            currentTravelerFrame = nextFrame;
            travelerRenderer.sprite = travelerFrames[nextFrame];
        }

        void OnDestroy()
        {
            if (travelerFrames == null)
                return;

            foreach (Sprite frame in travelerFrames)
            {
                if (frame == null) continue;
                if (Application.isPlaying) Destroy(frame);
                else DestroyImmediate(frame);
            }
        }

        private bool TryApplyTravelerVisual()
        {
            // Never display the entire sheet as a sprite. Slice the texture into
            // individual frames, just as the player animation does.
            Texture2D texture = Resources.Load<Texture2D>(TravelerResource);
            if (texture == null ||
                texture.width != TravelerFrameWidth * TravelerFrameCount ||
                texture.height != TravelerFrameHeight)
                return false;

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            travelerFrames = new Sprite[TravelerFrameCount];
            for (int i = 0; i < TravelerFrameCount; i++)
            {
                travelerFrames[i] = Sprite.Create(texture,
                    new Rect(i * TravelerFrameWidth, 0f, TravelerFrameWidth, TravelerFrameHeight),
                    new Vector2(0.5f, 0f), TravelerPixelsPerUnit, 0, SpriteMeshType.FullRect);
                travelerFrames[i].name = "TravelerIdleSouth_" + i.ToString("00");
            }

            // Preserve the interaction anchor and original foot placement.
            SpriteRenderer body = GetComponent<SpriteRenderer>();
            if (body != null)
                body.enabled = false;

            Transform head = transform.Find("NPC marker / head");
            if (head != null)
                head.gameObject.SetActive(false);

            Transform art = transform.Find("NPC traveler visual");
            if (art == null)
            {
                art = new GameObject("NPC traveler visual").transform;
                art.SetParent(transform, false);
            }

            Vector3 scale = transform.localScale;
            float x = Mathf.Max(Mathf.Abs(scale.x), 0.0001f);
            float y = Mathf.Max(Mathf.Abs(scale.y), 0.0001f);
            art.localScale = new Vector3(1f / x, 1f / y, 1f);
            art.localPosition = new Vector3(0f, -0.5f, 0f);

            travelerRenderer = art.GetComponent<SpriteRenderer>();
            if (travelerRenderer == null)
                travelerRenderer = art.gameObject.AddComponent<SpriteRenderer>();
            travelerRenderer.sprite = travelerFrames[0];
            travelerRenderer.color = Color.white;
            travelerRenderer.sortingOrder = 28;
            travelerRenderer.enabled = true;
            travelerAnimationTime = 0f;
            currentTravelerFrame = 0;
            return true;
        }

        private void EnsurePrototypeVisual()
        {
            SpriteRenderer body = GetComponent<SpriteRenderer>();
            if (body == null)
                body = gameObject.AddComponent<SpriteRenderer>();

            SisyVisual.Setup(body, new Color(0.78f, 0.46f, 0.92f), 28);

            Transform existingHead = transform.Find("NPC marker / head");
            if (existingHead != null)
                return;

            GameObject head = new GameObject("NPC marker / head");
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            head.transform.localScale = new Vector3(0.58f, 0.46f, 1f);

            SpriteRenderer headRenderer = head.AddComponent<SpriteRenderer>();
            SisyVisual.Setup(headRenderer, new Color(0.96f, 0.90f, 0.62f), 29);
        }

        public bool IsPlayerNearby
        {
            get
            {
                if (player == null) return false;
                return Vector2.Distance(player.transform.position, transform.position)
                    <= Radius;
            }
        }

        public SisyNpcOfferFailure UnavailableReason
        {
            get
            {
                if (!isActiveAndEnabled || session == null || player == null)
                    return SisyNpcOfferFailure.Unavailable;
                if (!session.IsPlaying) return SisyNpcOfferFailure.Paused;
                if (RequireResting && !session.IsResting) return SisyNpcOfferFailure.RequiresRest;
                if (OneShot && IsConsumed) return SisyNpcOfferFailure.Consumed;
                if (!IsPlayerNearby) return SisyNpcOfferFailure.TooFar;
                if (Offers == null || Offers.Length == 0) return SisyNpcOfferFailure.InvalidOffer;
                return SisyNpcOfferFailure.None;
            }
        }

        public bool CanInteract { get { return UnavailableReason == SisyNpcOfferFailure.None; } }

        public bool TryApplyOffer(int index, out SisyGameplayEffectResult result)
        {
            SisyNpcOfferFailure failure;
            return TryApplyOffer(index, out result, out failure);
        }

        public bool TryApplyOffer(int index, out SisyGameplayEffectResult result, out SisyNpcOfferFailure failure)
        {
            result = new SisyGameplayEffectResult();
            failure = UnavailableReason;
            if (failure != SisyNpcOfferFailure.None) return false;
            var choices = Offers;
            if (index < 0 || index >= choices.Length || choices[index] == null ||
                !System.Enum.IsDefined(typeof(SisyAbilityType), choices[index].ability) ||
                !System.Enum.IsDefined(typeof(SisyGameplayEffectOperation), choices[index].operation))
            {
                failure = SisyNpcOfferFailure.InvalidOffer;
                return false;
            }
            // Reserve before effect callbacks, so a listener cannot spend a one-shot offer twice.
            bool consume = OneShot;
            if (consume) IsConsumed = true;
            result = session.ApplyGameplayEffect(choices[index]);
            if (!result.Changed)
            {
                if (consume) IsConsumed = false;
                failure = SisyNpcOfferFailure.NoChange;
                return false;
            }
            return true;
        }
    }

    public enum SisyNpcOfferFailure { None, Unavailable, Paused, RequiresRest, Consumed, TooFar, InvalidOffer, NoChange }
}
