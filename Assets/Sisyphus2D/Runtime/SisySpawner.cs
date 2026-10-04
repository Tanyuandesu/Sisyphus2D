using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Sisyphus2D
{
    [System.Serializable]
    public sealed class SisyPieceSpawnEntry
    {
        public FallingPiece prefab;
        [Min(0f)] public float weight = 1f;

        public SisyPieceSpawnEntry(FallingPiece piecePrefab, float spawnWeight)
        {
            prefab = piecePrefab;
            weight = spawnWeight;
        }
    }

    public sealed class SisySpawner : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;
        public Camera gameCamera;

        [Header("Normal piece pool")]
        [Tooltip("Legacy single-piece fallback. Kept so older scenes/prefabs do not lose their reference.")]
        [FormerlySerializedAs("boxPrefab")]
        public FallingPiece piecePrefab;

        [Tooltip("Weighted normal-piece table. When at least one valid entry exists, this table is used instead of the legacy fallback.")]
        public SisyPieceSpawnEntry[] normalPieces;

        public int PinnedCount { get { return pinned.Count; } }
        public int TotalPinned { get; private set; }
        public int FallingCount { get; private set; }
        public int TotalSpawned { get; private set; }

        private readonly List<FallingPiece> active = new List<FallingPiece>(48);
        private readonly List<FallingPiece> pinned = new List<FallingPiece>(48);
        private readonly Dictionary<FallingPiece, Queue<FallingPiece>> freeByPrefab =
            new Dictionary<FallingPiece, Queue<FallingPiece>>();

        private float nextSpawn = 0.4f;
        private int nextId;

        void Update()
        {
            if (session == null || !session.IsPlaying || !HasSpawnSource() || gameCamera == null) return;

            float bottom = gameCamera.transform.position.y - gameCamera.orthographicSize;
            float dt = Time.deltaTime;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                FallingPiece item = active[i];
                if (!item.IsActive)
                {
                    active.RemoveAt(i);
                    continue;
                }

                item.Tick(dt, bottom, session.Difficulty.boxTerminalSpeed);
            }

            EnforcePinLimit();

            if (!session.RainEnabled) return;

            nextSpawn -= dt;
            if (nextSpawn > 0f) return;

            SisyDifficulty difficulty = session.Difficulty;
            float density = Mathf.Clamp(session.RainDensity, 0.5f, 1.4f);
            nextSpawn = Random.Range(difficulty.spawnIntervalMin, difficulty.spawnIntervalMax) / density;
            SpawnOne();
        }

        void FixedUpdate()
        {
            if (session == null || !session.IsPlaying || gameCamera == null) return;

            float bottom = gameCamera.transform.position.y - gameCamera.orthographicSize;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                FallingPiece piece = active[i];
                if (!piece.IsActive || piece.IsPinned) continue;
                piece.Tick(0f, bottom, session.Difficulty.boxTerminalSpeed);
            }
        }

        public void SpawnBurst(int amount)
        {
            for (int i = 0; i < amount; i++)
                SpawnOne();
        }

        public void SpawnOne()
        {
            if (session == null || !session.IsPlaying || FallingCount >= session.config.maxFalling)
                return;

            FallingPiece selectedPrefab = SelectPiecePrefab();
            if (selectedPrefab == null) return;

            SisyDifficulty difficulty = session.Difficulty;
            float size = Random.Range(difficulty.boxSizeMin, difficulty.boxSizeMax);

            float halfWorld = session.config.worldWidth * 0.5f;
            float pieceHalfWidth = GetLocalHalfWidth(selectedPrefab) * size;
            float pieceHalfHeight = GetLocalHalfHeight(selectedPrefab) * size;
            float worldMin = -halfWorld + pieceHalfWidth;
            float worldMax = halfWorld - pieceHalfWidth;

            float halfSpawnWindow = Mathf.Min(session.config.spawnWindowWidth * 0.5f, halfWorld);
            float cameraCenterX = gameCamera.transform.position.x;
            float spawnMin = Mathf.Max(worldMin, cameraCenterX - halfSpawnWindow);
            float spawnMax = Mathf.Min(worldMax, cameraCenterX + halfSpawnWindow);

            if (spawnMin > spawnMax)
            {
                float midpoint = Mathf.Clamp(cameraCenterX, worldMin, worldMax);
                spawnMin = midpoint;
                spawnMax = midpoint;
            }

            float x = Random.value < session.config.followPlayerSpawnChance
                ? Mathf.Clamp(
                    player.transform.position.x + Random.Range(
                        -session.config.playerSpawnHorizontalRadius,
                        session.config.playerSpawnHorizontalRadius),
                    spawnMin, spawnMax)
                : Random.Range(spawnMin, spawnMax);

            float cameraTop = gameCamera.transform.position.y + gameCamera.orthographicSize;
            float y = cameraTop + Random.Range(1.6f, 3.2f);

            // Before the player has actually stood on Rest Station 01, keep providing pieces.
            // Their centers stay safely below the platform so the station cannot catch the rain,
            // but spawning never stops merely because the player is close to the station.
            if (!session.FirstRestReached)
            {
                const float restPlatformHalfThickness = 0.325f;
                const float spawnClearance = 0.08f;
                float spawnCeiling = session.FirstRestWorldHeight
                    - restPlatformHalfThickness
                    - pieceHalfHeight
                    - spawnClearance;
                y = Mathf.Min(y, spawnCeiling);
            }

            float degrees = Random.Range(-16f, 16f);
            Vector2 spawnPosition = new Vector2(x, y);

            Queue<FallingPiece> pool = GetPool(selectedPrefab);
            FallingPiece piece;

            if (pool.Count > 0)
            {
                piece = pool.Dequeue();
            }
            else
            {
                piece = Instantiate(selectedPrefab, new Vector3(x, y, 0f),
                    Quaternion.Euler(0f, 0f, degrees), transform);
                piece.gameObject.SetActive(false);
            }

            if (piece == null) return;

            active.Add(piece);
            FallingCount++;
            TotalSpawned++;

            piece.Rent(this, selectedPrefab, ++nextId, spawnPosition, new Vector2(size, size), degrees,
                new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-1.5f, 0.1f)),
                Random.Range(-46f, 46f), difficulty.boxGravity,
                Random.Range(session.config.fallingLifeMin, session.config.fallingLifeMax));
        }

        public void NotifyPinned(FallingPiece piece)
        {
            if (piece == null || !piece.IsActive || pinned.Contains(piece)) return;

            FallingCount = Mathf.Max(0, FallingCount - 1);
            pinned.Add(piece);
            TotalPinned++;
            EnforcePinLimit();
        }

        public void RefreshPinLimit()
        {
            EnforcePinLimit();
        }

        private void EnforcePinLimit()
        {
            if (session == null || session.config == null) return;

            int excess = pinned.Count - Mathf.Clamp(session.MaxPinned, 1, 40);
            for (int i = 0; i < excess; i++)
                pinned[i].BeginWarning(session.config.recycleWarningSeconds);
        }

        public void ClearFallingPieces()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                FallingPiece piece = active[i];
                if (piece == null || !piece.IsActive || piece.IsPinned) continue;
                Recycle(piece);
            }
        }

        public bool BreakNearest(SisyPlayer playerTarget)
        {
            if (playerTarget == null || playerTarget.Hitbox == null) return false;

            FallingPiece choice = null;
            float best = float.PositiveInfinity;

            foreach (FallingPiece piece in pinned)
            {
                if (piece == null || !piece.IsActive || piece.Hitbox == null) continue;

                ColliderDistance2D distance = playerTarget.Hitbox.Distance(piece.Hitbox);
                if (distance.distance > 0.30f) continue;

                float sqr = (playerTarget.transform.position - piece.transform.position).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    choice = piece;
                }
            }

            if (choice == null) return false;
            Recycle(choice);
            return true;
        }

        public void Recycle(FallingPiece piece)
        {
            if (piece == null || !piece.IsActive) return;

            if (piece.IsPinned)
                pinned.Remove(piece);
            else
                FallingCount = Mathf.Max(0, FallingCount - 1);

            active.Remove(piece);

            FallingPiece source = piece.PoolSource != null ? piece.PoolSource : piecePrefab;
            piece.ReturnToPool();

            if (source != null)
                GetPool(source).Enqueue(piece);
            else
                Destroy(piece.gameObject);
        }

        private bool HasSpawnSource()
        {
            if (normalPieces != null)
            {
                for (int i = 0; i < normalPieces.Length; i++)
                {
                    SisyPieceSpawnEntry entry = normalPieces[i];
                    if (entry != null && entry.prefab != null && entry.weight > 0f)
                        return true;
                }
            }

            return piecePrefab != null;
        }

        private FallingPiece SelectPiecePrefab()
        {
            float totalWeight = 0f;

            if (normalPieces != null)
            {
                for (int i = 0; i < normalPieces.Length; i++)
                {
                    SisyPieceSpawnEntry entry = normalPieces[i];
                    if (entry == null || entry.prefab == null || entry.weight <= 0f) continue;
                    totalWeight += entry.weight;
                }
            }

            if (totalWeight <= 0f)
                return piecePrefab;

            float roll = Random.value * totalWeight;
            for (int i = 0; i < normalPieces.Length; i++)
            {
                SisyPieceSpawnEntry entry = normalPieces[i];
                if (entry == null || entry.prefab == null || entry.weight <= 0f) continue;

                roll -= entry.weight;
                if (roll <= 0f)
                    return entry.prefab;
            }

            return piecePrefab;
        }

        private Queue<FallingPiece> GetPool(FallingPiece sourcePrefab)
        {
            Queue<FallingPiece> pool;
            if (!freeByPrefab.TryGetValue(sourcePrefab, out pool))
            {
                pool = new Queue<FallingPiece>(12);
                freeByPrefab.Add(sourcePrefab, pool);
            }
            return pool;
        }

        private static float GetLocalHalfHeight(FallingPiece prefab)
        {
            if (prefab == null) return 0.5f;

            BoxCollider2D box = prefab.GetComponent<BoxCollider2D>();
            if (box != null)
                return Mathf.Abs(box.offset.y) + box.size.y * 0.5f;

            CircleCollider2D circle = prefab.GetComponent<CircleCollider2D>();
            if (circle != null)
                return Mathf.Abs(circle.offset.y) + circle.radius;

            PolygonCollider2D polygon = prefab.GetComponent<PolygonCollider2D>();
            if (polygon != null && polygon.points != null && polygon.points.Length > 0)
            {
                float halfHeight = 0f;
                Vector2[] points = polygon.points;
                for (int i = 0; i < points.Length; i++)
                    halfHeight = Mathf.Max(halfHeight, Mathf.Abs(points[i].y + polygon.offset.y));
                return Mathf.Max(0.01f, halfHeight);
            }

            return 0.5f;
        }

        private static float GetLocalHalfWidth(FallingPiece prefab)
        {
            if (prefab == null) return 0.5f;

            BoxCollider2D box = prefab.GetComponent<BoxCollider2D>();
            if (box != null)
                return Mathf.Abs(box.offset.x) + box.size.x * 0.5f;

            CircleCollider2D circle = prefab.GetComponent<CircleCollider2D>();
            if (circle != null)
                return Mathf.Abs(circle.offset.x) + circle.radius;

            PolygonCollider2D polygon = prefab.GetComponent<PolygonCollider2D>();
            if (polygon != null && polygon.points != null && polygon.points.Length > 0)
            {
                float halfWidth = 0f;
                Vector2[] points = polygon.points;
                for (int i = 0; i < points.Length; i++)
                    halfWidth = Mathf.Max(halfWidth, Mathf.Abs(points[i].x + polygon.offset.x));
                return Mathf.Max(0.01f, halfWidth);
            }

            return 0.5f;
        }
    }
}
