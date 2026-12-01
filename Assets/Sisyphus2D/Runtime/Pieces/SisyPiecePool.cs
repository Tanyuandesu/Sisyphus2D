using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    public sealed class SisyPiecePool
    {
        private readonly Dictionary<FallingPiece, Queue<FallingPiece>> free =
            new Dictionary<FallingPiece, Queue<FallingPiece>>();

        public FallingPiece Rent(FallingPiece prefab, Vector2 position, float degrees, Transform parent)
        {
            Queue<FallingPiece> queue = GetPool(prefab);
            while (queue.Count > 0)
            {
                var cached = queue.Dequeue();
                if (cached != null) return cached;
            }
            var piece = Object.Instantiate(prefab, new Vector3(position.x, position.y, 0f),
                Quaternion.Euler(0f, 0f, degrees), parent);
            piece.gameObject.SetActive(false);
            return piece;
        }

        public void Return(FallingPiece piece, FallingPiece fallback)
        {
            var source = piece.PoolSource != null ? piece.PoolSource : fallback;
            piece.ReturnToPool();
            if (source != null) GetPool(source).Enqueue(piece);
            else Object.Destroy(piece.gameObject);
        }

        private Queue<FallingPiece> GetPool(FallingPiece prefab)
        {
            Queue<FallingPiece> queue;
            if (!free.TryGetValue(prefab, out queue))
            {
                queue = new Queue<FallingPiece>(12);
                free.Add(prefab, queue);
            }
            return queue;
        }
    }
}
