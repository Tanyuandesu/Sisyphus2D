using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    // Shared explosion primitive for Bomb Anchor now and late-game autonomous bombs later.
    // The first bomb only destroys pinned construction pieces; future callers may opt into
    // affecting still-falling pieces as well.
    public static class SisyExplosion
    {
        public static int Detonate(
            Vector2 center,
            float radius,
            float playerKnockbackSpeed,
            bool affectUnpinnedPieces = false)
        {
            float safeRadius = Mathf.Max(0.05f, radius);
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, safeRadius);
            var pieces = new HashSet<FallingPiece>();
            SisyPlayer player = null;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null) continue;

                FallingPiece piece = hit.GetComponent<FallingPiece>();
                if (piece != null && piece.IsActive &&
                    (piece.IsPinned || affectUnpinnedPieces))
                {
                    pieces.Add(piece);
                }

                if (player == null)
                    player = hit.GetComponent<SisyPlayer>();
            }

            if (player != null && player.Hitbox != null && playerKnockbackSpeed > 0f)
            {
                Vector2 playerCenter = player.Hitbox.bounds.center;
                Vector2 away = playerCenter - center;
                if (away.sqrMagnitude < 0.0001f)
                    away = Vector2.up;

                // A slight upward bias keeps ground-level blasts from being swallowed by
                // horizontal contact friction while preserving the radial direction.
                Vector2 direction = (away.normalized + Vector2.up * 0.28f).normalized;
                player.ApplyExternalVelocity(direction * playerKnockbackSpeed);
            }

            int recycled = 0;
            foreach (FallingPiece piece in pieces)
            {
                if (piece == null || !piece.IsActive)
                    continue;

                piece.RecycleNow();
                recycled++;
            }

            return recycled;
        }
    }
}
