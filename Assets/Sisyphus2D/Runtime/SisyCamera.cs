using UnityEngine;

namespace Sisyphus2D
{
    [RequireComponent(typeof(Camera))]
    public sealed class SisyCamera : MonoBehaviour
    {
        public SisyPlayer target;
        public SisyGameConfig config;
        [Min(0.1f)] public float verticalFollowSpeed = 3.3f;
        [Min(0.1f)] public float horizontalFollowSpeed = 4.5f;

        [Header("Hold Up camera look-down")]
        [Min(0.1f)] public float lookDownHoldSeconds = 3f;
        [Range(0.50f, 0.75f)] public float lookDownPlayerViewportY = 0.58f;
        [Min(0.1f)] public float lookDownShiftSpeed = 2.4f;

        private Camera cam;
        private float upHeldSeconds;
        private float lookDownBlend;

        public bool LookDownActive { get { return lookDownBlend > 0.01f; } }

        void Awake() { cam = GetComponent<Camera>(); }

        void LateUpdate()
        {
            if (target == null || config == null) return;

            float dt = Time.unscaledDeltaTime;
            bool upHeld = target.input != null && target.input.UpHeld;

            if (upHeld)
                upHeldSeconds += dt;
            else
                upHeldSeconds = 0f;

            float targetLookDownBlend = upHeldSeconds >= lookDownHoldSeconds ? 1f : 0f;
            lookDownBlend = Mathf.Lerp(
                lookDownBlend,
                targetLookDownBlend,
                1f - Mathf.Exp(-lookDownShiftSpeed * dt));

            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float clampRange = Mathf.Max(0f, config.worldWidth * 0.5f - halfW);
            float x = Mathf.Clamp(target.transform.position.x, -clampRange, clampRange);

            // Normal framing keeps the player around 25% of viewport height.
            // After holding Up for 3 seconds, the camera shifts downward so the player
            // sits slightly above the horizontal midpoint, exposing more landing space below.
            float normalOffset = halfH * 0.5f;
            float lookDownOffset = halfH * (1f - 2f * lookDownPlayerViewportY);
            float cameraOffset = Mathf.Lerp(normalOffset, lookDownOffset, lookDownBlend);
            float y = Mathf.Max(4f, target.transform.position.y + cameraOffset);

            Vector3 v = transform.position;
            v.x = Mathf.Lerp(v.x, x, 1f - Mathf.Exp(-horizontalFollowSpeed * dt));
            v.y = Mathf.Lerp(v.y, y, 1f - Mathf.Exp(-verticalFollowSpeed * dt));
            transform.position = v;
        }
    }
}
