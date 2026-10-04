using UnityEngine;

namespace Sisyphus2D
{
    // Confirms that the player has actually landed on the rest floor.
    // Rest does not begin from proximity or trigger overlap.
    public sealed class SisyRestPlatform : MonoBehaviour
    {
        public SisyRestStation station;

        void OnCollisionEnter2D(Collision2D collision)
        {
            TryConfirm(collision);
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            TryConfirm(collision);
        }

        private void TryConfirm(Collision2D collision)
        {
            if (station == null || collision == null) return;

            SisyPlayer player = collision.gameObject != null
                ? collision.gameObject.GetComponent<SisyPlayer>()
                : null;

            if (player == null) return;

            // The platform uses a one-way effector, so a valid collision means the player
            // is physically supported by the rest floor rather than merely overlapping it.
            station.ConfirmPlayerStanding(player);
        }
    }
}
