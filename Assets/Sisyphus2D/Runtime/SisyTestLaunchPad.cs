using UnityEngine;

namespace Sisyphus2D
{
    // Test-only launch pad for repeatedly exercising high-altitude recovery.
    // It launches the player high enough to gain launchHeightMeters before gravity wins.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SisyTestLaunchPad : MonoBehaviour
    {
        [Min(1f)] public float launchHeightMeters = 700f;
        [Min(0f)] public float retriggerCooldownSeconds = 0.35f;

        private BoxCollider2D padCollider;
        private float cooldownRemaining;

        void Awake()
        {
            padCollider = GetComponent<BoxCollider2D>();
        }

        void FixedUpdate()
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.fixedDeltaTime);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (cooldownRemaining > 0f || collision == null || collision.gameObject == null)
                return;

            SisyPlayer player = collision.gameObject.GetComponent<SisyPlayer>();
            if (player == null || player.Hitbox == null || padCollider == null)
                return;

            // Only launch when the player actually lands on the top surface.
            // Brushing the side of the pad should not fire it.
            float padTop = padCollider.bounds.max.y;
            float playerBottom = player.Hitbox.bounds.min.y;
            if (playerBottom < padTop - 0.18f)
                return;

            player.LaunchUpToHeightMeters(launchHeightMeters);
            cooldownRemaining = retriggerCooldownSeconds;
        }
    }
}
