using System;
using UnityEngine;

namespace Sisyphus2D
{
    public enum SisyGameplayEffectOperation
    {
        UpgradeAbility = 0,
        SetAbilityLevel = 1
    }

    [Serializable]
    public sealed class SisyGameplayEffect
    {
        public string id = "effect";
        public SisyGameplayEffectOperation operation = SisyGameplayEffectOperation.UpgradeAbility;
        public SisyAbilityType ability = SisyAbilityType.SlopeGrip;
        public int value = 1;
    }

    public struct SisyGameplayEffectResult
    {
        public bool applied;
        public string effectId;
        public SisyAbilityType ability;
        public int previousLevel;
        public int newLevel;

        public bool Changed
        {
            get { return applied && previousLevel != newLevel; }
        }
    }
}
