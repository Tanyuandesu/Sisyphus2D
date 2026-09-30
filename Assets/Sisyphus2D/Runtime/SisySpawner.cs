using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Sisyphus2D
{
    public sealed class SisySpawner : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;
        public Camera gameCamera;
        [FormerlySerializedAs("boxPrefab")]
        public FallingPiece piecePrefab;

        public int PinnedCount { get { return pinned.Count; } }
        public int TotalPinned { get; private set; }
        public int FallingCount { get; private set; }
        public int TotalSpawned { get; private set; }

        private readonly List<FallingPiece> active = new List<FallingPiece>(48);
        private readonly List<FallingPiece> pinned = new List<FallingPiece>(48);
        private readonly Queue<FallingPiece> free = new Queue<FallingPiece>(40);
        private float nextSpawn = 0.4f;
        private int nextId;

        void Update()
        {
            if (session == null || !session.IsPlaying || piecePrefab == null || gameCamera == null) return;
            // Index-based traversal permits swap-free deletion. No coroutines survive pooling.
            float bottom = gameCamera.transform.position.y - gameCamera.orthographicSize;
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                FallingPiece item = active[i];
                if (!item.IsActive) { active.RemoveAt(i); continue; }
                item.Tick(dt, bottom, session.Difficulty.boxTerminalSpeed);
            }
            EnforcePinLimit();
            if (!session.RainEnabled) return;
            nextSpawn -= dt;
            if (nextSpawn > 0f) return;
            SisyDifficulty d = session.Difficulty;
            float density = Mathf.Clamp(session.RainDensity, 0.5f, 1.4f);
            nextSpawn = Random.Range(d.spawnIntervalMin, d.spawnIntervalMax) / density;
            SpawnOne();
        }

        void FixedUpdate()
        {
            // Keep the cap even between render frames at high physics velocities.
            if (session == null || !session.IsPlaying) return;
            float bottom = gameCamera.transform.position.y - gameCamera.orthographicSize;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                FallingPiece box = active[i];
                if (!box.IsActive || box.IsPinned) continue;
                box.Tick(0f, bottom, session.Difficulty.boxTerminalSpeed);
            }
        }

        public void SpawnBurst(int amount)
        {
            for (int i = 0; i < amount; i++) SpawnOne();
        }

        public void SpawnOne()
        {
            if (session == null || !session.IsPlaying || piecePrefab == null || FallingCount >= session.config.maxFalling) return;
            SisyDifficulty d = session.Difficulty;
            float size = Random.Range(d.boxSizeMin, d.boxSizeMax);
            float halfWorld = session.config.worldWidth * 0.5f;
            float worldMin = -halfWorld + size * 0.7f;
            float worldMax = halfWorld - size * 0.7f;

            // Keep rain relevant in a wider world: choose from a camera-centered spawn window
            // instead of the entire map width. The window is always clamped to real world bounds.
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
                ? Mathf.Clamp(player.transform.position.x + Random.Range(-session.config.playerSpawnHorizontalRadius, session.config.playerSpawnHorizontalRadius), spawnMin, spawnMax)
                : Random.Range(spawnMin, spawnMax);
            // Spawn in WORLD space above the visible camera.  Fresh pooled objects must never
            // spend even their first active instant at the prefab origin (0,0), which is the floor.
            float cameraTop = gameCamera.transform.position.y + gameCamera.orthographicSize;
            float y = cameraTop + Random.Range(1.6f, 3.2f);
            float degrees = Random.Range(-16f, 16f);
            Vector2 spawnPosition = new Vector2(x, y);

            FallingPiece piece;
            if (free.Count > 0)
            {
                piece = free.Dequeue();
            }
            else
            {
                // Instantiate at the real spawn position, never at the prefab's default origin.
                piece = Instantiate(piecePrefab, new Vector3(x, y, 0f),
                    Quaternion.Euler(0f, 0f, degrees), transform);
                // Rent() performs one atomic activation after pose/physics state are prepared.
                piece.gameObject.SetActive(false);
            }
            if (piece == null) return;

            active.Add(piece);
            FallingCount++;
            TotalSpawned++;
            piece.Rent(this, ++nextId, spawnPosition, new Vector2(size, size), degrees,
                new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-1.5f, 0.1f)),
                Random.Range(-46f, 46f), d.boxGravity, Random.Range(session.config.fallingLifeMin, session.config.fallingLifeMax));
        }

        public void NotifyPinned(FallingPiece piece)
        {
            if (!piece.IsActive || pinned.Contains(piece)) return;
            FallingCount = Mathf.Max(0, FallingCount - 1);
            pinned.Add(piece);
            TotalPinned++;
            EnforcePinLimit();
        }

        private void EnforcePinLimit()
        {
            // Warn oldest first. Additional overdue boxes can warn together at severe overcapacity.
            int excess = pinned.Count - Mathf.Clamp(session.MaxPinned, 1, 40);
            for (int i = 0; i < excess; i++)
                pinned[i].BeginWarning(session.config.recycleWarningSeconds);
        }

        public bool BreakNearest(SisyPlayer playerTarget)
        {
            if (playerTarget == null || playerTarget.Hitbox == null) return false;
            FallingPiece choice = null;
            float best = float.PositiveInfinity;
            foreach (FallingPiece piece in pinned)
            {
                if (piece == null || !piece.IsActive) continue;
                ColliderDistance2D distance = playerTarget.Hitbox.Distance(piece.Hitbox);
                if (distance.distance > 0.30f) continue;
                float sqr = (playerTarget.transform.position - piece.transform.position).sqrMagnitude;
                if (sqr < best) { best = sqr; choice = piece; }
            }
            if (choice == null) return false;
            Recycle(choice);
            return true;
        }

        public void Recycle(FallingPiece piece)
        {
            if (piece == null || !piece.IsActive) return;
            if (piece.IsPinned) pinned.Remove(piece);
            else FallingCount = Mathf.Max(0, FallingCount - 1);
            active.Remove(piece);
            piece.ReturnToPool();
            free.Enqueue(piece);
        }
    }
}
