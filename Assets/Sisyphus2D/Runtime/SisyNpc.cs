using UnityEngine;

namespace Sisyphus2D
{
    // Thin NPC interaction shell. It only exposes offers and proximity.
    // All actual player changes still go through SisyGameplayEffect -> SisyGameSession.
    public sealed class SisyNpc : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;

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

        void Awake()
        {
            EnsurePrototypeVisual();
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
                    <= interactionRadius;
            }
        }

        public bool CanInteract
        {
            get
            {
                if (session == null || player == null || !session.IsPlaying)
                    return false;

                if (requireResting && !session.IsResting)
                    return false;

                if (oneShot && IsConsumed)
                    return false;

                return IsPlayerNearby && offers != null && offers.Length > 0;
            }
        }

        public bool TryApplyOffer(int index, out SisyGameplayEffectResult result)
        {
            result = new SisyGameplayEffectResult();

            if (!CanInteract)
                return false;

            if (index < 0 || index >= offers.Length)
                return false;

            SisyGameplayEffect effect = offers[index];
            if (effect == null)
                return false;

            result = session.ApplyGameplayEffect(effect);

            // Do not consume a one-shot NPC when the selected ability was already capped.
            if (!result.applied || !result.Changed)
                return false;

            if (oneShot)
                IsConsumed = true;

            if (requireResting)
                session.ResumeRainDuringRest();

            return true;
        }
    }
}
