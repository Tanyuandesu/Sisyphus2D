using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

namespace Sisyphus2D.Tests
{
    public class GameplayIntegrationTests
    {
        private readonly List<Object> owned = new List<Object>();
        private SisyGameSession session;
        private SisyPlayer player;
        private SisyInput input;

        [UnitySetUp] public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            var config = ScriptableObject.CreateInstance<SisyGameConfig>();
            owned.Add(config);
            var services = NewObject("Test session");
            services.SetActive(false);
            session = services.AddComponent<SisyGameSession>();
            session.config = config;
            input = services.AddComponent<SisyInput>();
            input.enabled = false;
            session.input = input;
            var actor = NewObject("Test player");
            actor.SetActive(false);
            player = actor.AddComponent<SisyPlayer>();
            player.visual = actor.AddComponent<SpriteRenderer>();
            player.session = session;
            player.input = input;
            session.player = player;
            services.SetActive(true);
            actor.SetActive(true);
            player.GetComponent<Rigidbody2D>().simulated = false;
            yield return null;
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            foreach (var item in owned) if (item != null) Object.Destroy(item);
            owned.Clear();
            Time.timeScale = 1f;
            var loadedScene = SceneManager.GetSceneByName("Sisyphus_100m");
            if (loadedScene.IsValid() && loadedScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loadedScene);
            yield return null;
        }

        private GameObject NewObject(string name)
        {
            var go = new GameObject(name);
            owned.Add(go);
            return go;
        }

        private SisyNpc Npc(float x)
        {
            var npc = NewObject("Test NPC").AddComponent<SisyNpc>();
            npc.session = session;
            npc.player = player;
            npc.requireResting = false;
            npc.transform.position = new Vector3(x, 0, 0);
            npc.offers = new[] { new SisyGameplayEffect { ability = SisyAbilityType.JumpPower } };
            return npc;
        }

        [UnityTest] public IEnumerator OneShotRejectsCapAndCannotBeConsumedReentrantly()
        {
            var npc = Npc(0);
            session.SetAbilityLevel(SisyAbilityType.JumpPower, 2);
            SisyGameplayEffectResult result;
            SisyNpcOfferFailure failure;
            Assert.IsFalse(npc.TryApplyOffer(0, out result, out failure));
            Assert.AreEqual(SisyNpcOfferFailure.NoChange, failure);
            Assert.IsFalse(npc.IsConsumed);
            session.SetAbilityLevel(SisyAbilityType.JumpPower, 0);
            bool nestedSucceeded = true;
            session.GameplayEffectApplied += _ => {
                SisyGameplayEffectResult nested;
                nestedSucceeded = npc.TryApplyOffer(0, out nested);
            };
            Assert.IsTrue(npc.TryApplyOffer(0, out result));
            Assert.IsFalse(nestedSucceeded);
            Assert.AreEqual(1, session.AbilityLevels.jumpPower);
            Assert.IsTrue(npc.IsConsumed);
            yield return null;
        }

        [UnityTest] public IEnumerator NearestSelectionTracksAvailabilityAndDistance()
        {
            var first = Npc(1);
            var second = Npc(2);
            Assert.AreSame(first, SisyNpcInteraction.FindNearest(session, player, true));
            first.gameObject.SetActive(false);
            Assert.AreSame(second, SisyNpcInteraction.FindNearest(session, player, true));
            second.transform.position = new Vector3(10, 0, 0);
            Assert.IsNull(SisyNpcInteraction.FindNearest(session, player, true));
            SisyGameplayEffectResult result;
            SisyNpcOfferFailure failure;
            Assert.IsFalse(second.TryApplyOffer(0, out result, out failure));
            Assert.AreEqual(SisyNpcOfferFailure.TooFar, failure);
            session.TogglePause();
            Assert.IsFalse(second.TryApplyOffer(0, out result, out failure));
            Assert.AreEqual(SisyNpcOfferFailure.Paused, failure);
            session.TogglePause();
            yield return null;
        }

