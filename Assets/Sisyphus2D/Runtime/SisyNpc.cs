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
        [Min(0.5f)] public float interactionRadius = 2.2f;
        public bool requireResting = true;

        [Header("Gameplay effect offers")]
        public SisyGameplayEffect[] offers;

        public bool IsConsumed { get; private set; }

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

            return true;
        }
    }
}
