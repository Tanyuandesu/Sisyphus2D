using UnityEngine;

namespace Sisyphus2D
{
    // Confirms a real landing on the one-way rest floor.
    // Landing only arms the station. Rest begins on the player's first jump afterward.
    public sealed class SisyRestPlatform : MonoBehaviour
    {
        public SisyRestStation station;

        void OnCollisionEnter2D(Collision2D collision)
        {
            ConfirmLanding(collision);
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            ConfirmLanding(collision);
        }

        void OnCollisionExit2D(Collision2D collision)
        {
            if (station == null || collision == null) return;

            SisyPlayer player = collision.gameObject != null
                ? collision.gameObject.GetComponent<SisyPlayer>()
                : null;

            if (player != null)
                player.ClearRestPlatformLanding(station);
        }

        private void ConfirmLanding(Collision2D collision)
        {
            if (station == null || collision == null) return;

            SisyPlayer player = collision.gameObject != null
                ? collision.gameObject.GetComponent<SisyPlayer>()
                : null;

            if (player == null) return;

            // Because this is a one-way platform, an active collision here means the player
            // is physically supported by the floor rather than merely overlapping the station.
            player.ConfirmRestPlatformLanding(station);
            station.ConfirmPlayerLanded(player);
        }
    }
}
