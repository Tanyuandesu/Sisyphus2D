using UnityEngine;

namespace Sisyphus2D
{
    // A single non-interactive white dot previews the exact pinned piece
    // that pressing C would recycle. No marker is drawn without a valid target.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SisyBreakTargetIndicator : MonoBehaviour
    {
        public SisyGameSession session;
        public SisySpawner spawner;
        public SisyPlayer player;

        [Range(0.08f, 0.35f)]
        public float dotDiameter = 0.18f;

        public FallingPiece CurrentTarget { get; private set; }

        private SpriteRenderer dot;

        void Awake()
        {
            dot = GetComponent<SpriteRenderer>();
            SisyVisual.SetupPieceShape(
                dot, SisyPieceShape.Circle, Color.white, 100);
            dot.color = Color.white;
            dot.enabled = false;
        }

        void LateUpdate()
        {
            Refresh();
        }

        // Public so the identical target-preview behavior can be tested
        // without relying on Unity's frame ordering.
        public void Refresh()
        {
            if (dot == null)
                dot = GetComponent<SpriteRenderer>();

            if (session == null)
                session = FindFirstObjectByType<SisyGameSession>();
            if (session != null)
            {
                if (spawner == null)
                    spawner = session.spawner;
                if (player == null)
                    player = session.player;
            }

            CurrentTarget = session != null && session.IsPlaying &&
                spawner != null && player != null
                ? spawner.FindNearestBreakable(player)
                : null;

            if (CurrentTarget == null)
            {
                dot.enabled = false;
                return;
            }

            Vector3 center = CurrentTarget.Hitbox.bounds.center;
            transform.position = new Vector3(center.x, center.y, -0.5f);
            transform.localScale = Vector3.one * Mathf.Clamp(
                dotDiameter, 0.08f, 0.35f);

            // Follow a custom piece's sorting layer if present; the white
            // point stays above its own sprite and neighboring prototype pieces.
            SpriteRenderer pieceRenderer = CurrentTarget.visual != null
                ? CurrentTarget.visual
                : CurrentTarget.GetComponentInChildren<SpriteRenderer>();
            if (pieceRenderer != null)
            {
                dot.sortingLayerID = pieceRenderer.sortingLayerID;
                dot.sortingOrder = Mathf.Max(100, pieceRenderer.sortingOrder + 1);
            }

            dot.enabled = true;
        }

        void OnDisable()
        {
            CurrentTarget = null;
            if (dot != null)
                dot.enabled = false;
        }
    }
}
