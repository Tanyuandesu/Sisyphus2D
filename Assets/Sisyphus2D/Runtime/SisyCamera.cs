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
        private Camera cam;

        void Awake() { cam = GetComponent<Camera>(); }

        void LateUpdate()
        {
            if (target == null || config == null) return;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float clampRange = Mathf.Max(0f, config.worldWidth * 0.5f - halfW);
            float x = Mathf.Clamp(target.transform.position.x, -clampRange, clampRange);
            // Character remains at roughly 25% of viewport height as the ascent progresses.
            float y = Mathf.Max(4f, target.transform.position.y + halfH * 0.5f);
            Vector3 v = transform.position;
            v.x = Mathf.Lerp(v.x, x, 1f - Mathf.Exp(-horizontalFollowSpeed * Time.unscaledDeltaTime));
            v.y = Mathf.Lerp(v.y, y, 1f - Mathf.Exp(-verticalFollowSpeed * Time.unscaledDeltaTime));
            transform.position = v;
        }
    }
}
