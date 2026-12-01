using UnityEngine;

namespace Sisyphus2D
{
    // A finite 300m challenge. Each 50m band has a fixed chance of receiving
    // a non-normal piece; the last band is intentionally 95% non-normal.
    // Functional and Special are both counted as effect-bearing pieces.
    public static class SisyChallengeRules
    {
        public static float EffectChance(SisyGameConfig config, float heightMeters)
        {
            if (config == null)
                return 0f;

            float interval = Mathf.Max(1f, config.challengeRestEveryMeters);
            float goal = Mathf.Max(interval * 2f, config.challengeGoalMeters);
            int finalBand = Mathf.Max(1, Mathf.CeilToInt(goal / interval) - 1);
            int currentBand = Mathf.Clamp(
                Mathf.FloorToInt(Mathf.Max(0f, heightMeters) / interval),
                0, finalBand);

            return Mathf.Lerp(
                Mathf.Clamp01(config.challengeStartingEffectChance),
                Mathf.Clamp01(config.challengeFinalEffectChance),
                (float)currentBand / finalBand);
        }

        public static int RestStationCount(SisyGameConfig config)
        {
            if (config == null)
                return 0;
            float interval = Mathf.Max(1f, config.challengeRestEveryMeters);
            return Mathf.Max(0, Mathf.CeilToInt(config.challengeGoalMeters / interval) - 1);
        }

        public static SisyPieceRole SelectRole(
            SisyGameConfig config,
            float heightMeters,
            bool hasFunctional,
            bool hasSpecial)
        {
            if (!hasFunctional && !hasSpecial)
                return SisyPieceRole.Normal;

            float totalEffectChance = EffectChance(config, heightMeters);
            float functionalChance;
            float specialChance;
            SisySpawnRules.GetNonNormalChances(
                config,
                heightMeters,
                config != null ? config.firstRestMeters : 30f,
                out functionalChance,
                out specialChance);

            // Respect the original Special difficulty ramp and height-gated
            // templates. The remaining effect-bearing share goes to Functional.
            specialChance = hasSpecial ? Mathf.Min(totalEffectChance, specialChance) : 0f;
            functionalChance = hasFunctional
                ? totalEffectChance - specialChance
                : 0f;

            if (!hasFunctional && hasSpecial)
                specialChance = totalEffectChance;

            float roll = Random.value;
            if (roll < specialChance)
                return SisyPieceRole.Special;
            if (roll < specialChance + functionalChance)
                return SisyPieceRole.Functional;
            return SisyPieceRole.Normal;
        }
    }
}
