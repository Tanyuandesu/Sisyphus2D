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

        void Awake()
        {
            if (!TryApplyTravelerVisual())
                EnsurePrototypeVisual();
        }

        private bool TryApplyTravelerVisual()
        {
            Sprite sprite = Resources.Load<Sprite>("Npc/TravelerIdleSouth");
            if (sprite == null)
                return false;

            // Both generated and serialized NPCs may have prototype renderers.
            // Keep the root transform and interaction anchor unchanged.
            SpriteRenderer body = GetComponent<SpriteRenderer>();
            if (body != null)
                body.enabled = false;

            Transform head = transform.Find("NPC marker / head");
            if (head != null)
                head.gameObject.SetActive(false);

            GameObject art = new GameObject("NPC traveler visual");
            art.transform.SetParent(transform, false);

            // The original root is non-uniformly scaled. Counteract that
            // scale only on the visual, preserving the original foot anchor.
            Vector3 scale = transform.localScale;
            float x = Mathf.Max(Mathf.Abs(scale.x), 0.0001f);
            float y = Mathf.Max(Mathf.Abs(scale.y), 0.0001f);
            art.transform.localScale = new Vector3(1f / x, 1f / y, 1f);
            art.transform.localPosition = new Vector3(0f, -0.5f, 0f);

            SpriteRenderer renderer = art.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 28;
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