        [UnityTest] public IEnumerator RestLandingFreshJumpAndRetirementUseExistingRules()
        {
            var go = NewObject("Test station");
            go.SetActive(false);
            var station = go.AddComponent<SisyRestStation>();
            station.session = session;
            station.player = player;
            station.supportCollider = go.AddComponent<BoxCollider2D>();
            station.supportRoot = go.transform;
            station.fadeRoot = go.transform;
            go.AddComponent<SpriteRenderer>();
            go.SetActive(true);
            yield return null;
            station.ConfirmPlayerLanded(player);
            Assert.IsTrue(session.IsResting);
            Assert.IsFalse(session.RainEnabled);
            Assert.IsTrue(station.HasConfirmedLanding);
            Assert.IsNotNull(go.GetComponentInChildren<SisyNpc>());
            // Stale input in the landing frame must not become a departure jump.
            SetField(player, "jumpBufferRemaining", 1f);
            SetField(player, "supportContactRemaining", 1f);
            Call(player, "FixedUpdate");
            Assert.IsFalse(station.HasDepartureJumped);
            yield return null;
            typeof(SisyInput).GetProperty("JumpQueued").SetValue(input, true);
            Call(player, "Update");
            SetField(player, "supportContactRemaining", 1f);
            Call(player, "FixedUpdate");
            Assert.IsTrue(station.HasDepartureJumped);
            Assert.IsTrue(session.RainEnabled);
            Assert.IsTrue(session.IsResting);
            player.transform.position = new Vector3(0f, 6.9f, 0f);
            yield return null;
            Assert.IsFalse(station.RetirementCountdownStarted);
            station.retireDelaySeconds = 0.25f;
            player.transform.position = new Vector3(0f, 7.1f, 0f);
            yield return null;
            Assert.IsTrue(station.RetirementCountdownStarted);
            Assert.IsFalse(session.IsResting);
            session.TogglePause();
            float remaining = station.RetirementSecondsRemaining;
            yield return null;
            Assert.AreEqual(remaining, station.RetirementSecondsRemaining);
            session.TogglePause();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(station.IsRetired);
            Assert.IsFalse(station.supportCollider.enabled);
            foreach (var renderer in go.GetComponentsInChildren<SpriteRenderer>())
                Assert.AreEqual(0.3f, renderer.color.a, 0.0001f);
        }

        [UnityTest] public IEnumerator PiecePoolReusesAndResetsPinnedPiece()
        {
            var template = NewObject("Piece template");
            template.AddComponent<BoxCollider2D>();
            template.AddComponent<SpriteRenderer>();
            var prefab = template.AddComponent<FallingPiece>();
            var root = NewObject("Pool root");
            var pool = new SisyPiecePool();
            var owner = new TestOwner();
            var piece = pool.Rent(prefab, Vector2.zero, 0f, root.transform);
            piece.Rent(owner, prefab, 1, Vector2.zero, Vector2.one, 0f, Vector2.zero, 0f, 21f, 8f);
            piece.Pin();
            piece.Pin();
            Assert.AreEqual(1, owner.Pins);
            piece.BeginWarning(0.72f);
            pool.Return(piece, prefab);
            var reused = pool.Rent(prefab, Vector2.one, 0f, root.transform);
            Assert.AreSame(piece, reused);
            reused.Rent(owner, prefab, 2, Vector2.one, Vector2.one, 0f, Vector2.zero, 0f, 21f, 8f);
            Assert.IsFalse(reused.IsPinned);
            Assert.AreEqual(0f, reused.WarningRemaining);
            Assert.AreEqual(RigidbodyType2D.Dynamic, reused.GetComponent<Rigidbody2D>().bodyType);
            Assert.IsTrue(reused.IsActive);
            yield return null;
        }

