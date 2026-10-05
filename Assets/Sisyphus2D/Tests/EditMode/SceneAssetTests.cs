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
