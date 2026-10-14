using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Sisyphus2D.Tests
{
    public class SceneAssetTests
    {
        [Test] public void SpawnBoundsFollowSceneGeometryInsteadOfStaleConfig()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            var ground = new GameObject("Bounds test ground");
            var cameraObject = new GameObject("Bounds test camera");
            var pieceObject = new GameObject("Bounds test piece");
            try
            {
                config.worldWidth = 100f;
                ground.transform.position = new Vector3(10f, -1f, 0f);
                var bounds = ground.AddComponent<BoxCollider2D>();
                bounds.size = new Vector2(8f, 1f);
                var camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.transform.position = new Vector3(10f, 40f, -10f);
                pieceObject.AddComponent<BoxCollider2D>();
                pieceObject.AddComponent<SpriteRenderer>();
                var piece = pieceObject.AddComponent<FallingPiece>();
                Physics2D.SyncTransforms();
                for (int i = 0; i < 100; i++)
                {
                    Vector2 position = SisySpawnRules.Position(config, piece, 1f, 10f, camera, false, 20f, bounds);
                    Assert.That(position.x, Is.InRange(6.5f, 13.5f));
                    Assert.LessOrEqual(position.y, 19.42f + 0.0001f);
                }
            }
            finally
            {
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(ground);
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(pieceObject);
            }
        }

        [Test] public void NonNormalPieceChanceUsesLongSpecialRampAndHellCap()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            try
            {
                config.nonNormalRampMeters = 90f;
                config.maxFunctionalPieceChance = 0.15f;
                config.maxSpecialPieceChance = 0.06f;
                config.specialMainRampStartMeters = 70f;
                config.specialHellStartMeters = 600f;
                config.specialHellChance = 0.90f;

                float functional;
                float special;

                SisySpawnRules.GetNonNormalChances(
                    config, 29.9f, 30f, out functional, out special);
                Assert.AreEqual(0f, functional, 0.0001f);
                Assert.AreEqual(0f, special, 0.0001f);

                // Early ramp: 30m -> 70m reaches 6%.
                SisySpawnRules.GetNonNormalChances(
                    config, 60f, 30f, out functional, out special);
                Assert.AreEqual(0.05f, functional, 0.0001f);
                Assert.AreEqual(0.045f, special, 0.0001f);

                SisySpawnRules.GetNonNormalChances(
                    config, 70f, 30f, out functional, out special);
                Assert.AreEqual(0.0666667f, functional, 0.0002f);
                Assert.AreEqual(0.06f, special, 0.0001f);

                // Long linear ramp: 70m -> 600m reaches 90%.
                SisySpawnRules.GetNonNormalChances(
                    config, 120f, 30f, out functional, out special);
                Assert.AreEqual(0.15f, functional, 0.0001f);
                Assert.AreEqual(0.1392453f, special, 0.0002f);

                SisySpawnRules.GetNonNormalChances(
                    config, 600f, 30f, out functional, out special);
                Assert.AreEqual(0.05f, functional, 0.0001f);
                Assert.AreEqual(0.90f, special, 0.0001f);

                // Hell mode remains capped through 600-700m and beyond.
                SisySpawnRules.GetNonNormalChances(
                    config, 700f, 30f, out functional, out special);
                Assert.AreEqual(0.05f, functional, 0.0001f);
                Assert.AreEqual(0.90f, special, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void SpecialChanceRisesByEqualAmountEveryFiftyMeters()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            try
            {
                config.maxFunctionalPieceChance = 0.15f;
                config.maxSpecialPieceChance = 0.06f;
                config.specialMainRampStartMeters = 70f;
                config.specialHellStartMeters = 600f;
                config.specialHellChance = 0.90f;

                float ignored;
                float previous;
                SisySpawnRules.GetNonNormalChances(
                    config, 70f, 30f, out ignored, out previous);

                float expectedStep = (0.90f - 0.06f) * (50f / (600f - 70f));

                for (float height = 120f; height <= 570f; height += 50f)
                {
                    float current;
                    SisySpawnRules.GetNonNormalChances(
                        config, height, 30f, out ignored, out current);

                    Assert.AreEqual(
                        expectedStep,
                        current - previous,
                        0.0002f,
                        "Special share should rise by the same amount every 50m.");

                    previous = current;
                }
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void TemporaryAnchorFactoryCreatesTimedFunctionalPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.temporaryAnchorLifetimeSeconds = 5f;
                config.temporaryAnchorWarningSeconds = 2f;
                piece = SisyFunctionalPieceFactory.CreateTemporaryAnchorTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Functional, piece.Role);
                Assert.AreEqual(SisyPieceShape.Rectangle, piece.Shape);

                var feature = piece.GetComponent<SisyTemporaryAnchorFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(5f, feature.pinnedLifetimeSeconds, 0.0001f);
                Assert.AreEqual(2f, feature.warningSeconds, 0.0001f);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void BounceFactoryCreatesFunctionalLaunchPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.bouncePieceLaunchSpeed = 14.5f;
                piece = SisyFunctionalPieceFactory.CreateBounceTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Functional, piece.Role);
                Assert.AreEqual(SisyPieceShape.Rectangle, piece.Shape);

                var feature = piece.GetComponent<SisyBounceFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(14.5f, feature.launchSpeed, 0.0001f);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void RotatingAnchorFactoryCreatesSpecialPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.rotatingSpecialMinDegreesPerSecond = 18f;
                config.rotatingSpecialMaxDegreesPerSecond = 130f;
                piece = SisySpecialPieceFactory.CreateRotatingAnchorTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Special, piece.Role);
                Assert.AreEqual(SisyPieceShape.Rectangle, piece.Shape);

                var feature = piece.GetComponent<SisyRotatingAnchorFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(18f, feature.minDegreesPerSecond, 0.0001f);
                Assert.AreEqual(130f, feature.maxDegreesPerSecond, 0.0001f);
                Assert.AreEqual(0f, feature.CurrentDegreesPerSecond, 0.0001f);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void BombAnchorFactoryCreatesTriggeredSpecialPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.bombAnchorFuseSeconds = 3f;
                config.bombAnchorWarningSeconds = 1f;
                config.bombAnchorExplosionRadius = 2.8f;
                config.bombAnchorPlayerKnockbackSpeed = 11f;

                piece = SisySpecialPieceFactory.CreateBombAnchorTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Special, piece.Role);
                Assert.AreEqual(SisyPieceShape.Square, piece.Shape);

                var feature = piece.GetComponent<SisyBombAnchorFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(3f, feature.fuseSeconds, 0.0001f);
                Assert.AreEqual(1f, feature.warningSeconds, 0.0001f);
                Assert.AreEqual(2.8f, feature.explosionRadius, 0.0001f);
                Assert.AreEqual(11f, feature.playerKnockbackSpeed, 0.0001f);
                Assert.IsFalse(feature.FuseStarted);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void MovingAnchorFactoryCreatesSpecialPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.movingSpecialMinSpeed = 0.75f;
                config.movingSpecialMaxSpeed = 2.8f;
                config.movingSpecialTravelDistance = 2.6f;

                piece = SisySpecialPieceFactory.CreateMovingAnchorTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Special, piece.Role);
                Assert.AreEqual(SisyPieceShape.Rectangle, piece.Shape);

                var feature = piece.GetComponent<SisyMovingAnchorFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(0.75f, feature.minSpeed, 0.0001f);
                Assert.AreEqual(2.8f, feature.maxSpeed, 0.0001f);
                Assert.AreEqual(2.6f, feature.travelDistance, 0.0001f);
                Assert.AreEqual(0f, feature.CurrentSpeed, 0.0001f);
                Assert.AreEqual(0, feature.CurrentDirection);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void PhaseAnchorFactoryCreatesCyclingSpecialPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.phaseSpecialSolidSeconds = 3f;
                config.phaseSpecialWarningSeconds = 1f;
                config.phaseSpecialIntangibleSeconds = 1.5f;

                piece = SisySpecialPieceFactory.CreatePhaseAnchorTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Special, piece.Role);
                Assert.AreEqual(SisyPieceShape.Rectangle, piece.Shape);

                var feature = piece.GetComponent<SisyPhaseAnchorFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(3f, feature.solidSeconds, 0.0001f);
                Assert.AreEqual(1f, feature.warningSeconds, 0.0001f);
                Assert.AreEqual(1.5f, feature.intangibleSeconds, 0.0001f);
                Assert.AreEqual(SisyPhaseAnchorFeature.PhaseState.Solid, feature.CurrentState);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void MagnetAnchorFactoryCreatesAttractionSpecialPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.magnetSpecialRadius = 5f;
                config.magnetSpecialAcceleration = 7f;

                piece = SisySpecialPieceFactory.CreateMagnetAnchorTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Special, piece.Role);
                Assert.AreEqual(SisyPieceShape.Circle, piece.Shape);

                var feature = piece.GetComponent<SisyMagnetAnchorFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(5f, feature.radius, 0.0001f);
                Assert.AreEqual(7f, feature.acceleration, 0.0001f);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void RepulsorAnchorFactoryCreatesPulseSpecialPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.repulsorSpecialRadius = 5f;
                config.repulsorSpecialPulseIntervalSeconds = 1.2f;
                config.repulsorSpecialImpulse = 4.5f;

                piece = SisySpecialPieceFactory.CreateRepulsorAnchorTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Special, piece.Role);
                Assert.AreEqual(SisyPieceShape.Square, piece.Shape);

                var feature = piece.GetComponent<SisyRepulsorAnchorFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(5f, feature.radius, 0.0001f);
                Assert.AreEqual(1.2f, feature.pulseIntervalSeconds, 0.0001f);
                Assert.AreEqual(4.5f, feature.impulse, 0.0001f);
                Assert.AreEqual(0f, feature.PulseRemaining, 0.0001f);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void JesterBombFactoryCreatesAutonomousLateGameSpecialPiece()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.jesterSpecialMinFuseSeconds = 5f;
                config.jesterSpecialMaxFuseSeconds = 12f;
                config.jesterSpecialWarningSeconds = 0.8f;
                config.jesterSpecialExplosionRadius = 3.2f;
                config.jesterSpecialPlayerKnockbackSpeed = 12f;

                piece = SisySpecialPieceFactory.CreateJesterBombTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Special, piece.Role);
                Assert.AreEqual(SisyPieceShape.Circle, piece.Shape);

                var feature = piece.GetComponent<SisyJesterBombFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(5f, feature.minFuseSeconds, 0.0001f);
                Assert.AreEqual(12f, feature.maxFuseSeconds, 0.0001f);
                Assert.AreEqual(0.8f, feature.warningSeconds, 0.0001f);
                Assert.AreEqual(3.2f, feature.explosionRadius, 0.0001f);
                Assert.AreEqual(12f, feature.playerKnockbackSpeed, 0.0001f);
                Assert.AreEqual(0f, feature.FuseRemaining, 0.0001f);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void HeightGatedSpawnEntryUnlocksAtConfiguredHeight()
        {
            var go = new GameObject("Height gated special");
            try
            {
                go.AddComponent<CircleCollider2D>();
                go.AddComponent<SpriteRenderer>();
                FallingPiece piece = go.AddComponent<FallingPiece>();

                var entries = new[]
                {
                    new SisyPieceSpawnEntry(piece, 1f, 400f)
                };

                Assert.IsFalse(SisySpawnRules.HasSource(entries, 399.9f));
                Assert.IsNull(SisySpawnRules.Select(entries, 399.9f));

                Assert.IsTrue(SisySpawnRules.HasSource(entries, 400f));
                Assert.AreSame(piece, SisySpawnRules.Select(entries, 400f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test] public void CorruptAnchorFactoryCreatesLateGameStructureAttacker()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            FallingPiece piece = null;
            try
            {
                config.corruptSpecialRadius = 4.5f;
                config.corruptSpecialPulseIntervalSeconds = 2.5f;
                config.corruptSpecialDurationSeconds = 4f;
                config.corruptSpecialDegreesPerSecond = 75f;

                piece = SisySpecialPieceFactory.CreateCorruptAnchorTemplate(null, config);

                Assert.IsNotNull(piece);
                Assert.IsFalse(piece.gameObject.activeSelf);
                Assert.AreEqual(SisyPieceRole.Special, piece.Role);
                Assert.AreEqual(SisyPieceShape.Trapezoid, piece.Shape);

                var feature = piece.GetComponent<SisyCorruptAnchorFeature>();
                Assert.IsNotNull(feature);
                Assert.AreEqual(4.5f, feature.radius, 0.0001f);
                Assert.AreEqual(2.5f, feature.pulseIntervalSeconds, 0.0001f);
                Assert.AreEqual(4f, feature.corruptionDurationSeconds, 0.0001f);
                Assert.AreEqual(75f, feature.corruptionDegreesPerSecond, 0.0001f);
                Assert.AreEqual(0f, feature.PulseRemaining, 0.0001f);
            }
            finally
            {
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void RotatingAnchorRollsSpeedOnlyWhenPinned()
        {
            var go = new GameObject("Rotating special roll test");
            try
            {
                var feature = go.AddComponent<SisyRotatingAnchorFeature>();
                feature.minDegreesPerSecond = 18f;
                feature.maxDegreesPerSecond = 130f;

                feature.OnRented(null);
                Assert.AreEqual(0f, feature.CurrentDegreesPerSecond, 0.0001f);

                for (int i = 0; i < 32; i++)
                {
                    feature.OnPinned(null);
                    Assert.That(feature.CurrentDegreesPerSecond, Is.InRange(18f, 130f));
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test] public void TestLaunchPadDefaultsTo120Meters()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            SisyTestLaunchPad pad = null;
            try
            {
                Assert.AreEqual(120f, SisyTestLaunchPadFactory.DefaultLaunchHeightMeters, 0.0001f);
                pad = SisyTestLaunchPadFactory.Create(null, config);
                Assert.IsNotNull(pad);
                Assert.AreEqual(120f, pad.launchHeightMeters, 0.0001f);
            }
            finally
            {
                if (pad != null) Object.DestroyImmediate(pad.gameObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void SecondRestStationFactoryUsesSameLifecycleTuning()
        {
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            var sessionObject = new GameObject("Second rest test session");
            var playerObject = new GameObject("Second rest test player");
            sessionObject.SetActive(false);
            playerObject.SetActive(false);
            SisyRestStation station = null;
            try
            {
                config.unitsPerMeter = 1f;
                config.secondRestMeters = 100f;
                config.restRetireDistanceMeters = 7f;
                config.restRetireDelaySeconds = 15f;

                var session = sessionObject.AddComponent<SisyGameSession>();
                session.config = config;

                var player = playerObject.AddComponent<SisyPlayer>();
                player.visual = playerObject.AddComponent<SpriteRenderer>();
                player.session = session;
                session.player = player;

                station = SisyRestStationFactory.Create(
                    null, session, player, config, 2, config.secondRestMeters);

                Assert.IsNotNull(station);
                Assert.AreEqual(2, station.stationIndex);
                Assert.AreEqual(100f, station.transform.position.y, 0.0001f);
                Assert.AreEqual(7f, station.retireDistanceWorld, 0.0001f);
                Assert.AreEqual(15f, station.retireDelaySeconds, 0.0001f);
                Assert.IsNotNull(station.supportCollider);
                Assert.IsNotNull(station.supportEffector);
                Assert.IsNotNull(station.GetComponentInChildren<SisyNpc>(true));
            }
            finally
            {
                if (station != null) Object.DestroyImmediate(station.gameObject);
                Object.DestroyImmediate(playerObject);
                Object.DestroyImmediate(sessionObject);
                Object.DestroyImmediate(config);
            }
        }

        [Test] public void OpeningNpcOffersOneUpgradeForEveryAbility()
        {
            var definition = Resources.Load<SisyNpcDefinition>("Npc/OpeningGuide");
            Assert.IsNotNull(definition);
            Assert.IsTrue(definition.oneShot);
            Assert.IsFalse(definition.requireResting);
            Assert.IsNotNull(definition.offers);
            Assert.AreEqual(6, definition.offers.Length);

            bool[] seen = new bool[6];
            foreach (var offer in definition.offers)
            {
                Assert.IsNotNull(offer);
                Assert.AreEqual(SisyGameplayEffectOperation.UpgradeAbility, offer.operation);
                Assert.AreEqual(1, offer.value);
                int index = (int)offer.ability;
                Assert.That(index, Is.InRange(0, 5));
                Assert.IsFalse(seen[index]);
                seen[index] = true;
            }

            for (int i = 0; i < seen.Length; i++)
                Assert.IsTrue(seen[i], "Missing opening offer for ability index " + i);
        }

        [Test] public void GeneratorReusesAuthoredPlayerAndPiecePrefabs()
        {
            const string playerPath = "Assets/Sisyphus2D/Prefabs/SisyPlayer.prefab";
            const string piecePath = "Assets/Sisyphus2D/Prefabs/Pieces/Normal_Square.prefab";
            string playerBefore = File.ReadAllText(playerPath);
            string pieceBefore = File.ReadAllText(piecePath);
            var type = typeof(Sisyphus2D.Editor.SisySceneBuilder);
            var player = (GameObject)type.GetMethod("BuildPlayerPrefab", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, null);
            var piece = (FallingPiece)type.GetMethod("BuildPiecePrefab", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { SisyPieceShape.Square, piecePath });
            Assert.AreEqual(playerPath, AssetDatabase.GetAssetPath(player));
            Assert.AreEqual(piecePath, AssetDatabase.GetAssetPath(piece));
            Assert.AreEqual(playerBefore, File.ReadAllText(playerPath));
            Assert.AreEqual(pieceBefore, File.ReadAllText(piecePath));
            Assert.IsNotNull(player.GetComponent<SisyPlayerAnimation>());
        }
    }
}
