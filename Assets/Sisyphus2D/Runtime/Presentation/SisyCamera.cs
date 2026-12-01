using UnityEngine;

namespace Sisyphus2D
{
    [RequireComponent(typeof(Camera))]
    public sealed class SisyCamera : MonoBehaviour
    {
        public SisyPlayer target;
        public SisyGameConfig config;
        public Collider2D worldGround;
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

        void Start()
        {
            if (worldGround == null) worldGround = SisyWorldGeometry.FindGround();
        }

        void LateUpdate()
        {
            if (target == null || config == null) return;

            float dt = Time.unscaledDeltaTime;
            bool upHeld = target.input != null && target.input.UpHeld;

            if (upHeld)
                upHeldSeconds += dt;
            else
                upHeldSeconds = 0f;

            float targetLookDownBlend =
                upHeldSeconds >= lookDownHoldSeconds ? 1f : 0f;

            lookDownBlend = Mathf.Lerp(
                lookDownBlend,
                targetLookDownBlend,
                1f - Mathf.Exp(-lookDownShiftSpeed * dt));

            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float worldHalfWidth = worldGround != null
                ? worldGround.bounds.extents.x
                : config.worldWidth * 0.5f;
            float worldCenter = worldGround != null
                ? worldGround.bounds.center.x
                : 0f;
            float clampRange = Mathf.Max(0f, worldHalfWidth - halfW);
            float x = Mathf.Clamp(
                target.transform.position.x,
                worldCenter - clampRange,
                worldCenter + clampRange);

            // Normal framing keeps the player around 25% of viewport height.
            // Holding W/Up for 3 seconds lowers the camera framing so more of the
            // landing area below the player becomes visible.
            float normalOffset = halfH * 0.5f;
            float lookDownOffset = halfH * (1f - 2f * lookDownPlayerViewportY);
            float cameraOffset = Mathf.Lerp(
                normalOffset,
                lookDownOffset,
                lookDownBlend);

            float y = Mathf.Max(4f, target.transform.position.y + cameraOffset);

            Vector3 v = transform.position;
            v.x = Mathf.Lerp(
                v.x, x,
                1f - Mathf.Exp(-horizontalFollowSpeed * dt));
            v.y = Mathf.Lerp(
                v.y, y,
                1f - Mathf.Exp(-verticalFollowSpeed * dt));
            transform.position = v;
        }
    }
}
