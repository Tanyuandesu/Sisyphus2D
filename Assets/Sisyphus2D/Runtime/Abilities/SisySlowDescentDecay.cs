using UnityEngine;

namespace Sisyphus2D
{
    // Resolves the temporary effectiveness of Slow Descent during one airborne cycle.
    // The current tier is held at full strength for one stage, then each following
    // stage linearly fades toward the next lower tier, ending at normal fall (1x).
    public static class SisySlowDescentDecay
    {
        public static float ResolveMultiplier(
            SisyFloatTier tier,
            int abilityLevel,
            float activeSeconds,
            float stageSeconds)
        {
            if (tier == null)
                return 1f;

            int level = Mathf.Clamp(abilityLevel, 0, 2);
            float stage = Mathf.Max(0.01f, stageSeconds);
            float time = Mathf.Max(0f, activeSeconds);

            float current = TierValue(tier, level);
            if (time <= stage)
                return current;

            time -= stage;

            // After the initial 3-second full-strength window, every 3-second
            // segment linearly fades to the next lower tier.
            for (int fromLevel = level; fromLevel >= 0; fromLevel--)
            {
                float from = TierValue(tier, fromLevel);
                float to = fromLevel > 0
                    ? TierValue(tier, fromLevel - 1)
                    : 1f;

                if (time <= stage)
                    return Mathf.Lerp(from, to, Mathf.Clamp01(time / stage));

                time -= stage;
            }

            return 1f;
        }

        public static bool HasEffect(
            SisyFloatTier gravityTier,
            SisyFloatTier terminalTier,
            int abilityLevel,
            float activeSeconds,
            float stageSeconds)
        {
            return ResolveMultiplier(
                       gravityTier, abilityLevel, activeSeconds, stageSeconds) < 0.9999f ||
                   ResolveMultiplier(
                       terminalTier, abilityLevel, activeSeconds, stageSeconds) < 0.9999f;
        }

        private static float TierValue(SisyFloatTier tier, int level)
        {
            return Mathf.Clamp(tier.Get(level), 0.05f, 1f);
        }
    }
}
