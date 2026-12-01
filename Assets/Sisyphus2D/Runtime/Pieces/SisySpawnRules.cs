using UnityEngine;

namespace Sisyphus2D
{
    public static class SisySpawnRules
    {
        public static Vector2 Position(SisyGameConfig config, FallingPiece selectedPrefab, float size,
            float playerX, Camera gameCamera, bool canSpawnAboveRest, float platformBottom, Collider2D worldGround = null)
        {
            float halfWorld = worldGround != null ? worldGround.bounds.extents.x : config.worldWidth * 0.5f;
            float worldCenter = worldGround != null ? worldGround.bounds.center.x : 0f;
            float pieceHalfWidth = GetLocalHalfWidth(selectedPrefab) * size;
            float pieceHalfHeight = GetLocalHalfHeight(selectedPrefab) * size;
            float worldMin = worldCenter - halfWorld + pieceHalfWidth;
            float worldMax = worldCenter + halfWorld - pieceHalfWidth;

            float halfSpawnWindow = Mathf.Min(config.spawnWindowWidth * 0.5f, halfWorld);
            float cameraCenterX = gameCamera.transform.position.x;
            float spawnMin = Mathf.Max(worldMin, cameraCenterX - halfSpawnWindow);
            float spawnMax = Mathf.Min(worldMax, cameraCenterX + halfSpawnWindow);

            if (spawnMin > spawnMax)
            {
                float midpoint = Mathf.Clamp(cameraCenterX, worldMin, worldMax);
                spawnMin = midpoint;
                spawnMax = midpoint;
            }

            float x = Random.value < config.followPlayerSpawnChance
                ? Mathf.Clamp(
                    playerX + Random.Range(
                        -config.playerSpawnHorizontalRadius,
                        config.playerSpawnHorizontalRadius),
                    spawnMin, spawnMax)
                : Random.Range(spawnMin, spawnMax);

            float cameraTop = gameCamera.transform.position.y + gameCamera.orthographicSize;
            float y = cameraTop + Random.Range(1.6f, 3.2f);

            // Before reaching the station, or after falling below it, keep providing pieces.
            // Their centers stay safely below the platform so the station cannot catch the rain,
            // but spawning never stops merely because the player is close to the station.
            if (!canSpawnAboveRest)
            {
                const float spawnClearance = 0.08f;
                float spawnCeiling = platformBottom
                    - pieceHalfHeight
                    - spawnClearance;
                y = Mathf.Min(y, spawnCeiling);
            }

            return new Vector2(x, y);

        }

        public static void GetNonNormalChances(SisyGameConfig config, float playerHeightMeters,
            float firstRestHeightMeters, out float functionalChance, out float specialChance)
        {
            functionalChance = 0f;
            specialChance = 0f;
            if (config == null || playerHeightMeters <= firstRestHeightMeters)
                return;

            // Functional pieces keep their original short ramp after the first rest.
            float functionalRamp = Mathf.Max(1f, config.nonNormalRampMeters);
            float functionalProgress = Mathf.Clamp01(
                (playerHeightMeters - firstRestHeightMeters) / functionalRamp);
            functionalChance =
                Mathf.Clamp01(config.maxFunctionalPieceChance) * functionalProgress;

            // Special pieces use a much longer difficulty curve:
            // 30m -> 70m: 0% -> configured early share (currently 6%).
            // 70m -> 600m: linear growth from early share -> hell-mode share.
            // 600m+: fixed at the hell-mode share (currently 90%).
            float mainRampStart = Mathf.Max(
                firstRestHeightMeters + 0.01f,
                config.specialMainRampStartMeters);
            float hellStart = Mathf.Max(
                mainRampStart + 0.01f,
                config.specialHellStartMeters);

            float earlySpecial = Mathf.Clamp01(config.maxSpecialPieceChance);
            float hellSpecial = Mathf.Clamp(
                config.specialHellChance,
                earlySpecial,
                0.95f);

            if (playerHeightMeters <= mainRampStart)
            {
                float earlyProgress = Mathf.InverseLerp(
                    firstRestHeightMeters,
                    mainRampStart,
                    playerHeightMeters);
                specialChance = Mathf.Lerp(0f, earlySpecial, earlyProgress);
            }
            else
            {
                float highProgress = Mathf.InverseLerp(
                    mainRampStart,
                    hellStart,
                    playerHeightMeters);
                specialChance = Mathf.Lerp(
                    earlySpecial,
                    hellSpecial,
                    highProgress);
            }

            // Preserve the requested Special share exactly. As hell mode approaches,
            // Functional pieces are squeezed first, while a minimum 5% Normal share
            // remains so the rain never becomes completely single-note.
            const float maxCombinedNonNormal = 0.95f;
            specialChance = Mathf.Min(specialChance, maxCombinedNonNormal);
            functionalChance = Mathf.Min(
                functionalChance,
                Mathf.Max(0f, maxCombinedNonNormal - specialChance));
        }

