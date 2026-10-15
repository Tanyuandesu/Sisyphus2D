using System;
using UnityEngine;

namespace Sisyphus2D
{
    public enum SisyAbilityType
    {
        SlopeGrip = 0,
        JumpPower = 1,
        AirControl = 2,
        AnchorCapacity = 3,
        FastFall = 4,
        SlowDescent = 5,
        BreakCooldown = 6
    }

    [Serializable]
    public sealed class SisyFloatTier
    {
        public float initial;
        public float upgraded;
        public float finalValue;

        public SisyFloatTier(float initialValue, float upgradedValue, float finalTierValue)
        {
            initial = initialValue;
            upgraded = upgradedValue;
            finalValue = finalTierValue;
        }

        public float Get(int level)
        {
            switch (Mathf.Clamp(level, 0, 2))
            {
                case 1: return upgraded;
                case 2: return finalValue;
                default: return initial;
            }
        }
    }

    [Serializable]
    public sealed class SisyIntTier
    {
        public int initial;
        public int upgraded;
        public int finalValue;

        public SisyIntTier(int initialValue, int upgradedValue, int finalTierValue)
        {
            initial = initialValue;
            upgraded = upgradedValue;
            finalValue = finalTierValue;
        }

        public int Get(int level)
        {
            switch (Mathf.Clamp(level, 0, 2))
            {
                case 1: return upgraded;
                case 2: return finalValue;
                default: return initial;
            }
        }
    }

    // Runtime progression only. Future NPCs/events can upgrade one entry without touching player physics directly.
    public interface ISisyAbilityLevels
    {
        int slopeGrip { get; }
        int jumpPower { get; }
        int airControl { get; }
        int anchorCapacity { get; }
        int fastFall { get; }
        int slowDescent { get; }
        int breakCooldown { get; }
        int Get(SisyAbilityType ability);
    }

    [Serializable]
    public sealed class SisyAbilityLevels : ISisyAbilityLevels
    {
        public int slopeGrip { get; private set; }
        public int jumpPower { get; private set; }
        public int airControl { get; private set; }
        public int anchorCapacity { get; private set; }
        public int fastFall { get; private set; }
        public int slowDescent { get; private set; }
        public int breakCooldown { get; private set; }

        public int Get(SisyAbilityType ability)
        {
            switch (ability)
            {
                case SisyAbilityType.SlopeGrip: return slopeGrip;
                case SisyAbilityType.JumpPower: return jumpPower;
                case SisyAbilityType.AirControl: return airControl;
                case SisyAbilityType.AnchorCapacity: return anchorCapacity;
                case SisyAbilityType.FastFall: return fastFall;
                case SisyAbilityType.SlowDescent: return slowDescent;
                case SisyAbilityType.BreakCooldown: return breakCooldown;
                default: return 0;
            }
        }

        internal void Set(SisyAbilityType ability, int level)
        {
            int value = Mathf.Clamp(level, 0, 2);
            switch (ability)
            {
                case SisyAbilityType.SlopeGrip: slopeGrip = value; break;
                case SisyAbilityType.JumpPower: jumpPower = value; break;
                case SisyAbilityType.AirControl: airControl = value; break;
                case SisyAbilityType.AnchorCapacity: anchorCapacity = value; break;
                case SisyAbilityType.FastFall: fastFall = value; break;
                case SisyAbilityType.SlowDescent: slowDescent = value; break;
                case SisyAbilityType.BreakCooldown: breakCooldown = value; break;
            }
        }

        internal void SetAll(int level)
        {
            int value = Mathf.Clamp(level, 0, 2);
            slopeGrip = jumpPower = airControl = anchorCapacity = fastFall = slowDescent = breakCooldown = value;
        }
    }

    // The only player-facing values gameplay code should consume.
    // Base tuning lives in SisyGameConfig; ability levels are applied here.
    public sealed class SisyPlayerRuntimeStats
    {
        public float RunSpeed { get; private set; }
        public float JumpSpeed { get; private set; }
        public float AirControlMultiplier { get; private set; }
        public float MaxJumpableSlopeAngle { get; private set; }
        public int MaxPinned { get; private set; }
        public float FastFallGravityMultiplier { get; private set; }
        public float FastFallTerminalMultiplier { get; private set; }
        public float SlowDescentGravityMultiplier { get; private set; }
        public float SlowDescentTerminalMultiplier { get; private set; }
        public float BreakCooldownMultiplier { get; private set; }

        internal void Rebuild(SisyGameConfig config, ISisyAbilityLevels levels)
        {
            if (config == null || levels == null) return;

            RunSpeed = config.runSpeed;
            JumpSpeed = config.baseJumpSpeed * config.jumpPowerMultipliers.Get(levels.jumpPower);
            AirControlMultiplier = config.airControlMultipliers.Get(levels.airControl);
            MaxJumpableSlopeAngle = Mathf.Clamp(
                config.slopeGripDegrees.Get(levels.slopeGrip), 0f, 89f);
            MaxPinned = Mathf.Clamp(
                config.anchorCapacity.Get(levels.anchorCapacity), 1, 40);
            FastFallGravityMultiplier = Mathf.Max(
                1f, config.fastFallGravityMultipliers.Get(levels.fastFall));
            FastFallTerminalMultiplier = Mathf.Max(
                1f, config.fastFallTerminalMultipliers.Get(levels.fastFall));
            SlowDescentGravityMultiplier = Mathf.Clamp(
                config.slowDescentGravityMultipliers.Get(levels.slowDescent), 0.05f, 1f);
            SlowDescentTerminalMultiplier = Mathf.Clamp(
                config.slowDescentTerminalMultipliers.Get(levels.slowDescent), 0.05f, 1f);
            BreakCooldownMultiplier = Mathf.Clamp(
                config.breakCooldownMultipliers.Get(levels.breakCooldown), 0.05f, 1f);
        }
    }
}
