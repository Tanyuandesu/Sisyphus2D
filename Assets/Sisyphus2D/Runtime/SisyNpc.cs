using UnityEngine;

namespace Sisyphus2D
{
    // Presentation and interaction are intentionally not decided here.
    // Future dialogue/choice UI calls TryApplyOffer; NPC code never mutates SisyPlayer directly.
    public sealed class SisyNpc : MonoBehaviour
    {
        public SisyGameSession session;
        public string npcId = "npc";
        public bool oneShot = true;
        public SisyGameplayEffect[] offers;

        public bool IsConsumed { get; private set; }

        public bool TryApplyOffer(int index, out SisyGameplayEffectResult result)
        {
            result = new SisyGameplayEffectResult();

            if (session == null || !session.IsPlaying)
                return false;

            if (oneShot && IsConsumed)
                return false;

            if (offers == null || index < 0 || index >= offers.Length)
                return false;

            SisyGameplayEffect effect = offers[index];
            if (effect == null)
                return false;

            result = session.ApplyGameplayEffect(effect);
            if (!result.applied)
                return false;

            if (oneShot)
                IsConsumed = true;

            return true;
        }
    }
}