        public static SisyPieceRole SelectRole(SisyGameConfig config, float playerHeightMeters,
            float firstRestHeightMeters, bool hasFunctionalSource, bool hasSpecialSource)
        {
            float functionalChance;
            float specialChance;
            GetNonNormalChances(config, playerHeightMeters, firstRestHeightMeters,
                out functionalChance, out specialChance);

            if (!hasFunctionalSource) functionalChance = 0f;
            if (!hasSpecialSource) specialChance = 0f;

            float roll = Random.value;
            if (roll < specialChance)
                return SisyPieceRole.Special;
            if (roll < specialChance + functionalChance)
                return SisyPieceRole.Functional;
            return SisyPieceRole.Normal;
        }

        public static bool HasSource(SisyPieceSpawnEntry[] pieces)
        {
            if (pieces == null) return false;
            for (int i = 0; i < pieces.Length; i++)
            {
                SisyPieceSpawnEntry entry = pieces[i];
                if (entry != null && entry.prefab != null && entry.weight > 0f)
                    return true;
            }
            return false;
        }

        public static bool HasSource(
            SisyPieceSpawnEntry[] pieces,
            float playerHeightMeters)
        {
            if (pieces == null) return false;

            for (int i = 0; i < pieces.Length; i++)
            {
                SisyPieceSpawnEntry entry = pieces[i];
                if (IsEligible(entry, playerHeightMeters))
                    return true;
            }

            return false;
        }

        public static bool HasSource(SisyPieceSpawnEntry[] normalPieces, FallingPiece piecePrefab)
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

        public static FallingPiece Select(SisyPieceSpawnEntry[] pieces)
        {
            return Select(pieces, null);
        }

        public static FallingPiece Select(
            SisyPieceSpawnEntry[] pieces,
            float playerHeightMeters)
        {
            float totalWeight = 0f;

            if (pieces != null)
            {
                for (int i = 0; i < pieces.Length; i++)
                {
                    SisyPieceSpawnEntry entry = pieces[i];
                    if (!IsEligible(entry, playerHeightMeters))
                        continue;

                    totalWeight += entry.weight;
                }
            }

            if (totalWeight <= 0f)
                return null;

            float roll = Random.value * totalWeight;
            FallingPiece fallback = null;

            for (int i = 0; i < pieces.Length; i++)
            {
                SisyPieceSpawnEntry entry = pieces[i];
                if (!IsEligible(entry, playerHeightMeters))
                    continue;

                fallback = entry.prefab;
                roll -= entry.weight;
                if (roll <= 0f)
                    return entry.prefab;
            }

            return fallback;
        }

        public static FallingPiece Select(SisyPieceSpawnEntry[] normalPieces, FallingPiece piecePrefab)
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

        private static bool IsEligible(
            SisyPieceSpawnEntry entry,
            float playerHeightMeters)
        {
            return entry != null &&
                entry.prefab != null &&
                entry.weight > 0f &&
                playerHeightMeters + 0.0001f >=
                    Mathf.Max(0f, entry.minPlayerHeightMeters);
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
