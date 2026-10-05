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

        private readonly SisyAbilityProgression progression = new SisyAbilityProgression();
        public ISisyAbilityLevels AbilityLevels { get { return progression.Levels; } }
        public SisyPlayerRuntimeStats PlayerStats { get { return progression.Stats; } }
        public event Action<SisyGameplayEffectResult> GameplayEffectApplied
        {
            add { progression.EffectApplied += value; }
            remove { progression.EffectApplied -= value; }
        }
        public event Action PlayerStatsChanged
        {
            add { progression.StatsChanged += value; }
            remove { progression.StatsChanged -= value; }
        }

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

            progression.Initialize(config);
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

            // The station is still in REST until the +7m retirement threshold.
            // The player's first fresh jump from the rest floor resumes spawning.
            RainEnabled = rainBeforeRest;
        }

        public SisyGameplayEffectResult ApplyGameplayEffect(SisyGameplayEffect effect)
        {
            return progression.Apply(effect);
        }

        public void SetAbilityLevel(SisyAbilityType ability, int level)
        {
            progression.SetLevel(ability, level);
        }

        public void UpgradeAbility(SisyAbilityType ability)
        {
            ApplyGameplayEffect(new SisyGameplayEffect { ability = ability, value = 1 });
        }

        public void SetAllAbilitiesDebugTier(int level)
        {
            progression.SetDebugTier(level);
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
