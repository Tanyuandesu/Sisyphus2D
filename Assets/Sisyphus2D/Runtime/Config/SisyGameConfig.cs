using UnityEngine;

namespace Sisyphus2D
{
    // One editable asset for world tuning and player base/ability values.
    // Runtime progression never modifies this asset.
    [CreateAssetMenu(menuName = "Sisyphus 2D/Game Config", fileName = "SisyGameConfig")]
    public sealed class SisyGameConfig : ScriptableObject
    {
        [Header("World / progression")]
        [Min(0.01f)] public float unitsPerMeter = 1f;
        [Tooltip("Scene generation width. Existing scenes use their actual ground bounds; regenerate to resize walls.")]
        [Min(5f)] public float worldWidth = 36f;
        [Min(5f)] public float spawnWindowWidth = 18f;

        [Tooltip("Editor-generated test extent only. This is NOT a win condition.")]
        [Min(60f)] public float generatedWorldHeightMeters = 200f;

        [Tooltip("Scene generation height of the first rest station.")]
        [Min(1f)] public float firstRestMeters = 30f;

        [Tooltip("Scene generation height of the second rest station.")]
        [Min(1f)] public float secondRestMeters = 100f;

        [Tooltip("After the station has been visited, climbing this far above it starts the retirement countdown.")]
        [Min(0.5f)] public float restRetireDistanceMeters = 7f;

        [Tooltip("Seconds from retirement countdown start until the rest platform stops supporting the player.")]
        [Min(1f)] public float restRetireDelaySeconds = 15f;

        [Tooltip("How long the station flashes before entering the final half-transparent warning state.")]
        [Min(0.1f)] public float restBlinkSeconds = 2f;

        [Tooltip("How long the station stays steadily half-transparent before support disappears.")]
        [Min(0.1f)] public float restHalfTransparentSeconds = 1f;

        [Header("300m challenge mode")]
        [Tooltip("Height at which hard challenge ends in victory.")]
        [Min(100f)] public float challengeGoalMeters = 300f;

        [Tooltip("Hard challenge creates an NPC rest station every this many meters, except at the finish.")]
        [Min(10f)] public float challengeRestEveryMeters = 50f;

        [Tooltip("Effect-bearing piece chance in the first challenge band (Functional + Special).")]
        [Range(0f, 0.95f)] public float challengeStartingEffectChance = 0.30f;

        [Tooltip("Effect-bearing piece chance in the final challenge band.")]
        [Range(0f, 0.95f)] public float challengeFinalEffectChance = 0.95f;

        [Tooltip("Hard-mode special template unlocks are compressed to fit 300m. 2x maps 400/500m to 200/250m.")]
        [Min(1f)] public float challengeSpecialUnlockMultiplier = 2f;

        [Header("Hard challenge / C deletion cooldown")]
        [Tooltip("C cooldown after deleting a pinned normal piece in hard mode.")]
        [Min(0f)] public float challengeNormalBreakCooldownSeconds = 0.5f;

        [Tooltip("C cooldown after deleting a pinned Functional or Special piece in hard mode.")]
        [Min(0f)] public float challengeEffectBreakCooldownSeconds = 3f;

        [Tooltip("Multipliers for C cooldown at ability Lv1/Lv2/Lv3: 100%, 70%, 30%.")]
        public SisyFloatTier breakCooldownMultipliers = new SisyFloatTier(1f, 0.7f, 0.3f);

        [Header("Anti-cheese: side wall camping")]
        [Tooltip("Distance inward from either side wall that counts as the wall-camping strip.")]
        [Min(0.1f)] public float wallCheeseNearWallDistance = 2f;

        [Tooltip("Continuous seconds inside one wall strip before the fist appears.")]
        [Min(1f)] public float wallCheesePunishSeconds = 30f;

        [Tooltip("Approximate uncontrolled travel time used to launch the player toward world center.")]
        [Min(0.1f)] public float wallCheesePunchTravelSeconds = 0.65f;

        [Tooltip("Minimum upward velocity added to the anti-cheese punch.")]
        [Min(0f)] public float wallCheesePunchUpwardSpeed = 4.5f;

        [Header("Player base stats")]
        [Min(0.5f)] public float runSpeed = 5.2f;
        [Min(1f)] public float baseJumpSpeed = 10.6f;
        [Min(1f)] public float riseAcceleration = 20f;
        [Tooltip("Player descent gravity, independent of falling pieces. Defaults preserve v0.5 feel.")]
        [Min(1f)] public float easyPlayerFallGravity = 21f * 1.08f;
        [Min(1f)] public float hardPlayerFallGravity = 29f * 1.08f;
        [Min(1f)] public float normalTerminalSpeed = 13f;
        [Range(0f, 0.5f)] public float coyoteSeconds = 0.11f;
        [Range(0f, 0.5f)] public float jumpBufferSeconds = 0.13f;
        [Range(0.02f, 0.20f)] public float groundProbeDistance = 0.10f;
        public bool sCancelsUpwardMomentum = true;

