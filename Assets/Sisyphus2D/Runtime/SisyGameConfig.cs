using UnityEngine;

namespace Sisyphus2D
{
    // One editable asset for gameplay tuning. Runtime overrides never modify the asset.
    [CreateAssetMenu(menuName = "Sisyphus 2D/Game Config", fileName = "SisyGameConfig")]
    public sealed class SisyGameConfig : ScriptableObject
    {
        [Header("World / progression")]
        [Min(0.01f)] public float unitsPerMeter = 1f;
        [Min(5f)] public float worldWidth = 36f;
        [Min(5f)] public float spawnWindowWidth = 18f;

        [Tooltip("Editor-generated test extent only. This is NOT a win condition.")]
        [Min(60f)] public float generatedWorldHeightMeters = 200f;

        [Tooltip("The only rest station currently enabled for playtesting.")]
        [Min(1f)] public float firstRestMeters = 30f;

        [Tooltip("How far above the rest platform the player must climb before piece rain resumes.")]
        [Min(0.5f)] public float restResumeHeightMeters = 2.5f;

        [Tooltip("After the station has been visited, climbing this far above it starts the retirement countdown.")]
        [Min(0.5f)] public float restRetireDistanceMeters = 5f;

        [Tooltip("Seconds from retirement countdown start until the rest platform stops supporting the player.")]
        [Min(1f)] public float restRetireDelaySeconds = 15f;

        [Tooltip("How long the station flashes before entering the final half-transparent warning state.")]
        [Min(0.1f)] public float restBlinkSeconds = 2f;

        [Tooltip("How long the station stays steadily half-transparent before support disappears.")]
        [Min(0.1f)] public float restHalfTransparentSeconds = 1f;

        [Tooltip("Fade duration after support is removed. Future NPC visuals under the station fade with it.")]
        [Min(0.1f)] public float restFadeSeconds = 2f;

        [Header("Player")]
        [Min(0.5f)] public float runSpeed = 5.2f;
        [Min(1f)] public float jumpSpeed = 10.6f;
        [Min(1f)] public float riseAcceleration = 20f;
        [Min(1f)] public float normalTerminalSpeed = 13f;
        [Range(0f, 0.5f)] public float coyoteSeconds = 0.11f;
        [Range(0f, 0.5f)] public float jumpBufferSeconds = 0.13f;

        [Header("Jumpable slope: 0 = flat only, 89 = almost vertical")]
        [Range(0f, 89f)] public float maxJumpableSlopeAngle = 89f;
        [Range(0.02f, 0.20f)] public float groundProbeDistance = 0.10f;

        [Header("S key: hold while airborne to descend faster")]
        [Range(1f, 6f)] public float fastFallGravityMultiplier = 3f;
        [Range(1f, 4f)] public float fastFallTerminalMultiplier = 1.8f;
        public bool sCancelsUpwardMomentum = true;

        [Header("Piece management")]
        [Range(1, 40)] public int maxFalling = 12;
        [Range(1, 40)] public int maxPinned = 16;
        [Range(0f, 3f)] public float recycleWarningSeconds = 0.72f;
        [Min(1f)] public float fallingLifeMin = 8f;
        [Min(1f)] public float fallingLifeMax = 14f;
        [Range(0f, 1f)] public float followPlayerSpawnChance = 0.53f;
        [Min(0.5f)] public float playerSpawnHorizontalRadius = 3.5f;

        [Header("Easy / Hard: stable rate, never increases with elapsed time")]
        public SisyDifficulty easy = new SisyDifficulty(21f, 6f, 0.85f, 1.15f, 0.96f, 1.56f);
        public SisyDifficulty hard = new SisyDifficulty(29f, 9f, 0.64f, 0.86f, 0.9f, 1.68f);
    }

    [System.Serializable]
    public sealed class SisyDifficulty
    {
        [Min(1f)] public float boxGravity;
        [Min(1f)] public float boxTerminalSpeed;
        [Min(0.1f)] public float spawnIntervalMin;
        [Min(0.1f)] public float spawnIntervalMax;
        [Min(0.2f)] public float boxSizeMin;
        [Min(0.2f)] public float boxSizeMax;

        public SisyDifficulty(float gravity, float speed, float intervalMin, float intervalMax, float sizeMin, float sizeMax)
        {
            boxGravity = gravity; boxTerminalSpeed = speed;
            spawnIntervalMin = intervalMin; spawnIntervalMax = intervalMax;
            boxSizeMin = sizeMin; boxSizeMax = sizeMax;
        }
    }
}