        [UnityTest] public IEnumerator CapacityUpgradeKeepsAlreadyStartedWarningsIrreversible()
        {
            var template = NewObject("Capacity piece");
            template.AddComponent<BoxCollider2D>();
            template.AddComponent<SpriteRenderer>();
            var prefab = template.AddComponent<FallingPiece>();
            var camera = NewObject("Capacity camera").AddComponent<Camera>();
            camera.orthographic = true;
            var go = NewObject("Capacity spawner");
            go.SetActive(false);
            var spawner = go.AddComponent<SisySpawner>();
            spawner.session = session;
            spawner.player = player;
            spawner.gameCamera = camera;
            spawner.piecePrefab = prefab;
            session.spawner = spawner;
            session.BeginRest();
            go.SetActive(true);
            for (int i = 0; i < 13; i++)
            {
                spawner.SpawnOne();
                foreach (var piece in go.GetComponentsInChildren<FallingPiece>())
                    if (!piece.IsPinned) piece.Pin();
            }
            var oldest = go.GetComponentsInChildren<FallingPiece>()[0];
            Assert.AreEqual(13, spawner.PinnedCount);
            Assert.Greater(oldest.WarningRemaining, 0f);
            session.UpgradeAbility(SisyAbilityType.AnchorCapacity);
            Assert.AreEqual(16, session.MaxPinned);
            Assert.Greater(oldest.WarningRemaining, 0f);
            oldest.Tick(1f, -100f, 10f);
            Assert.IsFalse(oldest.IsActive);
            Assert.AreEqual(12, spawner.PinnedCount);
            Assert.AreEqual(0, spawner.FallingCount);
            yield return null;
        }

        [UnityTest] public IEnumerator PlayerCollisionStillPinsFallingPieces()
        {
            player.enabled = false;
            var body = player.GetComponent<Rigidbody2D>();
            body.simulated = true;
            body.bodyType = RigidbodyType2D.Static;
            var go = NewObject("Collision piece");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<SpriteRenderer>();
            var piece = go.AddComponent<FallingPiece>();
            var owner = new TestOwner();
            piece.Rent(owner, piece, 1, new Vector2(0f, 2f), Vector2.one, 0f,
                Vector2.zero, 0f, 21f, 8f);
            float deadline = Time.time + 2f;
            while (!piece.IsPinned && Time.time < deadline) yield return new WaitForFixedUpdate();
            Assert.IsTrue(piece.IsPinned);
            Assert.AreEqual(1, owner.Pins);
        }

        [UnityTest] public IEnumerator CommittedSceneLoadsAndNpcUpgradeWorksWithoutRegeneration()
        {
            yield return SceneManager.LoadSceneAsync("Sisyphus_100m", LoadSceneMode.Additive);
            yield return null; // Allow scene Start callbacks to create legacy-scene NPCs.
            var scene = SceneManager.GetSceneByName("Sisyphus_100m");
            SisyGameSession liveSession = null;
            SisyRestStation station = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    Assert.IsNotNull(component, "Missing script in committed scene");
                var foundSession = root.GetComponentInChildren<SisyGameSession>();
                if (foundSession != null) liveSession = foundSession;
                var foundStation = root.GetComponentInChildren<SisyRestStation>();
                if (foundStation != null) station = foundStation;
            }
            Assert.IsNotNull(liveSession);
            Assert.IsNotNull(station);
            Assert.AreEqual(7f, station.retireDistanceWorld);
            Assert.IsNotNull(station.GetComponentInChildren<SisyNpc>());
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(liveSession.spawner.TotalSpawned, 0);
            var liveBody = liveSession.player.GetComponent<Rigidbody2D>();
            Vector2 arrival = new Vector2(0f, station.supportCollider.bounds.max.y + 0.1f);
            liveSession.player.transform.position = arrival;
            liveBody.position = arrival;
            liveBody.linearVelocity = Vector2.up;
            Physics2D.SyncTransforms();
            Call(station, "FixedUpdate");
            Assert.IsTrue(station.HasConfirmedLanding);
            Assert.IsTrue(liveSession.IsResting);
            var npc = station.GetComponentInChildren<SisyNpc>();
            Assert.IsTrue(npc.CanInteract);
            SisyGameplayEffectResult result;
            Assert.IsTrue(npc.TryApplyOffer(1, out result));
            Assert.AreEqual(1, liveSession.AbilityLevels.jumpPower);
            Assert.AreEqual(liveSession.config.baseJumpSpeed * 1.1f, liveSession.PlayerStats.JumpSpeed, 0.0001f);
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        private sealed class TestOwner : ISisyPieceOwner
        {
            public int Pins;
            public void NotifyPinned(FallingPiece piece) { Pins++; }
            public void Recycle(FallingPiece piece) { piece.ReturnToPool(); }
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
        private static void Call(object target, string name)
        {
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        }
    }
}