        [Header("Ability tiers: Initial / Upgraded / Final")]
        [Tooltip("Maximum slope angle that can be used as jump support.")]
        public SisyFloatTier slopeGripDegrees = new SisyFloatTier(55f, 70f, 89f);

        [Tooltip("Multiplier applied to the base jump speed.")]
        public SisyFloatTier jumpPowerMultipliers = new SisyFloatTier(1f, 1.10f, 1.20f);

        [Tooltip("Multiplier applied to horizontal acceleration/deceleration while airborne.")]
        public SisyFloatTier airControlMultipliers = new SisyFloatTier(0.75f, 0.90f, 1.05f);

        [Tooltip("Maximum number of pinned pieces kept at once.")]
        public SisyIntTier anchorCapacity = new SisyIntTier(12, 16, 20);

        [Tooltip("Gravity multiplier while holding fast fall.")]
        public SisyFloatTier fastFallGravityMultipliers = new SisyFloatTier(2f, 3f, 4f);

        [Tooltip("Terminal-speed multiplier while holding fast fall.")]
        public SisyFloatTier fastFallTerminalMultipliers = new SisyFloatTier(1.5f, 1.8f, 2.2f);

        [Tooltip("Gravity multiplier while holding Space/W/Up during descent.")]
        public SisyFloatTier slowDescentGravityMultipliers =
            new SisyFloatTier(0.684f, 0.495f, 0.34f);

        [Tooltip("Terminal-speed multiplier while holding Space/W/Up during descent.")]
        public SisyFloatTier slowDescentTerminalMultipliers =
            new SisyFloatTier(0.665f, 0.495f, 0.34f);

        [Tooltip("Full-strength Slow Descent duration and the duration of each linear fade to the next lower tier.")]
        [Min(0.1f)] public float slowDescentStageSeconds = 3f;

        [Header("Functional / special piece progression")]
        [Tooltip("Height span after the first rest station over which non-normal piece chance ramps up.")]
        [Min(1f)] public float nonNormalRampMeters = 90f;

        [Tooltip("Maximum Functional-piece share once the height ramp is complete. Zero before the first rest station.")]
        [Range(0f, 0.8f)] public float maxFunctionalPieceChance = 0.15f;

        [Tooltip("Special-piece share reached at the start of the long high-altitude ramp.")]
        [Range(0f, 0.5f)] public float maxSpecialPieceChance = 0.06f;

        [Tooltip("Height where the long Special-piece difficulty ramp begins.")]
        [Min(1f)] public float specialMainRampStartMeters = 70f;

        [Tooltip("Height where Special-piece share reaches its final cap.")]
        [Min(1f)] public float specialHellStartMeters = 600f;

        [Tooltip("Special-piece share from the hell-mode threshold onward.")]
        [Range(0f, 0.95f)] public float specialHellChance = 0.90f;

        [Tooltip("How long the temporary anchor remains usable after the player pins it.")]
        [Min(0.5f)] public float temporaryAnchorLifetimeSeconds = 5f;

        [Tooltip("Final warning duration before the temporary anchor is recycled.")]
        [Min(0.1f)] public float temporaryAnchorWarningSeconds = 2f;

        [Tooltip("Upward speed applied when the player lands on a pinned bounce piece.")]
        [Min(1f)] public float bouncePieceLaunchSpeed = 14.5f;

        [Tooltip("Slowest possible post-pin rotation speed of the rotating Special piece.")]
        [Min(1f)] public float rotatingSpecialMinDegreesPerSecond = 18f;

        [Tooltip("Fastest possible post-pin rotation speed of the rotating Special piece.")]
        [Min(1f)] public float rotatingSpecialMaxDegreesPerSecond = 130f;

        [Tooltip("Seconds between pinning a Bomb Anchor and detonation.")]
        [Min(0.1f)] public float bombAnchorFuseSeconds = 3f;

        [Tooltip("Final flashing warning window before a Bomb Anchor detonates.")]
        [Min(0.05f)] public float bombAnchorWarningSeconds = 1f;

        [Tooltip("World-space blast radius of a Bomb Anchor.")]
        [Min(0.1f)] public float bombAnchorExplosionRadius = 2.8f;

        [Tooltip("Velocity kick applied to the player when caught in a Bomb Anchor blast.")]
        [Min(0f)] public float bombAnchorPlayerKnockbackSpeed = 11f;

        [Tooltip("Slowest horizontal speed rolled when a Moving Anchor is pinned.")]
        [Min(0.05f)] public float movingSpecialMinSpeed = 0.75f;

        [Tooltip("Fastest horizontal speed rolled when a Moving Anchor is pinned.")]
        [Min(0.05f)] public float movingSpecialMaxSpeed = 2.8f;

        [Tooltip("Maximum horizontal distance a Moving Anchor travels from its pinned position before reversing.")]
        [Min(0.1f)] public float movingSpecialTravelDistance = 2.6f;

