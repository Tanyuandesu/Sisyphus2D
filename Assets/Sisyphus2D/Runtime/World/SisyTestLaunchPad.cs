using UnityEngine;

namespace Sisyphus2D
{
    // Test-only launch pad for repeatedly exercising high-altitude movement and recovery.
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

            // Only fire when the player lands on the top surface.
            float padTop = padCollider.bounds.max.y;
            float playerBottom = player.Hitbox.bounds.min.y;
            if (playerBottom < padTop - 0.18f)
                return;

            player.LaunchUpToHeightMeters(launchHeightMeters);
            cooldownRemaining = retriggerCooldownSeconds;
        }
    }

    public static class SisyTestLaunchPadFactory
    {
        public const float DefaultLaunchHeightMeters = 700f;

        public static SisyTestLaunchPad Create(
            Transform parent,
            SisyGameConfig config,
            float launchHeightMeters = DefaultLaunchHeightMeters)
        {
            if (config == null) return null;

            float x = -Mathf.Min(6f, config.worldWidth * 0.25f);

            GameObject pad = new GameObject(
                "TEST LAUNCH PAD  /  +" + launchHeightMeters.ToString("0") + "m apex");

            if (parent != null)
                pad.transform.SetParent(parent, false);

            pad.transform.position = new Vector3(x, 0.18f, 0f);
            pad.transform.localScale = new Vector3(3.2f, 0.36f, 1f);

            SpriteRenderer sr = pad.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.35f, 1f, 0.48f);
            sr.sortingOrder = 3;

            SisyPaint paint = pad.AddComponent<SisyPaint>();
            paint.tint = sr.color;

            BoxCollider2D collider = pad.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = false;

            pad.AddComponent<SisyGround>();

            SisyTestLaunchPad launcher = pad.AddComponent<SisyTestLaunchPad>();
            launcher.launchHeightMeters = launchHeightMeters;
            launcher.retriggerCooldownSeconds = 0.35f;
            return launcher;
        }
    }
}
