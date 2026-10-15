using UnityEngine;

namespace Sisyphus2D
{
    public static class SisyOfferPresentation
    {
        public static string Label(SisyGameplayEffect effect)
        {
            string value = effect.operation == SisyGameplayEffectOperation.SetAbilityLevel
                ? "SET L" + (Mathf.Clamp(effect.value, 0, 2) + 1)
                : "+" + System.Math.Max(1, effect.value);
            return AbilityLabel(effect.ability) + "  " + value;
        }

        public static string AbilityLabel(SisyAbilityType ability)
        {
            switch (ability)
            {
                case SisyAbilityType.SlopeGrip: return "SLOPE GRIP";
                case SisyAbilityType.JumpPower: return "JUMP POWER";
                case SisyAbilityType.AirControl: return "AIR CONTROL";
                case SisyAbilityType.AnchorCapacity: return "ANCHOR CAPACITY";
                case SisyAbilityType.FastFall: return "FAST FALL";
                case SisyAbilityType.SlowDescent: return "SLOW DESCENT";
                case SisyAbilityType.BreakCooldown: return "C COOLDOWN";
                default: return ability.ToString().ToUpperInvariant();
            }
        }

        public static string Failure(SisyNpcOfferFailure reason)
        {
            switch (reason)
            {
                case SisyNpcOfferFailure.Paused: return "Resume the game to interact.";
                case SisyNpcOfferFailure.RequiresRest: return "Available during rest.";
                case SisyNpcOfferFailure.Consumed: return "Upgrade already chosen.";
                case SisyNpcOfferFailure.TooFar: return "Move closer to the NPC.";
                case SisyNpcOfferFailure.InvalidOffer: return "This offer is unavailable.";
                case SisyNpcOfferFailure.NoChange: return "This offer would not change your ability level.";
                default: return "This NPC is unavailable.";
            }
        }
    }
}
