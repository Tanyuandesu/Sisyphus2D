using UnityEngine;

namespace Sisyphus2D
{
    // Single-use white-box rest station trigger.
    // Entering pauses piece rain and clears active falling pieces.
    // Climbing above the station resumes the next segment.
    public sealed class SisyRestStation : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;
        public float stationHeightWorld;
        public float resumeHeightWorld = 2.5f;

        public bool HasBeenVisited { get; private set; }
        public bool IsActiveRest { get; private set; }

        void Update()
        {
            if (!IsActiveRest || session == null || player == null) return;

            if (player.transform.position.y >= stationHeightWorld + resumeHeightWorld)
            {
                IsActiveRest = false;
                session.EndRest();
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (HasBeenVisited || session == null || player == null) return;

            SisyPlayer enteringPlayer = other.GetComponent<SisyPlayer>();
            if (enteringPlayer == null || enteringPlayer != player) return;

            HasBeenVisited = true;
            IsActiveRest = true;
            session.BeginRest();
        }
    }
}
