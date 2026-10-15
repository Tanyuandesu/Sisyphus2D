using UnityEngine;

namespace Sisyphus2D
{
    // A non-interactive white uppercase "C" previews the exact pinned piece
    // that pressing C would recycle. Uses the same selection as BreakNearest.
    [RequireComponent(typeof(TextMesh))]
    public sealed class SisyBreakTargetIndicator : MonoBehaviour
    {
        public SisyGameSession session;
        public SisySpawner spawner;
        public SisyPlayer player;

        [Tooltip("Compact target mark, roughly smaller than the prototype character's head.")]
        [Range(0.05f, 0.25f)]
        public float letterSize = 0.07f;

        public FallingPiece CurrentTarget { get; private set; }

        private TextMesh label;
        private MeshRenderer labelRenderer;

        void Awake()
        {
            label = GetComponent<TextMesh>();
            labelRenderer = GetComponent<MeshRenderer>();

            label.text = "C";
            label.color = Color.white;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = 64;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = Mathf.Clamp(letterSize, 0.05f, 0.25f);

            // Older manually-authored indicators may still have a dot renderer.
            // Never show both the obsolete dot and the new letter.
            SpriteRenderer oldDot = GetComponent<SpriteRenderer>();
            if (oldDot != null)
                oldDot.enabled = false;

            if (labelRenderer != null)
                labelRenderer.enabled = false;
        }

        void LateUpdate()
        {
            Refresh();
        }

        // One shared targeting rule drives both the visible C and C-key deletion.
        public void Refresh()
        {
            if (label == null)
                label = GetComponent<TextMesh>();
            if (labelRenderer == null)
                labelRenderer = GetComponent<MeshRenderer>();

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
                spawner != null && spawner.BreakReady && player != null
                ? spawner.FindNearestBreakable(player)
                : null;

            if (CurrentTarget == null)
            {
                if (labelRenderer != null)
                    labelRenderer.enabled = false;
                return;
            }

            Vector3 center = CurrentTarget.Hitbox.bounds.center;
            transform.position = new Vector3(center.x, center.y, -0.5f);
            transform.localScale = Vector3.one;
            label.characterSize = Mathf.Clamp(letterSize, 0.05f, 0.25f);

            SpriteRenderer pieceRenderer = CurrentTarget.visual != null
                ? CurrentTarget.visual
                : CurrentTarget.GetComponentInChildren<SpriteRenderer>();
            if (labelRenderer != null)
            {
                if (pieceRenderer != null)
                {
                    labelRenderer.sortingLayerID = pieceRenderer.sortingLayerID;
                    labelRenderer.sortingOrder =
                        Mathf.Max(100, pieceRenderer.sortingOrder + 1);
                }

                labelRenderer.enabled = true;
            }
        }

        void OnDisable()
        {
            CurrentTarget = null;
            if (labelRenderer != null)
                labelRenderer.enabled = false;
        }
    }
}
