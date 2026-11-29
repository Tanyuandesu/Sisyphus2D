using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Sisyphus2D
{
    [System.Serializable]
    public sealed class SisyPieceSpawnEntry
    {
        public FallingPiece prefab;
        [Min(0f)] public float weight = 1f;
        [Min(0f)] public float minPlayerHeightMeters = 0f;

        public SisyPieceSpawnEntry(
            FallingPiece piecePrefab,
            float spawnWeight,
            float minimumPlayerHeightMeters = 0f)
        {
            prefab = piecePrefab;
            weight = spawnWeight;
            minPlayerHeightMeters = Mathf.Max(0f, minimumPlayerHeightMeters);
        }
    }

    public sealed class SisySpawner : MonoBehaviour, ISisyPieceOwner
    {
        public SisyGameSession session;
        public SisyPlayer player;
        public Camera gameCamera;
        public SisyRestStation restStation;
        public Collider2D worldGround;

        [Header("Normal piece pool")]
        [Tooltip("Legacy single-piece fallback. Kept so older scenes/prefabs do not lose their reference.")]
        [FormerlySerializedAs("boxPrefab")]
        public FallingPiece piecePrefab;

        [Tooltip("Weighted normal-piece table. When at least one valid entry exists, this table is used instead of the legacy fallback.")]
        public SisyPieceSpawnEntry[] normalPieces;

        [Header("Non-normal piece pools")]
        [Tooltip("Functional pieces are never selected before the first rest station. Their share ramps with height.")]
        public SisyPieceSpawnEntry[] functionalPieces;

        [Tooltip("Special pieces are never selected before the first rest station. Their share ramps with height.")]
        public SisyPieceSpawnEntry[] specialPieces;

        public int PinnedCount { get { return pinned.Count; } }
        public int TotalPinned { get; private set; }
        public int FallingCount { get; private set; }
        public int TotalSpawned { get; private set; }

        private readonly List<FallingPiece> active = new List<FallingPiece>(48);
        private readonly List<FallingPiece> pinned = new List<FallingPiece>(48);
        private readonly SisyPiecePool pool = new SisyPiecePool();

        private float nextSpawn = 0.4f;
        private int nextId;
        private float nextBreakAllowedAt;
        private float lastBreakCooldownSeconds;

        // Only the finite hard challenge has a C cooldown. Scaled game time
        // automatically freezes cooldown while the game is paused.
        public float BreakCooldownRemaining
        {
            get
            {
                return session != null && session.IsChallenge
                    ? Mathf.Max(0f, nextBreakAllowedAt - Time.time)
                    : 0f;
            }
        }
        public bool BreakReady { get { return BreakCooldownRemaining <= 0f; } }

        // 0 = just deleted, 1 = ready again. Uses the very same scaled clock
        // and duration that enforce the C key's hard-mode cooldown.
        public float BreakCooldownProgress
        {
            get
            {
                if (BreakCooldownRemaining <= 0f || lastBreakCooldownSeconds <= 0f)
                    return 1f;
                return Mathf.Clamp01(1f -
                    BreakCooldownRemaining / lastBreakCooldownSeconds);
            }
        }

        private SisyGameSession observedSession;
        private SisyRestStation[] restStations;
        private Collider2D testPassthroughPlayerCollider;
        private bool testPiecePassthroughActive;

        public bool TestPiecePassthroughActive { get { return testPiecePassthroughActive; } }

        void Start()
        {
            SubscribeStats();
            if (worldGround == null) worldGround = SisyWorldGeometry.FindGround();
            RefreshRestStations();

            EnsurePrototypeFunctionalSource();
            EnsurePrototypeSpecialSource();
        }

        public void RefreshRestStations()
        {
            restStations = FindObjectsByType<SisyRestStation>(FindObjectsSortMode.None);
            restStation = null;

            if (restStation == null && restStations != null && restStations.Length > 0)
            {
                SisyRestStation first = null;
                for (int i = 0; i < restStations.Length; i++)
                {
                    SisyRestStation candidate = restStations[i];
                    if (candidate == null) continue;
                    if (first == null ||
                        candidate.transform.position.y < first.transform.position.y)
                        first = candidate;
                }
                restStation = first;
            }
        }

        private SisyRestStation FindRelevantRestStation()
        {
            if (player == null)
                return restStation;

            if (restStations == null || restStations.Length == 0)
                RefreshRestStations();

            SisyRestStation best = null;
            float bestTop = float.PositiveInfinity;
            float playerY = player.transform.position.y;

            if (restStations != null)
            {
                for (int i = 0; i < restStations.Length; i++)
                {
                    SisyRestStation candidate = restStations[i];
                    if (candidate == null || candidate.IsRetired ||
                        candidate.supportCollider == null ||
                        !candidate.supportCollider.enabled)
                        continue;

                    float top = candidate.supportCollider.bounds.max.y;
                    if (playerY >= top - 0.05f)
                        continue;

                    if (top < bestTop)
                    {
                        best = candidate;
                        bestTop = top;
                    }
                }
            }

            if (best == null && restStation != null && !restStation.IsRetired &&
                restStation.supportCollider != null && restStation.supportCollider.enabled &&
                playerY < restStation.supportCollider.bounds.max.y - 0.05f)
            {
                best = restStation;
            }

            return best;
        }

        private void EnsurePrototypeFunctionalSource()
        {
            if (SisySpawnRules.HasSource(functionalPieces))
                return;

            SisyGameConfig config = session != null ? session.config : null;
            FallingPiece temporaryAnchor =
                SisyFunctionalPieceFactory.CreateTemporaryAnchorTemplate(transform, config);
            FallingPiece bounce =
                SisyFunctionalPieceFactory.CreateBounceTemplate(transform, config);

            functionalPieces = new[]
            {
                new SisyPieceSpawnEntry(temporaryAnchor, 1f),
                new SisyPieceSpawnEntry(bounce, 1f)
            };
        }

        private void EnsurePrototypeSpecialSource()
        {
            if (SisySpawnRules.HasSource(specialPieces))
                return;

            SisyGameConfig config = session != null ? session.config : null;
            FallingPiece rotatingAnchor =
                SisySpecialPieceFactory.CreateRotatingAnchorTemplate(transform, config);
            FallingPiece bombAnchor =
                SisySpecialPieceFactory.CreateBombAnchorTemplate(transform, config);
            FallingPiece movingAnchor =
                SisySpecialPieceFactory.CreateMovingAnchorTemplate(transform, config);
            FallingPiece phaseAnchor =
                SisySpecialPieceFactory.CreatePhaseAnchorTemplate(transform, config);
            FallingPiece magnetAnchor =
                SisySpecialPieceFactory.CreateMagnetAnchorTemplate(transform, config);
            FallingPiece repulsorAnchor =
                SisySpecialPieceFactory.CreateRepulsorAnchorTemplate(transform, config);
            FallingPiece jesterBomb =
                SisySpecialPieceFactory.CreateJesterBombTemplate(transform, config);
            FallingPiece corruptAnchor =
                SisySpecialPieceFactory.CreateCorruptAnchorTemplate(transform, config);

            float jesterMinHeight = config != null
                ? config.jesterSpecialMinHeightMeters
                : 400f;
            float corruptMinHeight = config != null
                ? config.corruptSpecialMinHeightMeters
                : 500f;

            specialPieces = new[]
            {
                new SisyPieceSpawnEntry(rotatingAnchor, 1f),
                new SisyPieceSpawnEntry(bombAnchor, 1f),
                new SisyPieceSpawnEntry(movingAnchor, 1f),
                new SisyPieceSpawnEntry(phaseAnchor, 1f),
                new SisyPieceSpawnEntry(magnetAnchor, 1f),
                new SisyPieceSpawnEntry(repulsorAnchor, 1f),
                new SisyPieceSpawnEntry(jesterBomb, 1f, jesterMinHeight),
                new SisyPieceSpawnEntry(corruptAnchor, 1f, corruptMinHeight)
            };
        }

        void OnEnable() { SubscribeStats(); }
        void OnDisable()
        {
            if (observedSession != null) observedSession.PlayerStatsChanged -= RefreshPinLimit;
            observedSession = null;
        }

        private void SubscribeStats()
        {
            if (observedSession == session) return;
            if (observedSession != null) observedSession.PlayerStatsChanged -= RefreshPinLimit;
            observedSession = session;
            if (observedSession != null) observedSession.PlayerStatsChanged += RefreshPinLimit;
        }

        void Update()
        {
            UpdateTestSpawnMenu();
            if (session == null || !session.IsPlaying || !SisySpawnRules.HasSource(normalPieces, piecePrefab) || gameCamera == null) return;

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

        public void SetTestPiecePassthrough(Collider2D playerCollider, bool activeState)
        {
            if (playerCollider == null)
                return;

            if (testPassthroughPlayerCollider != null &&
                testPassthroughPlayerCollider != playerCollider)
            {
                for (int i = 0; i < active.Count; i++)
                    ApplyPlayerPieceCollisionIgnore(
                        testPassthroughPlayerCollider,
                        active[i],
                        false);
            }

            testPassthroughPlayerCollider = playerCollider;
            testPiecePassthroughActive = activeState;

            for (int i = 0; i < active.Count; i++)
                ApplyPlayerPieceCollisionIgnore(
                    playerCollider,
                    active[i],
                    activeState);
        }

        private static void ApplyPlayerPieceCollisionIgnore(
            Collider2D playerCollider,
            FallingPiece piece,
            bool ignored)
        {
            if (playerCollider == null || piece == null || piece.Hitbox == null)
                return;

            Physics2D.IgnoreCollision(playerCollider, piece.Hitbox, ignored);
        }

        public void SpawnBurst(int amount)
        {
            for (int i = 0; i < amount; i++)
                SpawnOne();
        }

        public void SpawnOne()
        {
            if (session == null || session.config == null || player == null || gameCamera == null || !session.IsPlaying || FallingCount >= session.config.maxFalling)
                return;

            float groundTop = worldGround != null ? worldGround.bounds.max.y : 0f;
            float unitsPerMeter = Mathf.Max(0.01f, session.config.unitsPerMeter);
            float playerHeightMeters = Mathf.Max(0f,
                (player.transform.position.y - groundTop) / unitsPerMeter);
            float firstRestHeightMeters = session.config.firstRestMeters;

            // Keep late Special templates available within the finite 300m route.
            // The endless test mode continues to use its original 400m/500m gates.
            float specialEligibilityHeight = session.IsChallenge
                ? playerHeightMeters * Mathf.Max(
                    1f, session.config.challengeSpecialUnlockMultiplier)
                : playerHeightMeters;

            // The filming override is deliberately independent of the normal
            // height gates and role probabilities. No extra RNG is consumed
            // when the override is disabled or in Challenge mode.
            FallingPiece selectedPrefab = !session.IsChallenge && testSpawnOverride
                ? SelectTestSpawnPrefab() : null;
            if (selectedPrefab == null)
            {
                bool hasFunctional =
                    SisySpawnRules.HasSource(functionalPieces, playerHeightMeters);
                bool hasSpecial =
                    SisySpawnRules.HasSource(specialPieces, specialEligibilityHeight);

                SisyPieceRole selectedRole = session.IsChallenge
                    ? SisyChallengeRules.SelectRole(
                        session.config, playerHeightMeters, hasFunctional, hasSpecial)
                    : SisySpawnRules.SelectRole(
                        session.config,
                        playerHeightMeters,
                        firstRestHeightMeters,
                        hasFunctional,
                        hasSpecial);

                switch (selectedRole)
                {
                    case SisyPieceRole.Functional:
                        selectedPrefab = SisySpawnRules.Select(functionalPieces, playerHeightMeters);
                        break;
                    case SisyPieceRole.Special:
                        selectedPrefab = SisySpawnRules.Select(specialPieces, specialEligibilityHeight);
                        break;
                    case SisyPieceRole.Normal:
                    default:
                        selectedPrefab = SisySpawnRules.Select(normalPieces, piecePrefab);
                        break;
                }

                if (selectedPrefab == null)
                    selectedPrefab = SisySpawnRules.Select(normalPieces, piecePrefab);
            }
            if (selectedPrefab == null) return;

            SisyDifficulty difficulty = session.Difficulty;
            float size = Random.Range(difficulty.boxSizeMin, difficulty.boxSizeMax);

            SisyRestStation relevantRest = FindRelevantRestStation();
            float platformBottom = relevantRest != null
                ? relevantRest.PlatformBottom
                : session.FirstRestWorldHeight - 0.325f;
            bool canSpawnAboveRest =
                relevantRest == null || !relevantRest.NeedsRainBelow(player);

            Vector2 spawnPosition = SisySpawnRules.Position(
                session.config,
                selectedPrefab,
                size,
                player.transform.position.x,
                gameCamera,
                canSpawnAboveRest,
                platformBottom,
                worldGround);
            float degrees = Random.Range(-16f, 16f);
            FallingPiece piece = pool.Rent(selectedPrefab, spawnPosition, degrees, transform);

            if (piece == null) return;

            active.Add(piece);
            FallingCount++;
            TotalSpawned++;

            piece.Rent(this, selectedPrefab, ++nextId, spawnPosition, new Vector2(size, size), degrees,
                new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-1.5f, 0.1f)),
                Random.Range(-46f, 46f), difficulty.boxGravity,
                Random.Range(session.config.fallingLifeMin, session.config.fallingLifeMax));

            if (testPassthroughPlayerCollider != null)
                ApplyPlayerPieceCollisionIgnore(
                    testPassthroughPlayerCollider,
                    piece,
                    testPiecePassthroughActive);
        }


        // Test-only filming console. We keep a separate weighted table so
        // scene/prefab weights and Challenge balance are never mutated.
        private sealed class TestSpawnRow
        {
            public FallingPiece prefab;
            public string name;
            public Sprite sprite;
            public float weight;
            public float defaultWeight;
            public float minHeight;
            public SisyPieceRole role;
        }

        private readonly List<TestSpawnRow> testSpawnRows = new List<TestSpawnRow>(16);
        private bool testSpawnMenuOpen;
        private bool testSpawnOverride;

        private void UpdateTestSpawnMenu()
        {
            if (session == null || session.IsChallenge || !session.IsPlaying ||
                SisySettingsMenu.IsOpen)
            {
                testSpawnMenuOpen = false;
                if (session == null || session.IsChallenge)
                    testSpawnOverride = false;
                return;
            }

            // F1-F3 already change test ability presets. F4 is a UI-only key.
            bool toggle = false;
#if ENABLE_INPUT_SYSTEM
            toggle = Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            toggle = Input.GetKeyDown(KeyCode.F4);
#endif
            if (toggle)
            {
                testSpawnMenuOpen = !testSpawnMenuOpen;
                if (testSpawnMenuOpen && !testSpawnOverride)
                    BuildTestSpawnRows();
            }

            if (testSpawnMenuOpen && !testSpawnOverride)
                RefreshTestDefaultWeights();
        }

        private void BuildTestSpawnRows()
        {
            testSpawnRows.Clear();
            AddTestSpawnRows(normalPieces, SisyPieceRole.Normal);
            bool hasNormal = false;
            foreach (TestSpawnRow row in testSpawnRows)
                if (row.defaultWeight > 0f) hasNormal = true;
            if (!hasNormal && piecePrefab != null)
                AddTestSpawnRow(piecePrefab, 1f, 0f, SisyPieceRole.Normal);
            AddTestSpawnRows(functionalPieces, SisyPieceRole.Functional);
            AddTestSpawnRows(specialPieces, SisyPieceRole.Special);
            RefreshTestDefaultWeights();
        }

        private void AddTestSpawnRows(SisyPieceSpawnEntry[] entries, SisyPieceRole role)
        {
            if (entries == null) return;
            foreach (SisyPieceSpawnEntry entry in entries)
                if (entry != null && entry.prefab != null)
                    AddTestSpawnRow(entry.prefab, entry.weight, entry.minPlayerHeightMeters, role);
        }

        private void AddTestSpawnRow(FallingPiece prefab, float weight, float minHeight, SisyPieceRole role)
        {
            string key = SisyPixelPieceArt.IdentityOf(prefab);
            Sprite sprite = string.IsNullOrEmpty(key) ? null : SisyPixelPieceArt.GetSprite(key);
            if (sprite == null)
            {
                SpriteRenderer renderer = prefab.visual != null
                    ? prefab.visual : prefab.GetComponentInChildren<SpriteRenderer>(true);
                if (renderer != null) sprite = renderer.sprite;
            }

            string label = string.IsNullOrEmpty(key) ? prefab.name
                : key.Replace("normal_", "").Replace("_", " ");
            if (!string.IsNullOrEmpty(label))
                label = char.ToUpperInvariant(label[0]) + label.Substring(1);

            testSpawnRows.Add(new TestSpawnRow
            {
                prefab = prefab, name = label, sprite = sprite, role = role,
                defaultWeight = Mathf.Max(0f, weight), minHeight = Mathf.Max(0f, minHeight)
            });
        }

        private void RefreshTestDefaultWeights()
        {
            if (session == null || session.config == null || player == null) return;
            float groundTop = worldGround != null ? worldGround.bounds.max.y : 0f;
            float height = Mathf.Max(0f, (player.transform.position.y - groundTop) /
                Mathf.Max(0.01f, session.config.unitsPerMeter));
            SisySpawnRules.GetNonNormalChances(session.config, height,
                session.config.firstRestMeters, out float functionalChance, out float specialChance);

            float normalTotal = 0f, functionalTotal = 0f, specialTotal = 0f;
            foreach (TestSpawnRow row in testSpawnRows)
            {
                if (row.role == SisyPieceRole.Normal) normalTotal += row.defaultWeight;
                else if (height + 0.0001f >= row.minHeight)
                {
                    if (row.role == SisyPieceRole.Functional) functionalTotal += row.defaultWeight;
                    else if (row.role == SisyPieceRole.Special) specialTotal += row.defaultWeight;
                }
            }
            if (functionalTotal <= 0f) functionalChance = 0f;
            if (specialTotal <= 0f) specialChance = 0f;
            float normalChance = Mathf.Max(0f, 1f - functionalChance - specialChance);

            foreach (TestSpawnRow row in testSpawnRows)
            {
                float total = row.role == SisyPieceRole.Normal ? normalTotal
                    : row.role == SisyPieceRole.Functional ? functionalTotal : specialTotal;
                float chance = row.role == SisyPieceRole.Normal ? normalChance
                    : row.role == SisyPieceRole.Functional ? functionalChance : specialChance;
                bool eligible = row.role == SisyPieceRole.Normal || height + 0.0001f >= row.minHeight;
                row.weight = eligible && total > 0f
                    ? 100f * chance * row.defaultWeight / total : 0f;
            }
        }

        private float TestSpawnWeightSum()
        {
            float sum = 0f;
            foreach (TestSpawnRow row in testSpawnRows)
                if (row.prefab != null) sum += Mathf.Max(0f, row.weight);
            return sum;
        }

        private FallingPiece SelectTestSpawnPrefab()
        {
            float sum = TestSpawnWeightSum();
            if (sum <= 0f) return null;
            float roll = Random.value * sum;
            FallingPiece fallback = null;
            foreach (TestSpawnRow row in testSpawnRows)
            {
                if (row.prefab == null || row.weight <= 0f) continue;
                fallback = row.prefab;
                roll -= row.weight;
                if (roll <= 0f) return row.prefab;
            }
            return fallback;
        }

        private void OnGUI()
        {
            if (!testSpawnMenuOpen || session == null || session.IsChallenge ||
                !session.IsPlaying || SisySettingsMenu.IsOpen) return;

            // Fit a two-column panel to the Game view, including smaller
            // recording resolutions. Closing it leaves no HUD elements.
            const float width = 880f;
            int rowsPerColumn = Mathf.Max(1, (testSpawnRows.Count + 1) / 2);
            float height = 112f + rowsPerColumn * 44f;
            float scale = Mathf.Min(1f, (Screen.width - 16f) / width,
                (Screen.height - 16f) / height);
            if (scale <= 0f) return;
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            int oldDepth = GUI.depth;
            GUI.depth = -20;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - width * scale) * 0.5f,
                    (Screen.height - height * scale) * 0.5f, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));
            try
            {
                GUI.color = new Color(0.035f, 0.055f, 0.09f, 0.96f);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(16f, 8f, 480f, 24f), "TEST  /  STONE SPAWN MIX");
                if (GUI.Button(new Rect(width - 94f, 9f, 78f, 26f), "Close F4"))
                    testSpawnMenuOpen = false;
                GUI.Label(new Rect(16f, 36f, width - 32f, 24f), testSpawnOverride
                    ? "CUSTOM: all heights unlocked. Weights are relative; percentages are actual spawn odds."
                    : "DEFAULT: live height-based odds. Move a slider or press Solo to customize.");
                if (GUI.Button(new Rect(16f, 65f, 124f, 26f), "Restore default"))
                {
                    testSpawnOverride = false;
                    RefreshTestDefaultWeights();
                }
                if (GUI.Button(new Rect(148f, 65f, 110f, 26f), "Equal mix"))
                {
                    foreach (TestSpawnRow row in testSpawnRows) row.weight = 10f;
                    testSpawnOverride = TestSpawnWeightSum() > 0f;
                }
                GUI.Label(new Rect(272f, 65f, 580f, 26f),
                    "Solo = 100%  |  Existing stones stay unchanged  |  Rain / burst still work");

                for (int i = 0; i < testSpawnRows.Count; i++)
                {
                    TestSpawnRow row = testSpawnRows[i];
                    float x = 16f + (i / rowsPerColumn) * 430f;
                    float y = 99f + (i % rowsPerColumn) * 44f;
                    DrawTestSpawnIcon(row.sprite, new Rect(x, y + 3f, 44f, 34f));
                    GUI.Label(new Rect(x + 48f, y + 8f, 116f, 26f), row.name);
                    float proposed = GUI.HorizontalSlider(new Rect(x + 166f, y + 16f, 114f, 22f),
                        row.weight, 0f, 100f);
                    if (!Mathf.Approximately(proposed, row.weight))
                    {
                        // Never permit the final nonzero weight to be removed.
                        if (TestSpawnWeightSum() - row.weight + proposed > 0.0001f)
                        {
                            row.weight = proposed;
                            testSpawnOverride = true;
                        }
                    }
                    float sum = TestSpawnWeightSum();
                    float percent = sum > 0f ? 100f * row.weight / sum : 0f;
                    GUI.Label(new Rect(x + 283f, y + 7f, 72f, 28f),
                        percent.ToString("0.0") + "%");
                    if (GUI.Button(new Rect(x + 360f, y + 7f, 50f, 27f), "Solo"))
                    {
                        foreach (TestSpawnRow item in testSpawnRows) item.weight = 0f;
                        row.weight = 100f;
                        testSpawnOverride = true;
                    }
                }
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.color = oldColor;
                GUI.depth = oldDepth;
            }
        }

        private static void DrawTestSpawnIcon(Sprite sprite, Rect bounds)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect source = sprite.rect;
            if (source.width <= 0f || source.height <= 0f) return;
            float scale = Mathf.Min(bounds.width / source.width, bounds.height / source.height);
            Rect dest = new Rect(bounds.center.x - source.width * scale * 0.5f,
                bounds.center.y - source.height * scale * 0.5f,
                source.width * scale, source.height * scale);
            Texture2D texture = sprite.texture;
            Rect uv = new Rect(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(dest, texture, uv);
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

        // One shared targeting rule for the white dot and the C-key removal.
        // The closest piece by center wins among pinned colliders within 0.30m
        // of the player collider, preserving the original deletion behavior.
        public FallingPiece FindNearestBreakable(SisyPlayer playerTarget)
        {
            if (playerTarget == null || playerTarget.Hitbox == null ||
                !playerTarget.Hitbox.enabled)
                return null;

            FallingPiece choice = null;
            float best = float.PositiveInfinity;

            foreach (FallingPiece piece in pinned)
            {
                if (piece == null || !piece.IsActive || !piece.IsPinned ||
                    piece.Hitbox == null || !piece.Hitbox.enabled ||
                    !piece.gameObject.activeInHierarchy)
                    continue;

                ColliderDistance2D distance = playerTarget.Hitbox.Distance(piece.Hitbox);
                if (distance.distance > 0.30f)
                    continue;

                float sqr =
                    (playerTarget.transform.position - piece.transform.position).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    choice = piece;
                }
            }

            return choice;
        }

        // Shared cooldown formula: Normal 0.5s; Functional/Special 3s,
        // then the hard-only ability multiplies the result by 1/0.7/0.3.
        public static float CalculateBreakCooldownSeconds(
            SisyGameConfig config, SisyPieceRole role, float multiplier)
        {
            if (config == null) return 0f;
            float baseSeconds = role == SisyPieceRole.Normal
                ? config.challengeNormalBreakCooldownSeconds
                : config.challengeEffectBreakCooldownSeconds;
            return Mathf.Max(0f, baseSeconds) *
                Mathf.Clamp(multiplier, 0f, 1f);
        }

        public bool BreakNearest(SisyPlayer playerTarget)
        {
            if (!BreakReady)
                return false;

            FallingPiece choice = FindNearestBreakable(playerTarget);
            if (choice == null)
                return false;

            // Cache the role before pooling resets the piece.
            SisyPieceRole removedRole = choice.Role;
            Recycle(choice);

            if (session != null && session.IsChallenge &&
                session.config != null)
            {
                float multiplier = session.PlayerStats != null
                    ? session.PlayerStats.BreakCooldownMultiplier
                    : 1f;
                lastBreakCooldownSeconds = CalculateBreakCooldownSeconds(
                    session.config, removedRole, multiplier);
                nextBreakAllowedAt = Time.time + lastBreakCooldownSeconds;
            }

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

            pool.Return(piece, piecePrefab);
        }

    }
}
