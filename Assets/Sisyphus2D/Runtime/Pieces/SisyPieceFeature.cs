using UnityEngine;

namespace Sisyphus2D
{
    // Extension point for v0.6 functional/special pieces.
    // Concrete features react to the pooled piece lifecycle without adding
    // type-specific branches to FallingPiece or SisySpawner.
    public abstract class SisyPieceFeature : MonoBehaviour
    {
        public virtual void OnRented(FallingPiece piece) { }
        public virtual void OnPinned(FallingPiece piece) { }
        public virtual void OnTick(FallingPiece piece, float dt) { }
        public virtual void OnReturnedToPool(FallingPiece piece) { }
    }
}
