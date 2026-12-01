using UnityEngine;

namespace Sisyphus2D
{
    // Second functional piece: once pinned, landing on its upper surface launches
    // the player upward. It remains a normal pinned platform between bounces.
    public sealed class SisyBounceFeature : SisyPieceFeature
    {
        [Min(1f)] public float launchSpeed = 14.5f;

        private FallingPiece owner;
        private bool contactLatched;

        public override void OnRented(FallingPiece piece)
        {
            owner = piece;
            contactLatched = false;
            SetColor(piece, new Color(0.92f, 0.42f, 0.88f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            owner = piece;
            contactLatched = false;
            SetColor(piece, new Color(1f, 0.56f, 0.92f));
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            owner = null;
            contactLatched = false;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            TryBounce(collision);
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            // Also check Stay because FallingPiece and this feature may receive the
            // first collision callback in either order. If Pin happens first, Enter
            // works; otherwise Stay handles the next physics step.
            TryBounce(collision);
        }

        void OnCollisionExit2D(Collision2D collision)
        {
            if (FindPlayer(collision) != null)
                contactLatched = false;
        }

        private void TryBounce(Collision2D collision)
        {
            if (contactLatched || owner == null || !owner.IsActive || !owner.IsPinned)
                return;

            SisyPlayer player = FindPlayer(collision);
            if (player == null || player.Hitbox == null || owner.Hitbox == null)
                return;

            Bounds pad = owner.Hitbox.bounds;
            Bounds actor = player.Hitbox.bounds;
            float horizontalOverlap =
                Mathf.Min(actor.max.x, pad.max.x) - Mathf.Max(actor.min.x, pad.min.x);

            bool playerAbove = actor.center.y > pad.center.y;
            bool feetNearTop = actor.min.y >= pad.max.y - 0.16f &&
                               actor.min.y <= pad.max.y + 0.22f;

            if (horizontalOverlap <= 0.03f || !playerAbove || !feetNearTop)
                return;

            // Do not catch a player already travelling upward past the surface.
            if (player.VerticalSpeed > 0.5f)
                return;

            contactLatched = true;
            player.LaunchUpward(launchSpeed);
        }

        private static SisyPlayer FindPlayer(Collision2D collision)
        {
            if (collision == null) return null;

            SisyPlayer player = collision.collider != null
                ? collision.collider.GetComponent<SisyPlayer>()
                : null;

            if (player == null && collision.otherCollider != null)
                player = collision.otherCollider.GetComponent<SisyPlayer>();

            return player;
        }

        private static void SetColor(FallingPiece piece, Color color)
        {
            if (piece == null) return;
            SpriteRenderer renderer = piece.visual != null
                ? piece.visual
                : piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
                SisyPixelPieceArt.SetTint(renderer, color);
        }
    }
}
