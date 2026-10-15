using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sisyphus2D.Tests
{
    public sealed class ChallengeModeIntegrationTests
    {
        [UnityTest]
        public IEnumerator StartHardModeReplacesTestRestStopsAndEndsAt300m()
        {
            Time.timeScale = 1f;
            GameObject environment = null;
            GameObject services = null;
            GameObject actor = null;
            SisyGameConfig config = null;

            try
            {
                config = ScriptableObject.CreateInstance<SisyGameConfig>();
                environment = new GameObject("WORLD / challenge integration");
                services = new GameObject("Hard session");
                services.SetActive(false);

                var session = services.AddComponent<SisyGameSession>();
                session.config = config;
                var input = services.AddComponent<SisyInput>();
                input.enabled = false;
                session.input = input;

                actor = new GameObject("Hard test player");
                actor.SetActive(false);
                actor.AddComponent<SpriteRenderer>();
                var player = actor.AddComponent<SisyPlayer>();
                player.session = session;
                player.input = input;
                session.player = player;

                GameObject oldStation = new GameObject("Old 30m station");
                oldStation.transform.SetParent(environment.transform, false);
                oldStation.AddComponent<SisyRestStation>();

                foreach (string side in new[] { "Left limit", "Right limit" })
                {
                    GameObject wall = new GameObject(side);
                    wall.transform.SetParent(environment.transform, false);
                    wall.transform.position =
                        new Vector3(side == "Left limit" ? -18.4f : 18.4f,
                            116.75f, 0f);
                    wall.transform.localScale = new Vector3(0.8f, 236.5f, 1f);
                    wall.AddComponent<BoxCollider2D>();
                }

                // An authored initial guide must survive challenge setup.
                // Keep it inactive first to cover restoration of older scenes.
                SisyNpc openingGuide = SisyNpcFactory.CreateOpeningNpc(
                    services.transform, session, player);
                Assert.IsNotNull(openingGuide);
                openingGuide.gameObject.SetActive(false);

                services.SetActive(true);
                actor.SetActive(true);
                player.GetComponent<Rigidbody2D>().simulated = false;

                Assert.AreEqual(SisyRoundState.ChoosingMode, session.State);
                Assert.IsFalse(session.IsPlaying);
                Assert.AreEqual(0f, Time.timeScale);

                session.StartMode(SisyGameMode.Challenge);

                Assert.IsTrue(session.IsChallenge);
                Assert.IsTrue(session.IsHard);
                Assert.IsTrue(session.IsPlaying);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.IsFalse(oldStation.activeSelf);

                Assert.IsTrue(openingGuide.isActiveAndEnabled,
                    "Hard mode must restore the initial ability NPC.");
                Assert.AreSame(openingGuide,
                    SisyNpcInteraction.FindById(
                        session, player, "start_guide"));
                int openingCount = 0;
                foreach (SisyNpc current in
                    Object.FindObjectsByType<SisyNpc>(
                        FindObjectsSortMode.None))
                    if (current != null && current.session == session &&
                        current.NpcId == "start_guide")
                        openingCount++;
                Assert.AreEqual(1, openingCount,
                    "Challenge setup must not duplicate the initial NPC.");

                Assert.IsTrue(openingGuide.CanInteract);
                Assert.AreEqual(7, openingGuide.Offers.Length);
                Assert.AreEqual(SisyAbilityType.BreakCooldown,
                    openingGuide.Offers[6].ability);
                SisyGameplayEffectResult initialResult;
                SisyNpcOfferFailure initialFailure;
                Assert.IsTrue(openingGuide.TryApplyOffer(
                    6, out initialResult, out initialFailure));
                Assert.AreEqual(1, session.AbilityLevels.breakCooldown);
                Assert.AreEqual(0.7f, session.PlayerStats.BreakCooldownMultiplier,
                    0.0001f);
                Assert.IsTrue(openingGuide.IsConsumed);
                Assert.IsFalse(openingGuide.TryApplyOffer(
                    0, out initialResult, out initialFailure));
                Assert.AreEqual(
                    SisyNpcOfferFailure.Consumed, initialFailure);

                // Hard also accepts secrets only inside the system pause.
                // No physical NPC proximity is required.
                foreach (char character in SisyCheatPhraseMatcher.Phrase)
                    input.ReceiveCheatCharacter(character);
                yield return null;
                Assert.AreEqual(0, session.PendingCheatUpgrades);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.AreEqual(SisyRoundState.Playing, session.State);

                session.TogglePause();
                Assert.AreEqual(SisyRoundState.Paused, session.State);
                Assert.AreEqual(0f, Time.timeScale);
                foreach (char character in SisyCheatPhraseMatcher.Phrase)
                    input.ReceiveCheatCharacter(character);
                yield return null;
                Assert.AreEqual(1, session.PendingCheatUpgrades);
                Assert.AreEqual(0f, Time.timeScale);
                SisyGameplayEffectResult secretResult;
                Assert.IsTrue(session.TrySpendCheatUpgrade(
                    SisyAbilityType.JumpPower, out secretResult));
                Assert.AreEqual(1, session.AbilityLevels.jumpPower);
                Assert.AreEqual(0, session.PendingCheatUpgrades);
                Assert.AreEqual(SisyRoundState.Paused, session.State);
                Assert.AreEqual(0f, Time.timeScale);
                session.TogglePause();
                Assert.AreEqual(SisyRoundState.Playing, session.State);
                Assert.AreEqual(1f, Time.timeScale);

                SisyRestStation[] stations =
                    Object.FindObjectsByType<SisyRestStation>(FindObjectsSortMode.None);
                Assert.AreEqual(5, stations.Length);

                for (int i = 0; i < stations.Length; i++)
                {
                    SisyNpc restNpc = stations[i].GetComponentInChildren<SisyNpc>();
                    Assert.IsNotNull(restNpc);
                    Assert.AreEqual(7, restNpc.Offers.Length,
                        "All hard challenge rest NPCs should offer C cooldown.");
                    int meters = Mathf.RoundToInt(
                        stations[i].transform.position.y /
                        config.unitsPerMeter);
                    Assert.GreaterOrEqual(meters, 50);
                    Assert.LessOrEqual(meters, 250);
                    Assert.AreEqual(0, meters % 50);
                }

                for (int i = 0; i < environment.transform.childCount; i++)
                {
                    Transform child = environment.transform.GetChild(i);
                    if (child.name != "Left limit" && child.name != "Right limit")
                        continue;
                    Assert.Greater(
                        child.GetComponent<BoxCollider2D>().bounds.max.y,
                        config.challengeGoalMeters * config.unitsPerMeter);
                }

                // The C cooldown is enforced by the spawner itself, so
                // two C attempts in the same frame cannot delete two blocks.
                var spawnerObject = new GameObject("Challenge C cooldown spawner");
                spawnerObject.transform.SetParent(environment.transform, false);
                var spawner = spawnerObject.AddComponent<SisySpawner>();
                spawner.session = session;
                spawner.player = player;
                session.spawner = spawner;
                Assert.IsFalse(spawner.BreakNearest(player),
                    "Pressing C with no target must not trigger a cooldown.");
                Assert.AreEqual(0f, spawner.BreakCooldownRemaining, 0.0001f);

                FallingPiece MakePinned(string name, SisyPieceRole role, float x, int id)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(environment.transform, false);
                    go.AddComponent<BoxCollider2D>();
                    go.AddComponent<SpriteRenderer>();
                    var piece = go.AddComponent<FallingPiece>();
                    piece.role = role;
                    piece.Rent(spawner, piece, id, new Vector2(x, 0f),
                        Vector2.one, 0f, Vector2.zero, 0f, 21f, 60f);
                    piece.Pin();
                    return piece;
                }

                FallingPiece ordinary =
                    MakePinned("C cooldown ordinary", SisyPieceRole.Normal, 0f, 801);
                FallingPiece effect =
                    MakePinned("C cooldown special", SisyPieceRole.Special, 0.1f, 802);
                Physics2D.SyncTransforms();

                var markerObject = new GameObject("C cooldown test marker");
                markerObject.transform.SetParent(environment.transform, false);
                var marker = markerObject.AddComponent<SisyBreakTargetIndicator>();
                marker.session = session;
                marker.spawner = spawner;
                marker.player = player;
                marker.Refresh();
                Assert.AreSame(ordinary, marker.CurrentTarget);

                Assert.IsTrue(spawner.BreakNearest(player));
                Assert.IsFalse(ordinary.IsActive);
                Assert.IsTrue(effect.IsActive);
                Assert.AreEqual(0.35f, spawner.BreakCooldownRemaining, 0.03f);
                Assert.AreEqual(0f, spawner.BreakCooldownProgress, 0.04f,
                    "The head gauge begins empty after a successful C removal.");
                Assert.IsFalse(spawner.BreakNearest(player));
                marker.Refresh();
                Assert.IsNull(marker.CurrentTarget,
                    "C preview should disappear during cooldown.");

                yield return new WaitForSeconds(0.42f);
                Assert.IsTrue(spawner.BreakReady);
                Assert.AreEqual(1f, spawner.BreakCooldownProgress, 0.001f,
                    "The head gauge must reach full as soon as the C key is ready.");
                marker.Refresh();
                Assert.AreSame(effect, marker.CurrentTarget);
                Assert.IsTrue(spawner.BreakNearest(player));
                Assert.IsFalse(effect.IsActive);
                Assert.AreEqual(2.1f, spawner.BreakCooldownRemaining, 0.03f);
                Assert.AreEqual(0f, spawner.BreakCooldownProgress, 0.04f,
                    "Long special-piece cooldowns use their own full duration.");

                var cameraObject = new GameObject("Overhead cooldown camera");
                cameraObject.transform.SetParent(environment.transform, false);
                var cooldownCamera = cameraObject.AddComponent<Camera>();
                cooldownCamera.orthographic = true;
                cameraObject.transform.position = new Vector3(0f, 0f, -10f);
                Physics2D.SyncTransforms();

                Rect overhead = SisyHUD.GetOverheadCooldownBarRect(
                    cooldownCamera, player.Hitbox.bounds);
                Bounds playerBounds = player.Hitbox.bounds;
                Vector3 expectedHead = cooldownCamera.WorldToScreenPoint(
                    new Vector3(playerBounds.center.x,
                        playerBounds.max.y + 0.26f,
                        playerBounds.center.z));
                Assert.AreEqual(expectedHead.x, overhead.center.x, 0.01f,
                    "The cooldown bar must be centered above the player.");
                Assert.AreEqual(Screen.height - expectedHead.y, overhead.center.y,
                    0.01f, "The bar must follow the player in GUI-space.");

                player.transform.position = new Vector3(
                    0f, config.challengeGoalMeters * config.unitsPerMeter + 1f, 0f);
                yield return null;
                yield return null;

                Assert.IsTrue(session.IsCompleted);
                Assert.AreEqual(SisyRoundState.Completed, session.State);
                Assert.AreEqual(0f, Time.timeScale);
            }
            finally
            {
                Time.timeScale = 1f;
                if (actor != null) Object.Destroy(actor);
                if (services != null) Object.Destroy(services);
                if (environment != null) Object.Destroy(environment);
                if (config != null) Object.Destroy(config);
            }
        }
    }
}
