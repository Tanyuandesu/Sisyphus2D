using System;
using UnityEngine;

namespace Sisyphus2D
{
    // Owns progression writes, derived stats and notifications independently of scene services.
    public sealed class SisyAbilityProgression
    {
        private readonly SisyAbilityLevels levels = new SisyAbilityLevels();
        private SisyGameConfig config;
        public ISisyAbilityLevels Levels { get { return levels; } }
        public SisyPlayerRuntimeStats Stats { get; } = new SisyPlayerRuntimeStats();
        public event Action StatsChanged;
        public event Action<SisyGameplayEffectResult> EffectApplied;

        public void Initialize(SisyGameConfig source)
        {
            config = source;
            levels.SetAll(0);
            Rebuild();
        }

        public SisyGameplayEffectResult Apply(SisyGameplayEffect effect)
        {
            var result = new SisyGameplayEffectResult();
            if (config == null || effect == null ||
                !Enum.IsDefined(typeof(SisyAbilityType), effect.ability) ||
                !Enum.IsDefined(typeof(SisyGameplayEffectOperation), effect.operation))
                return result;

            int before = levels.Get(effect.ability);
            int target = effect.operation == SisyGameplayEffectOperation.SetAbilityLevel
                ? effect.value
                : (int)Math.Min(2L, (long)before + Math.Max(1, effect.value));
            levels.Set(effect.ability, target);
            int after = levels.Get(effect.ability);
            result.applied = after != before;
            result.effectId = effect.id;
            result.ability = effect.ability;
            result.previousLevel = before;
            result.newLevel = after;
            if (result.applied)
            {
                Rebuild();
                EffectApplied?.Invoke(result);
            }
            return result;
        }

        public void SetLevel(SisyAbilityType ability, int level)
        {
            Apply(new SisyGameplayEffect {
                id = "set_ability", ability = ability,
                operation = SisyGameplayEffectOperation.SetAbilityLevel, value = level
            });
        }

        public void SetDebugTier(int level)
        {
            foreach (SisyAbilityType ability in Enum.GetValues(typeof(SisyAbilityType)))
            {
                // Keep existing test-mode F1/F2/F3 presets scoped to the six
                // original abilities; the new C cooldown ability is hard-only.
                if (ability == SisyAbilityType.BreakCooldown) continue;
                SetLevel(ability, level);
            }
        }

        private void Rebuild()
        {
            Stats.Rebuild(config, levels);
            StatsChanged?.Invoke();
        }
    }
}
