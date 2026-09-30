using UnityEngine;

namespace Sisyphus2D
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SisyPaint : MonoBehaviour
    {
        public Color tint = Color.white;
        void Awake() { SisyVisual.Setup(GetComponent<SpriteRenderer>(), tint, GetComponent<SpriteRenderer>().sortingOrder); }
    }

}
