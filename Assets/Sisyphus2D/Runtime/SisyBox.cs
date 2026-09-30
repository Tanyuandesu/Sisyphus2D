using UnityEngine;

namespace Sisyphus2D
{
    // Legacy square piece kept for prefab/scene compatibility.
    // New shapes should inherit FallingPiece directly with their own Collider2D.
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class SisyBox : FallingPiece
    {
    }
}
