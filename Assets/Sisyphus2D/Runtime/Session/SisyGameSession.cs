using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    public enum SisyRoundState { ChoosingMode, Playing, Paused, Completed }
    public enum SisyGameMode { Test, Challenge }

    // Coordinates run state and owns the current player ability progression.
    public sealed class SisyGameSession : MonoBehaviour
    {
        public SisyGameConfig config;
        public SisyInput input;
        public SisyPlayer player;
        public SisySpawner spawner;

        public SisyRoundState State { get; private set; } = SisyRoundState.ChoosingMode;
        public SisyGameMode Mode { get; private set; } = SisyGameMode.Test;
        public bool IsChallenge { get { return Mode == SisyGameMode.Challenge; } }
        public bool IsCompleted { get { return State == SisyRoundState.Completed; } }
        public float GoalMeters { get { return IsChallenge && config != null ? config.challengeGoalMeters : 0f; } }
        public bool IsPlaying { get { return State == SisyRoundState.Playing; } }
        public int PendingCheatUpgrades { get; private set; }
        public bool IsEnteringCheat
        {
            get { return input != null && input.CheatTyping &&
                State == SisyRoundState.Paused; }
        }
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
            get { return config != null ? (IsChallenge ? config.challengeRestEveryMeters : config.firstRestMeters) * config.unitsPerMeter : 0f; }
        }

        // Compatibility/readability shortcuts for systems that only need one resolved runtime value.
        public float FastFallMultiplier { get { return PlayerStats.FastFallGravityMultiplier; } }
        public float FastFallTerminalMultiplier { get { return PlayerStats.FastFallTerminalMultiplier; } }
        public float MaxJumpableSlopeAngle { get { return PlayerStats.MaxJumpableSlopeAngle; } }
        public int MaxPinned { get { return PlayerStats.MaxPinned; } }

        void Awake()
        {
            Time.timeScale = 0f;

            if (config == null)
            {
                Debug.LogError("Sisyphus: Game Config missing.", this);
                enabled = false;
                return;
            }

            progression.Initialize(config);
        }

        public void StartMode(SisyGameMode mode)
        {
            if (State != SisyRoundState.ChoosingMode ||
                (mode != SisyGameMode.Test && mode != SisyGameMode.Challenge))
                return;

            Mode = mode;
            IsHard = IsChallenge;
            if (IsChallenge)
                SisyChallengeWorld.Configure(this);

            State = SisyRoundState.Playing;
            Time.timeScale = 1f;
            if (input != null)
            {
                input.CheatInputEnabled = false;
                input.CheatModalOpen = false;
                input.ResetCheatEntry();
                input.ClearActionEdges();
            }
        }

        // Cheat rewards use exactly the normal progression pipeline.
        // Each completed phrase earns one choice, and a failed/max-level
        // selection never consumes it.
        public bool TrySpendCheatUpgrade(
            SisyAbilityType ability, out SisyGameplayEffectResult result)
        {
            result = new SisyGameplayEffectResult();
            if (State != SisyRoundState.Paused ||
                PendingCheatUpgrades <= 0 ||
                !Enum.IsDefined(typeof(SisyAbilityType), ability) ||
                !IsChallenge && ability == SisyAbilityType.BreakCooldown)
                return false;

            result = ApplyGameplayEffect(new SisyGameplayEffect
            {
                id = "sisyphus_secret_cheat",
                ability = ability,
                operation = SisyGameplayEffectOperation.UpgradeAbility,
                value = 1
            });
            if (!result.Changed) return false;

            PendingCheatUpgrades--;
            SyncPauseInput();
            return true;
        }

        public void DiscardCheatUpgrade()
        {
            if (State != SisyRoundState.Paused || PendingCheatUpgrades <= 0)
                return;
            PendingCheatUpgrades--;
            SyncPauseInput();
        }

        // The system's paused state is the sole owner of Time.timeScale.
        // The password never creates a pause and spending never resumes play.
        private void SyncPauseInput()
        {
            if (input == null) return;
            input.CheatInputEnabled = State == SisyRoundState.Paused;
            input.CheatModalOpen = PendingCheatUpgrades > 0;
        }

        private void CompleteChallenge()
        {
            if (!IsChallenge || State != SisyRoundState.Playing)
                return;

            State = SisyRoundState.Completed;
            Time.timeScale = 0f;
            if (input != null)
            {
                input.CheatInputEnabled = false;
                input.ResetCheatEntry();
                input.ClearActionEdges();
            }
        }

        void Update()
        {
            if (input == null || config == null) return;

            // Cheat code is accepted only inside the explicit system pause.
            // No physical gameplay key has any secret-phrase side effect.
            if (State == SisyRoundState.Paused)
            {
                int earned = input.TakeCheatCompletions();
                if (earned > 0)
                    PendingCheatUpgrades = (int)Math.Min(int.MaxValue,
                        (long)PendingCheatUpgrades + earned);
                SyncPauseInput();
            }
            else
            {
                // Drop any stale text completions after state transitions.
                input.TakeCheatCompletions();
            }

            if (input.TakeReset() && State != SisyRoundState.ChoosingMode)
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

            int difficultyInput = input.TakeDifficulty();
            if (!IsChallenge && difficultyInput > 0)
                IsHard = difficultyInput == 2;

            int abilityPreset = input.TakeAbilityPreset();
            if (!IsChallenge && abilityPreset > 0)
                SetAllAbilitiesDebugTier(abilityPreset - 1);

            bool toggleRain = input.TakeRain();
            if (!IsChallenge && toggleRain && !IsResting)
                RainEnabled = !RainEnabled;

            bool burst = input.TakeBurst();
            if (!IsChallenge && burst && spawner != null && !IsResting)
                spawner.SpawnBurst(3);

            bool breakPiece = input.TakeBreak();
            if (breakPiece && player != null && spawner != null)
                spawner.BreakNearest(player);

            ElapsedSeconds += Time.deltaTime;

            if (IsChallenge && player != null &&
                player.BestHeight / Mathf.Max(0.01f, config.unitsPerMeter) >=
                    config.challengeGoalMeters)
                CompleteChallenge();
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
            // Esc always closes the system pause menu, even with an unfinished
            // phrase or unspent credits. An unspent credit is preserved until
            // the next pause instead of being silently lost.
            // Space resumes only while not typing, enforced in SisyInput.
            if (State == SisyRoundState.Playing)
                State = SisyRoundState.Paused;
            else if (State == SisyRoundState.Paused)
                State = SisyRoundState.Playing;
            else
                return;
            Time.timeScale = State == SisyRoundState.Paused ? 0f : 1f;
            if (input != null)
            {
                input.ResetCheatEntry();
                input.ClearActionEdges();
                SyncPauseInput();
            }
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
