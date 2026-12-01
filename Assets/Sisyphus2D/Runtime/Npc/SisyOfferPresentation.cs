using UnityEngine;

namespace Sisyphus2D
{
    public static class SisyOfferPresentation
    {
        public static string Label(SisyGameplayEffect effect)
        {
            string value = effect.operation == SisyGameplayEffectOperation.SetAbilityLevel
                ? SisyLocalization.Format("upgrade_set", Mathf.Clamp(effect.value, 0, 2) + 1)
                : "+" + System.Math.Max(1, effect.value);
            return AbilityLabel(effect.ability) + "  " + value;
        }

        public static string AbilityLabel(SisyAbilityType ability)
        {
            switch (ability)
            {
                case SisyAbilityType.SlopeGrip: return SisyLocalization.Text("ability_grip");
                case SisyAbilityType.JumpPower: return SisyLocalization.Text("ability_jump");
                case SisyAbilityType.AirControl: return SisyLocalization.Text("ability_air");
                case SisyAbilityType.AnchorCapacity: return SisyLocalization.Text("ability_anchor");
                case SisyAbilityType.FastFall: return SisyLocalization.Text("ability_fast");
                case SisyAbilityType.SlowDescent: return SisyLocalization.Text("ability_slow");
                case SisyAbilityType.BreakCooldown: return SisyLocalization.Text("ability_break");
                default: return ability.ToString().ToUpperInvariant();
            }
        }

        // Shared plain-language tooltips. Button labels are always identical
        // in format, while players can inspect each ability's actual purpose.
        public static string Description(SisyAbilityType ability)
        {
            switch (ability)
            {
                case SisyAbilityType.SlopeGrip:
                    return SisyLocalization.Text("desc_grip");
                case SisyAbilityType.JumpPower:
                    return SisyLocalization.Text("desc_jump");
                case SisyAbilityType.AirControl:
                    return SisyLocalization.Text("desc_air");
                case SisyAbilityType.AnchorCapacity:
                    return SisyLocalization.Text("desc_anchor");
                case SisyAbilityType.FastFall:
                    return SisyLocalization.Text("desc_fast");
                case SisyAbilityType.SlowDescent:
                    return SisyLocalization.Text("desc_slow");
                case SisyAbilityType.BreakCooldown:
                    return SisyLocalization.Text("desc_break");
                default:
                    return SisyLocalization.Text("desc_default");
            }
        }

        public static string Failure(SisyNpcOfferFailure reason)
        {
            switch (reason)
            {
                case SisyNpcOfferFailure.Paused: return SisyLocalization.Text("fail_paused");
                case SisyNpcOfferFailure.RequiresRest: return SisyLocalization.Text("fail_requires_rest");
                case SisyNpcOfferFailure.Consumed: return SisyLocalization.Text("fail_consumed");
                case SisyNpcOfferFailure.TooFar: return SisyLocalization.Text("fail_far");
                case SisyNpcOfferFailure.InvalidOffer: return SisyLocalization.Text("fail_invalid");
                case SisyNpcOfferFailure.NoChange: return SisyLocalization.Text("fail_nochange");
                default: return SisyLocalization.Text("fail_unavailable");
            }
        }
    }
}
