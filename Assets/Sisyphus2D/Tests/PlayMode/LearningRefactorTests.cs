using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Sisyphus2D.Tests
{
    // Behavior checks for the seams exposed by the learning refactor.
    // Existing integration suites still exercise real keyboard/physics callers.
    public sealed class LearningRefactorTests
    {
        private GameObject world;
        private SisyGameConfig config;
        private SisyGameSession session;
        private SisyInput input;
        private SisyPlayer player;
        private SisySpawner spawner;

        [SetUp]
        public void SetUp()
        {
            SisySettingsMenu.Close();
            Time.timeScale = 1f;
            config = ScriptableObject.CreateInstance<SisyGameConfig>();
            world = new GameObject("WORLD / Learning refactor tests");
            world.SetActive(false);
            var services = Child("Session");
            session = services.AddComponent<SisyGameSession>();
            session.config = config;
            input = services.AddComponent<SisyInput>();
            input.enabled = false;
            session.input = input;
            var actor = Child("Player");
            actor.AddComponent<SpriteRenderer>();
            player = actor.AddComponent<SisyPlayer>();
            player.session = session;
            player.input = input;
            session.player = player;
            spawner = services.AddComponent<SisySpawner>();
            spawner.enabled = false;
            spawner.session = session;
            spawner.player = player;
            session.spawner = spawner;
            world.SetActive(true);
            player.GetComponent<Rigidbody2D>().simulated = false;
        }

        [TearDown]
        public void TearDown()
        {
            SisySettingsMenu.Close();
            Object.DestroyImmediate(world);
            Object.DestroyImmediate(config);
            Time.timeScale = 1f;
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world.transform, false);
            return go;
        }

        private FallingPiece Pinned(string name, float x, SisyPieceRole role)
        {
            var go = Child(name);
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<SpriteRenderer>();
            var piece = go.AddComponent<FallingPiece>();
            piece.role = role;
            piece.Rent(spawner, piece, 1, new Vector2(x, 0f), Vector2.one,
                0f, Vector2.zero, 0f, 21f, 60f);
            piece.Pin();
            return piece;
        }

        [Test]
        public void InputEdgesSurviveAnEmptyFrameAndAreConsumedOnce()
        {
            input.ApplyFrame(new SisyInputFrame {
                Horizontal = -1f, UpHeld = true, JumpPressed = true,
                BreakPressed = true, DifficultyPressed = 2, AbilityPresetPressed = 3
            });
            Assert.IsTrue(input.SlowDescentHeld);
            input.ApplyFrame(new SisyInputFrame());
            Assert.AreEqual(0f, input.Horizontal);
            Assert.IsFalse(input.SlowDescentHeld);
            Assert.IsTrue(input.TakeJump());
            Assert.IsFalse(input.TakeJump());
            Assert.IsTrue(input.TakeBreak());
            Assert.IsFalse(input.TakeBreak());
            Assert.AreEqual(2, input.TakeDifficulty());
            Assert.AreEqual(0, input.TakeDifficulty());
            Assert.AreEqual(3, input.TakeAbilityPreset());
        }

        [Test]
        public void PauseSuppressesGameplayAndDebugEdgesButAllowsEscape()
        {
            input.ApplyFrame(new SisyInputFrame { JumpPressed = true });
            input.CheatInputEnabled = true;
            input.ApplyFrame(new SisyInputFrame {
                Horizontal = 1f, SpaceHeld = true, JumpPressed = true,
                BreakPressed = true, ResetPressed = true, RainPressed = true,
                BurstPressed = true, DifficultyPressed = 2, AbilityPresetPressed = 3,
                EscapePressed = true
            });
            Assert.IsTrue(input.TakePause());
            Assert.IsFalse(input.TakeJump());
            Assert.IsFalse(input.TakeBreak());
            Assert.IsFalse(input.TakeReset());
            Assert.IsFalse(input.TakeRain());
            Assert.IsFalse(input.TakeBurst());
            Assert.AreEqual(0, input.TakeDifficulty());
            Assert.AreEqual(0, input.TakeAbilityPreset());
            Assert.AreEqual(0f, input.Horizontal);
            Assert.IsFalse(input.SlowDescentHeld);
        }

        [Test]
        public void EscapeClosesSettingsWithoutAlsoResumingOrJumping()
        {
            input.CheatInputEnabled = true;
            SisySettingsMenu.Open();
            input.ApplyFrame(new SisyInputFrame {
                EscapePressed = true, SpacePressed = true, JumpPressed = true
            });
            Assert.IsFalse(SisySettingsMenu.IsOpen);
            Assert.IsFalse(input.TakePause());
            Assert.IsFalse(input.TakeJump());
        }

        [Test]
        public void WrongSpaceDuringSecretEntryCannotResumeOnThatFrame()
        {
            input.CheatInputEnabled = true;
            input.ReceiveCheatCharacter('y');
            input.ReceiveCheatCharacter(' '); // invalid next letter resets matching
            Assert.IsFalse(input.CheatTyping);
            input.ApplyFrame(new SisyInputFrame { SpacePressed = true, JumpPressed = true });
            Assert.IsFalse(input.TakePause());
            Assert.IsFalse(input.TakeJump());
            input.ApplyFrame(new SisyInputFrame { EscapePressed = true });
            Assert.IsTrue(input.TakePause());
        }

        [UnityTest]
        public IEnumerator RemovalUsesOneTargetAndCooldownClockEvenWhilePaused()
        {
            session.StartMode(SisyGameMode.Challenge);
            Assert.IsFalse(spawner.BreakNearest(player));
            Assert.AreEqual(0f, spawner.BreakCooldownRemaining);
            var closer = Pinned("Normal", 0.1f, SisyPieceRole.Normal);
            var farther = Pinned("Special", -0.25f, SisyPieceRole.Special);
            Physics2D.SyncTransforms();
            Assert.AreSame(closer, spawner.FindNearestBreakable(player));
            Assert.IsTrue(spawner.BreakNearest(player));
            Assert.IsFalse(closer.IsActive);
            Assert.IsFalse(spawner.BreakNearest(player));
            Assert.IsTrue(farther.IsActive);
            float remaining = spawner.BreakCooldownRemaining;
            session.TogglePause();
            yield return new WaitForSecondsRealtime(0.08f);
            Assert.AreEqual(remaining, spawner.BreakCooldownRemaining, 0.001f);
            session.TogglePause();
            yield return new WaitForSeconds(remaining + 0.05f);
            Assert.AreEqual(1f, spawner.BreakCooldownProgress);
            Assert.IsTrue(spawner.BreakNearest(player));
            Assert.AreEqual(config.challengeEffectBreakCooldownSeconds,
                spawner.BreakCooldownRemaining, 0.02f);
        }

        [Test]
        public void RemovalSkipsDisabledCollidersAndKeepsTestModeCooldownFree()
        {
            session.StartMode(SisyGameMode.Test);
            var disabled = Pinned("Disabled", 0f, SisyPieceRole.Normal);
            disabled.Hitbox.enabled = false;
            var valid = Pinned("Valid", 0.2f, SisyPieceRole.Special);
            Physics2D.SyncTransforms();
            Assert.AreSame(valid, spawner.FindNearestBreakable(player));
            Assert.IsTrue(spawner.BreakNearest(player));
            Assert.IsTrue(disabled.IsActive);
            Assert.AreEqual(0f, spawner.BreakCooldownRemaining);
            Assert.AreEqual(1f, spawner.BreakCooldownProgress);
        }

        [Test]
        public void ExternalLaunchesKeepTheirVelocityAndLandingGateDifferences()
        {
            session.StartMode(SisyGameMode.Test);
            var body = player.GetComponent<Rigidbody2D>();
            player.SnapToFloor(0f);
            body.linearVelocity = new Vector2(3f, -2f);
            player.ApplyExternalVelocity(new Vector2(2f, 5f));
            Assert.AreEqual(new Vector2(5f, 3f), body.linearVelocity);
            Assert.IsFalse(player.Grounded);
            Assert.IsTrue(LandingGate(), "A generic impulse preserves the fresh-jump gate.");
            player.LaunchUpward(8f);
            Assert.AreEqual(new Vector2(5f, 8f), body.linearVelocity);
            Assert.IsTrue(LandingGate());
            player.LaunchUpToHeightMeters(10f);
            Assert.AreEqual(5f, body.linearVelocity.x);
            Assert.IsTrue(player.RestSnapBypassActive);
            Assert.IsFalse(LandingGate(), "The test launch deliberately clears the gate.");
            player.RequireFreshJumpAfterLanding();
            player.PunchTowardWorldX(player.transform.position.x + 10f, 0.5f, 4f);
            Assert.AreEqual(20f, body.linearVelocity.x, 0.001f);
            Assert.AreEqual(0.5f, player.ExternalHorizontalControlLockRemaining, 0.001f);
            Assert.IsFalse(LandingGate());
        }

        private bool LandingGate()
        {
            return (bool)typeof(SisyPlayer).GetField("landingNeedsFreshJump",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player);
        }
    }

    public sealed class LearningSceneBootstrapTests
    {
        [UnityTest]
        public IEnumerator RepeatedBootstrapAndSceneReloadKeepOneCopyOfEachSystem()
        {
            for (int reload = 0; reload < 2; reload++)
            {
                yield return SceneManager.LoadSceneAsync("Sisyphus_100m", LoadSceneMode.Additive);
                var scene = SceneManager.GetSceneByName("Sisyphus_100m");
                yield return null;
                int[] before = SystemCounts();
                SisySceneBootstrap.EnsureInScene(scene);
                SisySceneBootstrap.EnsureInScene(scene);
                CollectionAssert.AreEqual(before, SystemCounts());
                CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 1, 1 }, before);
                int guides = 0;
                foreach (var npc in Object.FindObjectsByType<SisyNpc>(FindObjectsSortMode.None))
                    if (npc.NpcId == "start_guide") guides++;
                Assert.AreEqual(1, guides);
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static int[] SystemCounts()
        {
            return new[] {
                Object.FindObjectsByType<SisySystemPauseMenu>(FindObjectsSortMode.None).Length,
                Object.FindObjectsByType<SisyBreakTargetIndicator>(FindObjectsSortMode.None).Length,
                Object.FindObjectsByType<SisyWallCheesePunisher>(FindObjectsSortMode.None).Length,
                Object.FindObjectsByType<SisyBackgroundDirector>(FindObjectsSortMode.None).Length,
                Object.FindObjectsByType<SisyArtBackgroundPlate>(FindObjectsSortMode.None).Length,
                Object.FindObjectsByType<SisyTestLaunchPad>(FindObjectsSortMode.None).Length
            };
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var scene = SceneManager.GetSceneByName("Sisyphus_100m");
            if (scene.IsValid() && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
            Time.timeScale = 1f;
        }
    }

}
