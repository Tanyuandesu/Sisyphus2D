#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D.Editor
{
    // White-box scene generator. No imported art, tags or custom layers required.
    public static class SisySceneBuilder
    {
        private const string Root = "Assets/Sisyphus2D";
        private const string ConfigPath = Root + "/Data/SisyGameConfig.asset";
        private const string PieceRoot = Root + "/Prefabs/Pieces";
        private const string PlayerPath = Root + "/Prefabs/SisyPlayer.prefab";
        private const string ScenePath = Root + "/Scenes/Sisyphus_100m.unity";

        [MenuItem("Tools/Sisyphus 2D/01 Generate 100m Scene")]
        public static void GenerateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Sisyphus", "Stop Play mode before generating the scene.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                EnsureFolders();
                SisyGameConfig config = EnsureConfig();
                FallingPiece[] normalPiecePrefabs = BuildNormalPiecePrefabs();
                GameObject playerPrefab = BuildPlayerPrefab();

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.ambientLight = Color.white;

                GameObject root = new GameObject("SISYPHUS 2D   /   gameplay services");

                SisyInput input = new GameObject("Input  /  keyboard adapter").AddComponent<SisyInput>();
                input.transform.SetParent(root.transform);

                SisyGameSession session = new GameObject("Session  /  open progression").AddComponent<SisyGameSession>();
                session.transform.SetParent(root.transform);
                session.config = config;
                session.input = input;

                GameObject playerObject = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                playerObject.name = "PLAYER  /  touch falling pieces to pin";
                playerObject.transform.position = new Vector3(0f, 0.47f, 0f);

                SisyPlayer player = playerObject.GetComponent<SisyPlayer>();
                player.session = session;
                player.input = input;
                session.player = player;

                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(0f, 4f, -10f);

                Camera camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 5f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.052f, 0.105f, 0.17f);

                cameraObject.AddComponent<AudioListener>();

                SisyCamera follow = cameraObject.AddComponent<SisyCamera>();
                follow.target = player;
                follow.config = config;

                GameObject spawnerObject = new GameObject("PIECE RAIN  /  weighted shapes + pooled physics");
                SisySpawner spawner = spawnerObject.AddComponent<SisySpawner>();
                spawner.session = session;
                spawner.player = player;
                spawner.gameCamera = camera;

                // Keep the square fallback for compatibility, but normal gameplay uses the weighted table.
                spawner.piecePrefab = normalPiecePrefabs[0];
                spawner.normalPieces = new[]
                {
                    new SisyPieceSpawnEntry(normalPiecePrefabs[0], 35f),
                    new SisyPieceSpawnEntry(normalPiecePrefabs[1], 25f),
                    new SisyPieceSpawnEntry(normalPiecePrefabs[2], 15f),
                    new SisyPieceSpawnEntry(normalPiecePrefabs[3], 15f),
                    new SisyPieceSpawnEntry(normalPiecePrefabs[4], 10f)
                };
                session.spawner = spawner;

                GameObject environment = new GameObject("WORLD  /  open test height");

                CreateSolid(environment.transform, "Ground", new Vector2(0f, -0.55f),
                    new Vector2(config.worldWidth, 1.1f),
                    new Color(0.19f, 0.29f, 0.37f), true, true);

                float half = config.worldWidth * 0.5f;
                float generatedHeight = config.generatedWorldHeightMeters * config.unitsPerMeter;
                float wallHeight = generatedHeight + 35f;

                CreateSolid(environment.transform, "Left limit",
                    new Vector2(-half - 0.4f, wallHeight * 0.5f),
                    new Vector2(0.8f, wallHeight + 3f),
                    new Color(0.20f, 0.31f, 0.37f), true, false);

                CreateSolid(environment.transform, "Right limit",
                    new Vector2(half + 0.4f, wallHeight * 0.5f),
                    new Vector2(0.8f, wallHeight + 3f),
                    new Color(0.20f, 0.31f, 0.37f), true, false);

                for (int mark = 10; mark <= Mathf.FloorToInt(config.generatedWorldHeightMeters); mark += 10)
                {
                    if (Mathf.Approximately(mark, config.firstRestMeters)) continue;

                    CreateSolid(environment.transform, mark + "m / non-colliding guide",
                        new Vector2(0f, mark * config.unitsPerMeter),
                        new Vector2(config.worldWidth, 0.018f),
                        new Color(0.22f, 0.42f, 0.47f), false, false);
                }

                CreateRestStation(environment.transform, session, player, config);

                GameObject hudObject = new GameObject("HUD  /  removable prototype overlay");
                SisyHUD hud = hudObject.AddComponent<SisyHUD>();
                hud.session = session;
                hud.player = player;
                hud.spawner = spawner;
                hud.restStation = environment.GetComponentInChildren<SisyRestStation>();
                hud.npc = environment.GetComponentInChildren<SisyNpc>();

                EditorSceneManager.MarkSceneDirty(scene);

                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new Exception("Could not save " + ScenePath);

                RegisterBuildScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.DisplayDialog(
                    "Sisyphus 2D",
                    "Open test scene is ready.\n\n" +
                    "Rest Station 01: 30m\n" +
                    "100m is now only a height marker, not an ending.",
                    "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog(
                    "Sisyphus scene generation failed",
                    ex.Message + "\nSee the first red Console error.",
                    "OK");
            }
        }

        [MenuItem("Tools/Sisyphus 2D/02 Open 100m Scene")]
        public static void OpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Sisyphus", "Generate the test scene first.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        private static void EnsureFolders()
        {
            foreach (string folder in new[]
            {
                Root,
                Root + "/Data",
                Root + "/Prefabs",
                PieceRoot,
                Root + "/Scenes"
            })
            {
                if (AssetDatabase.IsValidFolder(folder)) continue;

                string parent = folder.Substring(0, folder.LastIndexOf('/'));
                string leaf = folder.Substring(folder.LastIndexOf('/') + 1);
                AssetDatabase.CreateFolder(parent, leaf);
            }
        }

        private static SisyGameConfig EnsureConfig()
        {
            SisyGameConfig config = AssetDatabase.LoadAssetAtPath<SisyGameConfig>(ConfigPath);
            if (config != null) return config;

            config = ScriptableObject.CreateInstance<SisyGameConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        private static FallingPiece[] BuildNormalPiecePrefabs()
        {
            return new[]
            {
                BuildPiecePrefab(SisyPieceShape.Square, PieceRoot + "/Normal_Square.prefab"),
                BuildPiecePrefab(SisyPieceShape.Rectangle, PieceRoot + "/Normal_Rectangle.prefab"),
                BuildPiecePrefab(SisyPieceShape.Trapezoid, PieceRoot + "/Normal_Trapezoid.prefab"),
                BuildPiecePrefab(SisyPieceShape.Triangle, PieceRoot + "/Normal_Triangle.prefab"),
                BuildPiecePrefab(SisyPieceShape.Circle, PieceRoot + "/Normal_Circle.prefab")
            };
        }

        private static FallingPiece BuildPiecePrefab(SisyPieceShape shape, string path)
        {
            GameObject root = new GameObject("Normal_" + shape);

            try
            {
                SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
                renderer.color = new Color(0.96f, 0.75f, 0.44f);
                renderer.sortingOrder = 5;

                AddShapeCollider(root, shape);

                Rigidbody2D body = root.AddComponent<Rigidbody2D>();
                body.gravityScale = 2.14f;
                body.mass = 0.7f;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;

                FallingPiece piece = shape == SisyPieceShape.Square
                    ? (FallingPiece)root.AddComponent<SisyBox>()
                    : root.AddComponent<FallingPiece>();

                piece.shape = shape;
                piece.visual = renderer;

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                return prefab.GetComponent<FallingPiece>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void AddShapeCollider(GameObject root, SisyPieceShape shape)
        {
            switch (shape)
            {
                case SisyPieceShape.Rectangle:
                {
                    BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
                    collider.size = new Vector2(1.625f, 0.75f);
                    break;
                }

                case SisyPieceShape.Trapezoid:
                {
                    PolygonCollider2D collider = root.AddComponent<PolygonCollider2D>();
                    collider.points = new[]
                    {
                        new Vector2(-0.625f, -0.50f),
                        new Vector2( 0.625f, -0.50f),
                        new Vector2( 0.419f,  0.50f),
                        new Vector2(-0.419f,  0.50f)
                    };
                    break;
                }

                case SisyPieceShape.Triangle:
                {
                    PolygonCollider2D collider = root.AddComponent<PolygonCollider2D>();
                    collider.points = new[]
                    {
                        new Vector2(-0.5625f, -0.5625f),
                        new Vector2( 0.5625f, -0.5625f),
                        new Vector2( 0f,       0.5625f)
                    };
                    break;
                }

                case SisyPieceShape.Circle:
                {
                    CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
                    collider.radius = 0.5f;
                    break;
                }

                case SisyPieceShape.Square:
                default:
                {
                    BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
                    collider.size = Vector2.one;
                    break;
                }
            }
        }

        private static void CreateRestStation(Transform parent, SisyGameSession session,
            SisyPlayer player, SisyGameConfig config)
        {
            float stationHeight = config.firstRestMeters * config.unitsPerMeter;

            GameObject station = new GameObject("REST STATION 01  /  " + config.firstRestMeters.ToString("0") + "m");
            station.transform.SetParent(parent, false);
            station.transform.position = new Vector3(0f, stationHeight, 0f);

            SisyRestStation rest = station.AddComponent<SisyRestStation>();
            rest.session = session;
            rest.player = player;
            rest.stationHeightWorld = stationHeight;
            rest.resumeHeightWorld = config.restResumeHeightMeters * config.unitsPerMeter;
            rest.retireDistanceWorld = config.restRetireDistanceMeters * config.unitsPerMeter;
            rest.retireDelaySeconds = config.restRetireDelaySeconds;
            rest.blinkSeconds = config.restBlinkSeconds;
            rest.halfTransparentSeconds = config.restHalfTransparentSeconds;
            rest.fadeRoot = station.transform;

            GameObject platform = new GameObject("One-way rest platform");
            platform.transform.SetParent(station.transform, false);
            platform.transform.localScale = new Vector3(config.worldWidth, 0.65f, 1f);

            SpriteRenderer sr = platform.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.35f, 0.78f, 0.88f);
            sr.sortingOrder = 2;

            SisyPaint paint = platform.AddComponent<SisyPaint>();
            paint.tint = sr.color;

            BoxCollider2D platformCollider = platform.AddComponent<BoxCollider2D>();
            platformCollider.size = Vector2.one;
            platformCollider.isTrigger = false;
            platformCollider.usedByEffector = true;

            PlatformEffector2D effector = platform.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            platform.AddComponent<SisyGround>();

            SisyRestPlatform restPlatform = platform.AddComponent<SisyRestPlatform>();
            restPlatform.station = rest;

            rest.supportCollider = platformCollider;
            rest.supportEffector = effector;
            rest.supportRoot = platform.transform;

            // Prototype NPC: intentionally simple presentation, no Rigidbody2D.
            // Being a child of the rest station means it stays with the station
            // and fades together with it when the station retires.
            GameObject npcObject = new GameObject("NPC 01  /  prototype ability provider");
            npcObject.transform.SetParent(station.transform, false);
            npcObject.transform.localPosition = new Vector3(-4.5f, 0.90f, 0f);
            npcObject.transform.localScale = new Vector3(0.72f, 1.15f, 1f);

            SpriteRenderer npcRenderer = npcObject.AddComponent<SpriteRenderer>();
            SisyVisual.Setup(
                npcRenderer,
                new Color(0.78f, 0.46f, 0.92f),
                12);

            SisyNpc npc = npcObject.AddComponent<SisyNpc>();
            npc.session = session;
            npc.player = player;
            npc.npcId = "rest_01_wanderer";
            npc.displayName = "Wanderer";
            npc.oneShot = true;
            npc.requireResting = true;
            npc.interactionRadius = 2.2f;
            npc.offers = new[]
            {
                new SisyGameplayEffect
                {
                    id = "rest01_slope_grip",
                    operation = SisyGameplayEffectOperation.UpgradeAbility,
                    ability = SisyAbilityType.SlopeGrip,
                    value = 1
                },
                new SisyGameplayEffect
                {
                    id = "rest01_jump_power",
                    operation = SisyGameplayEffectOperation.UpgradeAbility,
                    ability = SisyAbilityType.JumpPower,
                    value = 1
                },
                new SisyGameplayEffect
                {
                    id = "rest01_air_control",
                    operation = SisyGameplayEffectOperation.UpgradeAbility,
                    ability = SisyAbilityType.AirControl,
                    value = 1
                },
                new SisyGameplayEffect
                {
                    id = "rest01_anchor_capacity",
                    operation = SisyGameplayEffectOperation.UpgradeAbility,
                    ability = SisyAbilityType.AnchorCapacity,
                    value = 1
                },
                new SisyGameplayEffect
                {
                    id = "rest01_fast_fall",
                    operation = SisyGameplayEffectOperation.UpgradeAbility,
                    ability = SisyAbilityType.FastFall,
                    value = 1
                }
            };
        }

        private static GameObject BuildPlayerPrefab()
        {
            GameObject root = new GameObject("SisyPlayer");

            try
            {
                Rigidbody2D body = root.AddComponent<Rigidbody2D>();
                body.gravityScale = 2f;
                body.freezeRotation = true;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;

                BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(0.60f, 0.86f);

                SisyPlayer player = root.AddComponent<SisyPlayer>();

                GameObject bodyVisual = new GameObject("BODY / sprite may be replaced later");
                bodyVisual.transform.SetParent(root.transform, false);
                bodyVisual.transform.localScale = new Vector3(0.60f, 0.86f, 1f);

                SpriteRenderer renderer = bodyVisual.AddComponent<SpriteRenderer>();
                renderer.color = new Color(0.96f, 0.47f, 0.44f);
                renderer.sortingOrder = 20;
                player.visual = renderer;

                GameObject eye = new GameObject("EYE / faces moving direction");
                eye.transform.SetParent(root.transform, false);
                eye.transform.localPosition = new Vector3(0.13f, 0.16f, -0.01f);
                eye.transform.localScale = new Vector3(0.085f, 0.085f, 1f);

                SpriteRenderer eyeRenderer = eye.AddComponent<SpriteRenderer>();
                eyeRenderer.color = Color.white;
                eye.AddComponent<SisyEye>();
                player.eye = eye.transform;

                // The animation component is harmless during the white-box phase.
                // Once PixelLab strips exist under Resources/PlayerAnimation it replaces
                // only the visual, while gameplay physics/collider settings stay unchanged.
                SisyPlayerAnimation animation = root.AddComponent<SisyPlayerAnimation>();
                animation.player = player;
                animation.visual = renderer;
                animation.frameWidth = 180;
                animation.frameHeight = 180;
                animation.pixelsPerUnit = 140f;
                animation.airborneFrame = 3;

                return PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateSolid(Transform parent, string name, Vector2 position,
            Vector2 scale, Color color, bool collidable, bool isGround)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(position.x, position.y, 0f);
            root.transform.localScale = new Vector3(scale.x, scale.y, 1f);

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.color = color;
            sr.sortingOrder = isGround ? 0 : -2;

            SisyPaint paint = root.AddComponent<SisyPaint>();
            paint.tint = color;

            if (collidable)
            {
                BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
                collider.size = Vector2.one;
                collider.isTrigger = false;

                if (isGround)
                    root.AddComponent<SisyGround>();
            }

            return root;
        }

        private static void RegisterBuildScene()
        {
            EditorBuildSettingsScene[] old = EditorBuildSettings.scenes;

            foreach (EditorBuildSettingsScene item in old)
            {
                if (item.path == ScenePath) return;
            }

            EditorBuildSettingsScene[] next = new EditorBuildSettingsScene[old.Length + 1];
            Array.Copy(old, next, old.Length);
            next[old.Length] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = next;
        }
    }
}
#endif