        [Tooltip("How long a Phase Anchor stays fully solid after each return.")]
        [Min(0.1f)] public float phaseSpecialSolidSeconds = 3f;

        [Tooltip("Visible warning duration before a Phase Anchor becomes intangible.")]
        [Min(0.05f)] public float phaseSpecialWarningSeconds = 1f;

        [Tooltip("How long a Phase Anchor has no collision before returning.")]
        [Min(0.1f)] public float phaseSpecialIntangibleSeconds = 1.5f;

        [Tooltip("Minimum possible Magnet field radius; a new radius is rolled when pinned.")]
        [Min(0.1f)] public float magnetSpecialMinRadius = 3f;
        [Tooltip("Maximum possible Magnet field radius (independent of game mode).")]
        [Min(0.1f)] public float magnetSpecialRadius = 8f;

        [Tooltip("Strength of each Magnet pull, expressed as acceleration for a 0.2-second pulse.")]
        [Min(0.1f)] public float magnetSpecialAcceleration = 22f;

        [Tooltip("Seconds between Magnet attraction pulses, shared by Test and Challenge modes.")]
        [Min(0.1f)] public float magnetSpecialPulseIntervalSeconds = 1.3f;

        [Tooltip("How many Magnet or Repulsor pulses a pinned field may emit before becoming inert.")]
        [Min(1)] public int radialSpecialMaxPulses = 7;

        [Tooltip("Player attraction as a fraction of the magnet acceleration (same in all modes).")]
        [Range(0f, 2f)] public float magnetSpecialPlayerForceMultiplier = 0.75f;

        [Tooltip("Minimum possible Repulsor field radius; a new radius is rolled when pinned.")]
        [Min(0.1f)] public float repulsorSpecialMinRadius = 3f;
        [Tooltip("Maximum possible Repulsor field radius (independent of game mode).")]
        [Min(0.1f)] public float repulsorSpecialRadius = 8f;

        [Tooltip("Seconds between Repulsor Anchor pulses.")]
        [Min(0.1f)] public float repulsorSpecialPulseIntervalSeconds = 1.2f;

        [Tooltip("Velocity impulse applied away from a Repulsor Anchor to nearby falling pieces.")]
        [Min(0.1f)] public float repulsorSpecialImpulse = 9.625f;

        [Tooltip("Player knockback as a fraction of the block impulse (same in all modes).")]
        [Range(0f, 2f)] public float repulsorSpecialPlayerImpulseMultiplier = 0.8f;

        [Tooltip("Pinned pieces drift outward continuously while inside a Repulsor field (world units per second). Identical in both modes.")]
        [Min(0f)] public float repulsorSpecialPinnedPushSpeed = 1.386f;

        [Tooltip("Minimum player height at which autonomous Jester Bombs may enter the Special pool.")]
        [Min(1f)] public float jesterSpecialMinHeightMeters = 400f;

        [Tooltip("Shortest autonomous Jester Bomb fuse rolled when it spawns.")]
        [Min(0.1f)] public float jesterSpecialMinFuseSeconds = 5f;

        [Tooltip("Longest autonomous Jester Bomb fuse rolled when it spawns.")]
        [Min(0.1f)] public float jesterSpecialMaxFuseSeconds = 12f;

        [Tooltip("Final flashing warning window before a Jester Bomb detonates.")]
        [Min(0.05f)] public float jesterSpecialWarningSeconds = 0.8f;

        [Tooltip("World-space blast radius of a Jester Bomb.")]
        [Min(0.1f)] public float jesterSpecialExplosionRadius = 3.2f;

        [Tooltip("Velocity kick applied to the player when caught in a Jester Bomb blast.")]
        [Min(0f)] public float jesterSpecialPlayerKnockbackSpeed = 12f;

        [Tooltip("Minimum player height at which Corrupt Anchors may enter the Special pool.")]
        [Min(1f)] public float corruptSpecialMinHeightMeters = 500f;

        [Tooltip("World-space infection radius of a pinned Corrupt Anchor.")]
        [Min(0.1f)] public float corruptSpecialRadius = 4.5f;

        [Tooltip("Seconds between Corrupt Anchor infection pulses.")]
        [Min(0.1f)] public float corruptSpecialPulseIntervalSeconds = 2.5f;

        [Tooltip("How long an infected pinned piece rotates before freezing at its new angle.")]
        [Min(0.1f)] public float corruptSpecialDurationSeconds = 4f;

        [Tooltip("Rotation speed applied to an infected pinned piece.")]
        [Min(1f)] public float corruptSpecialDegreesPerSecond = 75f;

        [Header("Piece management")]
        [Range(1, 40)] public int maxFalling = 12;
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
            boxGravity = gravity;
            boxTerminalSpeed = speed;
            spawnIntervalMin = intervalMin;
            spawnIntervalMax = intervalMax;
            boxSizeMin = sizeMin;
            boxSizeMax = sizeMax;
        }
    }
}
