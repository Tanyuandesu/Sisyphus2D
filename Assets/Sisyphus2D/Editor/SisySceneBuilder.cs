#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D.Editor
{
    // Run once on a NEW EMPTY 2D project. No PNG, external package, tags or custom layers.
    public static class SisySceneBuilder
    {
        private const string Root = "Assets/Sisyphus2D";
        private const string ConfigPath = Root + "/Data/SisyGameConfig.asset";
        private const string BoxPath = Root + "/Prefabs/SisyBox.prefab";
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
                GameObject boxPrefab = BuildBoxPrefab();
                GameObject playerPrefab = BuildPlayerPrefab();

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.ambientLight = Color.white;

                GameObject root = new GameObject("SISYPHUS 2D   /   gameplay services");
                SisyInput input = new GameObject("Input  /  keyboard adapter").AddComponent<SisyInput>();
                input.transform.SetParent(root.transform);
                SisyGameSession session = new GameObject("Session  /  100m round").AddComponent<SisyGameSession>();
                session.transform.SetParent(root.transform);
                session.config = config;
                session.input = input;

                GameObject playerObject = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                playerObject.name = "PLAYER  /  touch falling cubes to pin";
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

                GameObject spawnerObject = new GameObject("BOX RAIN  /  pool + stable schedule");
                SisySpawner spawner = spawnerObject.AddComponent<SisySpawner>();
                spawner.session = session;
                spawner.player = player;
                spawner.gameCamera = camera;
                spawner.piecePrefab = boxPrefab.GetComponent<FallingPiece>();
                session.spawner = spawner;

                GameObject environment = new GameObject("WORLD  /  no art dependencies");
                CreateSolid(environment.transform, "Ground", new Vector2(0f, -0.55f),
                    new Vector2(config.worldWidth, 1.1f), new Color(0.19f, 0.29f, 0.37f), true, true);
                float half = config.worldWidth * 0.5f;
                float wallHeight = config.goalMeters * config.unitsPerMeter + 35f;
                CreateSolid(environment.transform, "Left limit", new Vector2(-half - 0.4f, wallHeight * 0.5f),
                    new Vector2(0.8f, wallHeight + 3f), new Color(0.20f, 0.31f, 0.37f), true, false);
                CreateSolid(environment.transform, "Right limit", new Vector2(half + 0.4f, wallHeight * 0.5f),
                    new Vector2(0.8f, wallHeight + 3f), new Color(0.20f, 0.31f, 0.37f), true, false);
                for (int mark = 10; mark < config.goalMeters; mark += 10)
                    CreateSolid(environment.transform, mark + "m / non-colliding guide",
                        new Vector2(0f, mark * config.unitsPerMeter),
                        new Vector2(config.worldWidth, 0.018f), new Color(0.22f, 0.42f, 0.47f), false, false);
                CreateSolid(environment.transform, "100m GOAL / visible finish line",
                    new Vector2(0f, session.GoalHeight), new Vector2(config.worldWidth, 0.10f),
                    new Color(0.48f, 0.97f, 0.75f), false, false);

                GameObject hudObject = new GameObject("HUD  /  removable prototype overlay");
                SisyHUD hud = hudObject.AddComponent<SisyHUD>();
                hud.session = session;
                hud.player = player;
                hud.spawner = spawner;

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Could not save " + ScenePath);
                RegisterBuildScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Sisyphus 2D", "100m scene is ready. Press Play.\n\nS = fast fall. Slide 1x to 6x in the game HUD.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Sisyphus scene generation failed", ex.Message + "\nSee the first red Console error.", "OK");
            }
        }

        [MenuItem("Tools/Sisyphus 2D/02 Open 100m Scene")]
        public static void OpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Sisyphus", "Generate the 100m scene first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { Root, Root + "/Data", Root + "/Prefabs", Root + "/Scenes" })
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

        private static GameObject BuildBoxPrefab()
        {
            GameObject root = new GameObject("SisyBox");
            try
            {
                SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
                renderer.color = new Color(0.96f, 0.75f, 0.44f);
                renderer.sortingOrder = 5;
                BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
                collider.size = Vector2.one;
                Rigidbody2D body = root.AddComponent<Rigidbody2D>();
                body.gravityScale = 2.14f;
                body.mass = 0.7f;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                root.AddComponent<SisyBox>();
                return PrefabUtility.SaveAsPrefabAsset(root, BoxPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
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
                // Eye and body sprites are assigned by small separate runtime components.
                eye.AddComponent<SisyEye>();
                player.eye = eye.transform;
                return PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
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
                // Sprite is assigned only at runtime by SisyPaint. Without an explicit size,
                // Unity can initialize this collider near zero in the generated scene.
                BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
                collider.size = Vector2.one;
                collider.isTrigger = false;
                if (isGround) root.AddComponent<SisyGround>();
            }
            return root;
        }

        private static void RegisterBuildScene()
        {
            EditorBuildSettingsScene[] old = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene item in old)
                if (item.path == ScenePath) return;
            EditorBuildSettingsScene[] next = new EditorBuildSettingsScene[old.Length + 1];
            Array.Copy(old, next, old.Length);
            next[old.Length] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = next;
        }
    }
}
#endif
