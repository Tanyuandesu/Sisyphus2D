using UnityEngine;

namespace Sisyphus2D
{
    public static class SisyWorldGeometry
    {
        // One-time compatibility lookup for scenes generated before explicit bounds references.
        public static Collider2D FindGround()
        {
            Collider2D lowest = null;
            foreach (var ground in Object.FindObjectsByType<SisyGround>(FindObjectsSortMode.None))
            {
                if (ground.GetComponentInParent<SisyRestStation>() != null) continue;
                var collider = ground.GetComponent<Collider2D>();
                if (collider != null && (lowest == null || collider.bounds.center.y < lowest.bounds.center.y))
                    lowest = collider;
            }
            return lowest;
        }
    }
}
