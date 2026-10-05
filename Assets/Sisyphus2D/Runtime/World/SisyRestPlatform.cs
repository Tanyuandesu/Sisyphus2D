using UnityEngine;

namespace Sisyphus2D
{
    // Confirms a real landing on the one-way rest floor.
    // Landing begins rest. The next fresh jump resumes piece rain.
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
                station.ConfirmPlayerLeftFloor(player);
        }

        private void ConfirmLanding(Collision2D collision)
        {
            if (station == null || collision == null) return;

            SisyPlayer player = collision.gameObject != null
                ? collision.gameObject.GetComponent<SisyPlayer>()
                : null;

            if (player == null) return;

            if (station.supportCollider == null) return;
            float top = station.supportCollider.bounds.max.y;
            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);
                if (Mathf.Abs(contact.point.y - top) > 0.08f || Mathf.Abs(contact.normal.y) < 0.5f) continue;
                station.ConfirmPlayerLanded(player);
                return;
            }
        }
    }
}
