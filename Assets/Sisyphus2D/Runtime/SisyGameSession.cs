using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    public enum SisyRoundState { Playing, Paused, Won }

    // Coordinates round state. No physics code, no rendering code, no object searches per frame.
    public sealed class SisyGameSession : MonoBehaviour
    {
        public SisyGameConfig config;
        public SisyInput input;
        public SisyPlayer player;
        public SisySpawner spawner;

        public SisyRoundState State { get; private set; } = SisyRoundState.Playing;
        public bool IsPlaying { get { return State == SisyRoundState.Playing; } }
        public bool IsHard { get; private set; }
        public bool RainEnabled { get; private set; } = true;
        public float RainDensity { get; set; } = 1f;
        public float FastFallMultiplier { get; private set; } = 3f;
        public float MaxJumpableSlopeAngle { get; private set; } = 89f;
        public int MaxPinned { get; set; } = 16;
        public float ElapsedSeconds { get; private set; }
        public float FinishSeconds { get; private set; }

        public SisyDifficulty Difficulty { get { return IsHard ? config.hard : config.easy; } }
        public float GoalHeight { get { return config.goalMeters * config.unitsPerMeter; } }

        void Awake()
        {
            Time.timeScale = 1f;
            if (config == null) { Debug.LogError("Sisyphus: Game Config missing.", this); enabled = false; return; }
            FastFallMultiplier = config.fastFallGravityMultiplier;
            MaxJumpableSlopeAngle = Mathf.Clamp(config.maxJumpableSlopeAngle, 0f, 89f);
            MaxPinned = config.maxPinned;
        }

        void Update()
        {
            if (input == null || config == null) return;
            if (input.TakeReset()) { Restart(); return; }
            if (input.TakePause() && State != SisyRoundState.Won) TogglePause();
            if (!IsPlaying) { input.ClearActionEdges(); return; }
            int mode = input.TakeDifficulty();
            if (mode > 0) IsHard = mode == 2;
            if (input.TakeRain()) RainEnabled = !RainEnabled;
            if (input.TakeBurst() && spawner != null) spawner.SpawnBurst(3);
            if (input.TakeBreak() && player != null && spawner != null) spawner.BreakNearest(player);
            ElapsedSeconds += Time.deltaTime;
            if (player != null && player.BestHeight >= GoalHeight) Win();
        }

        public void SetFastFallMultiplier(float multiplier)
        {
            FastFallMultiplier = Mathf.Clamp(multiplier, 1f, 6f);
        }

        public void SetMaxJumpableSlopeAngle(float degrees)
        {
            MaxJumpableSlopeAngle = Mathf.Clamp(degrees, 0f, 89f);
        }

        public void TogglePause()
        {
            if (State == SisyRoundState.Won) return;
            State = State == SisyRoundState.Paused ? SisyRoundState.Playing : SisyRoundState.Paused;
            Time.timeScale = State == SisyRoundState.Paused ? 0f : 1f;
        }

        public void Win()
        {
            if (State == SisyRoundState.Won) return;
            FinishSeconds = ElapsedSeconds;
            State = SisyRoundState.Won;
            RainEnabled = false;
            Time.timeScale = 0f;
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            // Scene builder registers the scene in Build Settings; works in Editor and standalone.
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnDisable() { Time.timeScale = 1f; }
    }
}
