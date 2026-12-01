using UnityEngine;

namespace Sisyphus2D
{
    // Scene compatibility and NPC placement are separate from the rest lifecycle.
    public sealed class SisyRestNpc : MonoBehaviour
    {
        private SisyRestStation station;

        public void Initialize(SisyRestStation source)
        {
            if (station != null) station.Landed -= PositionNearPlayer;
            station = source;
            if (station == null) return;
            if (GetComponentInChildren<SisyNpc>(true) == null)
                SisyNpcFactory.CreateRestNpc(transform, station.session, station.player);
            station.RefreshFadeRenderers();
            station.Landed += PositionNearPlayer;
        }

        void OnEnable()
        {
            if (station != null)
            {
                station.Landed -= PositionNearPlayer;
                station.Landed += PositionNearPlayer;
            }
        }

        void OnDisable()
        {
            if (station != null) station.Landed -= PositionNearPlayer;
        }

        private void PositionNearPlayer()
        {
            if (station == null || station.player == null) return;
            var npc = GetComponentInChildren<SisyNpc>(true);
            if (npc == null) return;
            Vector3 localPlayer = transform.InverseTransformPoint(station.player.transform.position);
            float desiredX = localPlayer.x + (localPlayer.x >= 0f ? -1.5f : 1.5f);
            float halfWidth = station.session.config.worldWidth * 0.5f - 1f;
            if (station.supportCollider != null)
            {
                var bounds = station.supportCollider.bounds;
                float left = transform.InverseTransformPoint(bounds.min).x + 1f;
                float right = transform.InverseTransformPoint(bounds.max).x - 1f;
                desiredX = Mathf.Clamp(desiredX, left, right);
            }
            else desiredX = Mathf.Clamp(desiredX, -halfWidth, halfWidth);
            npc.transform.localPosition = new Vector3(desiredX, 0.95f, 0f);
        }
    }
}
