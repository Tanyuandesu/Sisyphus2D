using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    public enum SisyRoundState { Playing, Paused }

    // Coordinates run state and owns the current player ability progression.
    public sealed class SisyGameSession : MonoBehaviour
    {
        public SisyGameConfig config;
        public SisyInput input;
        public SisyPlayer player;
        public SisySpawner spawner;

        public SisyRoundState State { get; private set; } = SisyRoundState.Playing;
        public bool IsPlaying { get { return State == SisyRoundState.Playing; } }
        public bool IsHard { get; private set; }
        public bool IsResting { get; private set; }
        public bool FirstRestReached { get; private set; }
        public bool RainEnabled { get; private set; } = true;
        public float RainDensity { get; set; } = 1f;
        public float ElapsedSeconds { get; private set; }

        public SisyAbilityLevels AbilityLevels { get; private set; } = new SisyAbilityLevels();
        public SisyPlayerRuntimeStats PlayerStats { get; private set; } = new SisyPlayerRuntimeStats();

        public event Action<SisyGameplayEffectResult> GameplayEffectApplied;

        private bool rainBeforeRest = true;

        public SisyDifficulty Difficulty { get { return IsHard ? config.hard : config.easy; } }
        public float FirstRestWorldHeight
        {
            get { return config != null ? config.firstRestMeters * config.unitsPerMeter : 0f; }
        }

        // Compatibility/readability shortcuts for systems that only need one resolved runtime value.
        public float FastFallMultiplier { get { return PlayerStats.FastFallGravityMultiplier; } }
        public float FastFallTerminalMultiplier { get { return PlayerStats.FastFallTerminalMultiplier; } }
        public float MaxJumpableSlopeAngle { get { return PlayerStats.MaxJumpableSlopeAngle; } }
        public int MaxPinned { get { return PlayerStats.MaxPinned; } }

        void Awake()
        {
            Time.timeScale = 1f;

            if (config == null)
            {
                Debug.LogError("Sisyphus: Game Config missing.", this);
                enabled = false;
                return;
            }

            AbilityLevels.SetAll(0);
            RebuildPlayerStats();
        }

        void Update()
        {
            if (input == null || config == null) return;

            if (input.TakeReset())
            {
                Restart();
                return;
            }

            if (input.TakePause())
                TogglePause();

            if (!IsPlaying)
            {
                input.ClearActionEdges();
                return;
            }

            int mode = input.TakeDifficulty();
            if (mode > 0)
                IsHard = mode == 2;

            int abilityPreset = input.TakeAbilityPreset();
            if (abilityPreset > 0)
                SetAllAbilitiesDebugTier(abilityPreset - 1);

            if (input.TakeRain() && !IsResting)
                RainEnabled = !RainEnabled;

            if (input.TakeBurst() && spawner != null && !IsResting)
                spawner.SpawnBurst(3);

            if (input.TakeBreak() && player != null && spawner != null)
                spawner.BreakNearest(player);

            ElapsedSeconds += Time.deltaTime;
        }

        public void BeginRest()
        {
            if (IsResting) return;

            IsResting = true;
            FirstRestReached = true;
            rainBeforeRest = RainEnabled;
            RainEnabled = false;

            if (spawner != null)
                spawner.ClearFallingPieces();
        }

        public void EndRest()
        {
            if (!IsResting) return;

            IsResting = false;
            RainEnabled = rainBeforeRest;
        }

        public void ResumeRainDuringRest()
        {
            if (!IsResting) return;

            // The station is still in REST until the +7m retirement threshold,
            // but rain must resume after the reward so upward progress remains possible.
            RainEnabled = rainBeforeRest;
        }

        public SisyGameplayEffectResult ApplyGameplayEffect(SisyGameplayEffect effect)
        {
            SisyGameplayEffectResult result = new SisyGameplayEffectResult();

            if (effect == null || config == null)
                return result;

            int before = AbilityLevels.Get(effect.ability);
            int target = before;

            switch (effect.operation)
            {
                case SisyGameplayEffectOperation.SetAbilityLevel:
                    target = effect.value;
                    break;

                case SisyGameplayEffectOperation.UpgradeAbility:
                default:
                    target = before + Mathf.Max(1, effect.value);
                    break;
            }

            AbilityLevels.Set(effect.ability, target);
            int after = AbilityLevels.Get(effect.ability);

            if (after != before)
                RebuildPlayerStats();

            result.applied = after != before;
            result.effectId = effect.id;
            result.ability = effect.ability;
            result.previousLevel = before;
            result.newLevel = after;

            if (result.applied && GameplayEffectApplied != null)
                GameplayEffectApplied(result);

            return result;
        }

        public void SetAbilityLevel(SisyAbilityType ability, int level)
        {
            AbilityLevels.Set(ability, level);
            RebuildPlayerStats();
        }

        public void UpgradeAbility(SisyAbilityType ability)
        {
            SetAbilityLevel(ability, AbilityLevels.Get(ability) + 1);
        }

        // Debug only: F1/F2/F3 put every ability at Initial/Upgraded/Final for fast feel testing.
        public void SetAllAbilitiesDebugTier(int level)
        {
            AbilityLevels.SetAll(level);
            RebuildPlayerStats();
        }

        private void RebuildPlayerStats()
        {
            PlayerStats.Rebuild(config, AbilityLevels);

            if (spawner != null)
                spawner.RefreshPinLimit();
        }

        public void TogglePause()
        {
            State = State == SisyRoundState.Paused ? SisyRoundState.Playing : SisyRoundState.Paused;
            Time.timeScale = State == SisyRoundState.Paused ? 0f : 1f;
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnDisable()
        {
            Time.timeScale = 1f;
        }
    }
}
