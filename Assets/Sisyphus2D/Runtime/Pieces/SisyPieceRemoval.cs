using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    // C-key rules only: choose a target, recycle it through its owner, then
    // start a cooldown. Spawning, pooling and capacity remain in SisySpawner.
    public sealed class SisyPieceRemoval
    {
        private float nextAllowedAt;
        private float lastCooldownSeconds;

        public float Remaining(SisyGameSession session)
        {
            // Time.time is scaled, so system pause freezes the same clock
            // used by both the removal action and the overhead HUD bar.
            return session != null && session.IsChallenge
                ? Mathf.Max(0f, nextAllowedAt - Time.time) : 0f;
        }

        public float Progress(SisyGameSession session)
        {
            float remaining = Remaining(session);
            return remaining <= 0f || lastCooldownSeconds <= 0f
                ? 1f : Mathf.Clamp01(1f - remaining / lastCooldownSeconds);
        }

        public FallingPiece FindTarget(
            IReadOnlyList<FallingPiece> pinned, SisyPlayer player)
        {
            if (player == null || player.Hitbox == null || !player.Hitbox.enabled)
                return null;

            FallingPiece choice = null;
            float best = float.PositiveInfinity;
            foreach (FallingPiece piece in pinned)
            {
                if (piece == null || !piece.IsActive || !piece.IsPinned ||
                    piece.Hitbox == null || !piece.Hitbox.enabled ||
                    !piece.gameObject.activeInHierarchy)
                    continue;

                // Eligibility is collider distance; ranking is center distance.
                // Do not substitute a center-radius check for the first test.
                if (player.Hitbox.Distance(piece.Hitbox).distance > 0.30f)
                    continue;
                float distance = (player.transform.position - piece.transform.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    choice = piece;
                }
            }
            return choice;
        }

        public static float CalculateCooldownSeconds(
            SisyGameConfig config, SisyPieceRole role, float multiplier)
        {
            if (config == null) return 0f;
            float seconds = role == SisyPieceRole.Normal
                ? config.challengeNormalBreakCooldownSeconds
                : config.challengeEffectBreakCooldownSeconds;
            return Mathf.Max(0f, seconds) * Mathf.Clamp(multiplier, 0f, 1f);
        }

        public bool TryBreak(SisyGameSession session, IReadOnlyList<FallingPiece> pinned,
            SisyPlayer player, ISisyPieceOwner owner)
        {
            if (Remaining(session) > 0f) return false;
            FallingPiece choice = FindTarget(pinned, player);
            if (choice == null) return false;

            // Recycling can reset identity; capture the role first.
            SisyPieceRole role = choice.Role;
            owner.Recycle(choice);
            if (session != null && session.IsChallenge && session.config != null)
            {
                float multiplier = session.PlayerStats != null
                    ? session.PlayerStats.BreakCooldownMultiplier : 1f;
                lastCooldownSeconds = CalculateCooldownSeconds(session.config, role, multiplier);
                nextAllowedAt = Time.time + lastCooldownSeconds;
            }
            return true;
        }
    }
}
