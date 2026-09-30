using UnityEngine;

namespace Sisyphus2D
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SisyEye : MonoBehaviour
    {
        void Awake() { SisyVisual.Setup(GetComponent<SpriteRenderer>(), Color.white, 21); }
    }
}
