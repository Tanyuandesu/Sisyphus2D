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
            SisySettingsMenu.Close();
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
            session.StartMode(SisyGameMode.Test);
            player.GetComponent<Rigidbody2D>().simulated = false;
            yield return null;
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            SisySettingsMenu.Close();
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

        // Transform.Find interprets "/" as a hierarchy separator; the
        // authored visual children instead contain literal slashes in names.
        private static Transform FindDirectChild(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name) return child;
            }
            return null;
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

        [Test]
        public void TestLaunchPadArtworkFitsOriginalColliderAndDoesNotStretch()
        {
            var go = NewObject("TEST LAUNCH PAD / artwork geometry");
            go.transform.position = new Vector3(-6f, 0.18f, 0f);
            go.transform.localScale = new Vector3(3.2f, 0.36f, 1f);
            var original = go.AddComponent<SpriteRenderer>();
            original.sortingOrder = 3;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = false;
            Physics2D.SyncTransforms();
            var launcher = go.AddComponent<SisyTestLaunchPad>();
            launcher.launchHeightMeters = 120f;
            launcher.retriggerCooldownSeconds = 0.35f;

            var texture = new Texture2D(120, 80, TextureFormat.RGBA32, false);
            owned.Add(texture);
            var sprite = Sprite.Create(texture,
                new Rect(0f, 0f, 120f, 80f), new Vector2(0.5f, 0.5f), 100f);
            owned.Add(sprite);

            Assert.IsTrue(launcher.ApplyArtwork(sprite));
            Assert.IsTrue(launcher.HasArtwork);
            var art = go.transform.Find(SisyTestLaunchPad.ArtworkChildName);
            Assert.IsNotNull(art);
            var renderer = art.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer);
            Assert.IsFalse(original.enabled);
            Assert.AreSame(sprite, renderer.sprite);
            Assert.AreEqual(3, renderer.sortingOrder);
            Assert.IsNotNull(renderer.sharedMaterial);
            Assert.IsNotNull(renderer.sharedMaterial.shader);
            Assert.IsTrue(
                renderer.sharedMaterial.shader.name.Contains("Sprite-Unlit-Default") ||
                renderer.sharedMaterial.shader.name == "Sprites/Default",
                "Launch pad must not inherit the Sprite-Lit-Default material.");

            Assert.AreEqual(1, go.GetComponentsInChildren<Collider2D>().Length);
            Assert.AreEqual(0.62f, collider.size.x, 0.001f);
            Assert.AreEqual(0.18f, collider.bounds.size.y, 0.003f);
            Assert.IsTrue(collider.isTrigger);
            Assert.AreEqual(120f, launcher.launchHeightMeters);
            Assert.AreEqual(0.35f, launcher.retriggerCooldownSeconds);

            // Actual on-screen geometry is uniform despite the flattened root.
            float worldWidth = 3.2f * launcher.artworkWidthMultiplier;
            Assert.AreEqual(worldWidth, renderer.bounds.size.x, 0.002f);
            Assert.AreEqual(sprite.bounds.size.y / sprite.bounds.size.x,
                renderer.bounds.size.y / renderer.bounds.size.x, 0.002f);
            float contactY = renderer.bounds.min.y +
                renderer.bounds.size.y * launcher.artworkSurfaceHeight;
            Assert.AreEqual(collider.bounds.max.y, contactY, 0.002f);
            Assert.AreEqual(collider.bounds.center.x, renderer.bounds.center.x, 0.002f);

            // Reapplying new art must reuse the same visual child.
            Assert.IsTrue(launcher.ApplyArtwork(sprite));
            Assert.AreSame(art, go.transform.Find(SisyTestLaunchPad.ArtworkChildName));
            Assert.AreEqual(1, go.transform.childCount);
            Assert.AreEqual(1, go.GetComponentsInChildren<Collider2D>().Length);
        }

        [Test]
        public void TestLaunchPadCommittedArtworkLoadsAsOneFullUnlitSprite()
        {
            Sprite sprite = Resources.Load<Sprite>(SisyTestLaunchPad.ArtworkResourcePath);
            Assert.IsNotNull(sprite, "Imported artwork must be Sprite Mode Single.");
            Assert.AreEqual(sprite.texture.width, sprite.rect.width, 0.001f);
            Assert.AreEqual(sprite.texture.height, sprite.rect.height, 0.001f);
            Assert.IsFalse(sprite.name.EndsWith("_14"),
                "Auto-sliced fragments must not replace the complete launch pad.");

            var go = NewObject("TEST LAUNCH PAD / imported sprite");
            go.transform.position = new Vector3(-6f, 0.18f, 0f);
            go.transform.localScale = new Vector3(3.2f, 0.36f, 1f);
            var original = go.AddComponent<SpriteRenderer>();
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            Physics2D.SyncTransforms();
            var launcher = go.AddComponent<SisyTestLaunchPad>();
            Assert.IsTrue(launcher.HasArtwork);
            Assert.IsFalse(original.enabled);
            Assert.AreEqual(1f, launcher.artworkWidthMultiplier, 0.001f);
            Assert.AreEqual(0.44f, launcher.artworkSurfaceHeight, 0.001f);
            var art = go.transform.Find(SisyTestLaunchPad.ArtworkChildName);
            Assert.IsNotNull(art);
            var renderer = art.GetComponent<SpriteRenderer>();
            Assert.AreSame(sprite, renderer.sprite);
            Assert.IsNotNull(renderer.sharedMaterial);
            Assert.IsNotNull(renderer.sharedMaterial.shader);
            Assert.IsTrue(
                renderer.sharedMaterial.shader.name.Contains("Sprite-Unlit-Default") ||
                renderer.sharedMaterial.shader.name == "Sprites/Default");
            Assert.AreEqual(3.2f, renderer.bounds.size.x, 0.002f);
            Assert.AreEqual(collider.bounds.max.y,
                renderer.bounds.min.y +
                    renderer.bounds.size.y * launcher.artworkSurfaceHeight, 0.002f);
            Assert.AreEqual(1, go.GetComponentsInChildren<Collider2D>().Length);
            Assert.IsTrue(collider.isTrigger);
            Assert.AreEqual(0.62f, collider.size.x, 0.001f);
            Assert.AreEqual(120f, launcher.launchHeightMeters, 0.001f);
        }

        [Test]
        public void TestLaunchPadUpgradesPreviousReducedWidthWithoutChangingPhysics()
        {
            var go = NewObject("TEST LAUNCH PAD / legacy artwork defaults");
            go.SetActive(false);
            go.transform.localScale = new Vector3(3.2f, 0.36f, 1f);
            go.AddComponent<SpriteRenderer>();
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            var launcher = go.AddComponent<SisyTestLaunchPad>();

            // Simulate the values stored by the previous 65%-width release.
            launcher.artworkWidthMultiplier = 0.65f;
            launcher.artworkSurfaceHeight = 0.44f;
            go.SetActive(true);
            Physics2D.SyncTransforms();

            Assert.AreEqual(1f, launcher.artworkWidthMultiplier, 0.001f);
            Assert.AreEqual(0.44f, launcher.artworkSurfaceHeight, 0.001f);
            Assert.AreEqual(0.62f, collider.size.x, 0.001f);
            Assert.AreEqual(0.18f, collider.bounds.size.y, 0.003f);
            Assert.IsTrue(collider.isTrigger);
            Assert.AreEqual(120f, launcher.launchHeightMeters, 0.001f);
            Assert.AreEqual(0.35f, launcher.retriggerCooldownSeconds, 0.001f);

            var visual = go.transform.Find(SisyTestLaunchPad.ArtworkChildName);
            Assert.IsNotNull(visual);
            var renderer = visual.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer.sprite);
            Assert.AreEqual(3.2f, renderer.bounds.size.x, 0.002f);
            Assert.AreEqual(renderer.bounds.size.x / renderer.sprite.bounds.size.x,
                renderer.bounds.size.y / renderer.sprite.bounds.size.y, 0.002f);
        }

        [Test]
        public void TestLaunchPadHasNoSolidAirWallAndFullWidthArt()
        {
            var go = NewObject("TEST LAUNCH PAD / no solid side walls");
            go.SetActive(false);
            go.transform.position = new Vector3(-6f, 0.18f, 0f);
            go.transform.localScale = new Vector3(3.2f, 0.36f, 1f);
            go.AddComponent<SpriteRenderer>();
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = false;
            var launcher = go.AddComponent<SisyTestLaunchPad>();
            float previousTop = 0.18f + 0.36f * 0.5f;

            go.SetActive(true);
            Physics2D.SyncTransforms();

            Assert.IsTrue(collider.isTrigger, "The stone must not act as an invisible wall.");
            Assert.AreEqual(0.62f, collider.size.x, 0.001f);
            Assert.AreEqual(3.2f * 0.62f, collider.bounds.size.x, 0.002f);
            Assert.AreEqual(0.18f, collider.bounds.size.y, 0.002f);
            Assert.AreEqual(previousTop, collider.bounds.max.y, 0.002f);
            Assert.AreEqual(1, go.GetComponentsInChildren<Collider2D>().Length);
            Assert.AreEqual(120f, launcher.launchHeightMeters, 0.001f);
            Assert.AreEqual(0.35f, launcher.retriggerCooldownSeconds, 0.001f);

            // The visual remains full-size and uniformly scaled even though
            // its narrow trigger no longer blocks a running player.
            var art = go.transform.Find(SisyTestLaunchPad.ArtworkChildName);
            Assert.IsNotNull(art);
            var renderer = art.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer.sprite);
            Assert.AreEqual(3.2f, renderer.bounds.size.x, 0.002f);
            Assert.AreEqual(renderer.bounds.size.x / renderer.sprite.bounds.size.x,
                renderer.bounds.size.y / renderer.sprite.bounds.size.y, 0.002f);
        }

        [Test]
        public void TestLaunchPadDoesNotDisablePlaceholderForMissingArtwork()
        {
            var go = NewObject("TEST LAUNCH PAD / missing art");
            var original = go.AddComponent<SpriteRenderer>();
            go.AddComponent<BoxCollider2D>();
            var launcher = go.AddComponent<SisyTestLaunchPad>();

            // Do not depend on whether an artist has already supplied the PNG.
            bool previousVisibility = original.enabled;
            Assert.IsFalse(launcher.ApplyArtwork(null));
            Assert.AreEqual(previousVisibility, original.enabled);
        }

        [Test]
        public void InitialGroundGetsDesertArtWithoutChangingCollisionOrLaunchPad()
        {
            var ground = NewObject("Ground");
            ground.transform.localScale = new Vector3(36f, 1.1f, 1f);
            var original = ground.AddComponent<SpriteRenderer>();
            var collider = ground.AddComponent<BoxCollider2D>();
            // A sprite-less renderer can auto-fit a zero-size box in Unity 6.
            // Model the authored scene's explicit physical rectangle.
            collider.size = Vector2.one;
            Physics2D.SyncTransforms();
            var originalBounds = collider.bounds;
            Assert.Greater(originalBounds.size.x, 0f);
            Assert.Greater(originalBounds.size.y, 0f);
            var rng = UnityEngine.Random.state;
            ground.AddComponent<SisyGround>();
            var art = ground.transform.Find("Night desert ground art");
            Assert.IsNotNull(art);
            var renderer = art.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer.sprite);
            Assert.IsFalse(original.enabled);
            Assert.AreEqual(originalBounds.size.x, renderer.bounds.size.x, 0.001f);
            Assert.AreEqual(originalBounds.size.y, renderer.bounds.size.y, 0.001f);
            Assert.AreEqual(originalBounds.center, renderer.bounds.center);
            Assert.AreEqual(Vector2.one, collider.size);
            Assert.AreEqual(1, ground.GetComponentsInChildren<Collider2D>().Length);
            Assert.AreEqual(rng, UnityEngine.Random.state);

            var pad = NewObject("TEST LAUNCH PAD");
            var padRenderer = pad.AddComponent<SpriteRenderer>();
            pad.AddComponent<BoxCollider2D>();
            pad.AddComponent<SisyGround>();
            Assert.IsTrue(padRenderer.enabled);
            Assert.IsNull(pad.transform.Find("Night desert ground art"));
        }

        [Test]
        public void OpeningAndRestNpcsPlayNineSingleFramesAtReducedSize()
        {
            var parent = NewObject("NPC art test parent");
            SisyNpc[] npcs = {
                SisyNpcFactory.CreateOpeningNpc(parent.transform, session, player),
                SisyNpcFactory.CreateRestNpc(parent.transform, session, player)
            };
            var texture = Resources.Load<Texture2D>("Npc/TravelerIdleSouth");
            Assert.IsNotNull(texture);
            Assert.AreEqual(585, texture.width);
            Assert.AreEqual(90, texture.height);
            var advance = typeof(SisyNpc).GetMethod("AdvanceTravelerIdle",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(advance);

            foreach (SisyNpc npc in npcs)
            {
                Assert.IsNotNull(npc);
                Assert.IsNotNull(npc.definition);
                Assert.IsNotEmpty(npc.Offers);
                Transform art = npc.transform.Find("NPC traveler visual");
                Assert.IsNotNull(art);
                var renderer = art.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(renderer);
                Assert.AreEqual(Color.white, renderer.color);
                Assert.AreEqual(28, renderer.sortingOrder);
                Assert.AreEqual(art.lossyScale.x, art.lossyScale.y, 0.001f);
                Assert.AreEqual(0.855f, renderer.bounds.size.y, 0.001f);
                Assert.AreEqual(-0.5f, art.localPosition.y, 0.001f);
                Assert.AreEqual(new Vector3(0.72f, 1.15f, 1f), npc.transform.localScale);

                for (int i = 0; i < 9; i++)
                {
                    Sprite frame = renderer.sprite;
                    Assert.IsNotNull(frame);
                    Assert.AreSame(texture, frame.texture);
                    Assert.AreEqual(new Rect(i * 65f, 0f, 65f, 90f), frame.rect);
                    Assert.AreEqual(105.26316f, frame.pixelsPerUnit, 0.001f);
                    Assert.AreEqual(0f, frame.pivot.y, 0.001f);
                    advance.Invoke(npc, new object[] { 0.25f });
                }
                Assert.AreEqual("TravelerIdleSouth_00", renderer.sprite.name);

                int visible = 0;
                foreach (SpriteRenderer item in npc.GetComponentsInChildren<SpriteRenderer>())
                    if (item.enabled) visible++;
                Assert.AreEqual(1, visible);
            }
        }

        [Test]
        public void DistantStoneFieldFallsRecyclesAndReusesRenderers()
        {
            GameObject host = NewObject("Independent remote stone field");
            var field = host.AddComponent<SisyBackgroundStoneField>();
            field.Initialize(1);
            Assert.IsFalse(field.IsSiteActive);
            Assert.AreEqual(14, field.StoneRendererCount);
            field.Bind(3, 5.5f, -5f, true);
            Assert.IsTrue(field.IsSiteActive);
            Assert.AreEqual(3, field.SiteIndex);

            int spriteCount = host.GetComponentsInChildren<SpriteRenderer>(true).Length;
            Assert.AreEqual(SisyBackgroundStoneField.StoneCapacity, spriteCount);
            Assert.AreEqual(0, host.GetComponentsInChildren<Rigidbody2D>(true).Length);
            Assert.AreEqual(0, host.GetComponentsInChildren<Collider2D>(true).Length);
            int visible = 0;
            for (int i = 0; i < field.StoneRendererCount; i++)
            {
                SpriteRenderer sprite = field.GetStoneRenderer(i);
                Assert.IsNotNull(sprite.sprite);
                if (sprite.enabled) visible++;
                Assert.Less(sprite.sortingOrder, -2);
            }
            // Current diffuse-rain design pre-fills ten of fourteen renderers.
            Assert.AreEqual(10, visible);
            Assert.AreEqual(10, field.LiveCount);
            Assert.AreEqual(10, field.FallingCount);
            var renderer = field.GetStoneRenderer(0);
            Vector3 initial = renderer.transform.localPosition;
            UnityEngine.Random.State gameplayRandomBefore = UnityEngine.Random.state;
            bool recycledAbove = false;
            float previousY = initial.y;
            for (int i = 0; i < 30; i++)
            {
                field.Step(0.2f);
                float nextY = renderer.transform.localPosition.y;
                if (nextY > previousY + 1f) recycledAbove = true;
                previousY = nextY;
            }
            Assert.AreNotEqual(initial, renderer.transform.localPosition);
            Assert.AreEqual(gameplayRandomBefore, UnityEngine.Random.state);
            Assert.AreEqual(10, field.FallingCount);
            Assert.AreEqual(0, field.SettledCount);
            Assert.AreEqual(0, field.CollapseEvents);

            Vector3 firstStone = renderer.transform.localPosition;
            field.Step(0f);
            Assert.AreEqual(firstStone, renderer.transform.localPosition,
                "Paused background must remain frozen.");
            // Active camera-relative rebinding must preserve the diffuse rain.
            field.Bind(3, 5.5f, -5f, true);
            Assert.AreEqual(firstStone, renderer.transform.localPosition);
            // Only a genuinely hidden and reactivated field reseeds.
            field.Bind(3, 5.5f, -5f, false);
            field.Bind(3, 5.5f, -5f, true);
            for (int i = 0; i < 30; i++) field.Step(0.2f);
            Assert.AreEqual(firstStone, renderer.transform.localPosition);

            for (int i = 0; i < 180; i++)
            {
                previousY = renderer.transform.localPosition.y;
                field.Step(0.2f);
                if (renderer.transform.localPosition.y > previousY + 1f)
                    recycledAbove = true;
            }
            Assert.IsTrue(recycledAbove, "Falling stones must recycle above the field.");
            Assert.AreEqual(10, field.FallingCount);
            Assert.AreEqual(0, field.SettledCount);
            Assert.AreEqual(0, field.CollapsingCount);
            Assert.AreEqual(0, field.CollapseEvents);
            Assert.AreEqual(gameplayRandomBefore, UnityEngine.Random.state);
            Assert.AreSame(renderer, field.GetStoneRenderer(0));
            Assert.AreEqual(spriteCount, host.GetComponentsInChildren<SpriteRenderer>(true).Length);
            field.Bind(4, 5.5f, -5f, false);
            Assert.IsFalse(field.IsSiteActive);
            Assert.AreEqual(0, field.LiveCount);
            Assert.IsFalse(host.activeSelf);
        }

        [UnityTest]
        public IEnumerator RemoteStoneSitesTravelWithBothParallaxDepths()
        {
            GameObject host = NewObject("Remote parallax sites camera");
            Camera camera = host.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(0f, 55f, -10f);
            var director = host.AddComponent<SisyBackgroundDirector>();
            director.Initialize(camera, session.config);
            Assert.GreaterOrEqual(director.VisibleStoneSiteCount, 2,
                "At least two distinct remote areas should be visible.");

            const float chunkHeight = 22f;
            int nearIndex = SisyBackgroundDirector.ChunkAtHeight(
                55f, chunkHeight);
            bool seenFar = false, seenMid = false;
            for (int layer = 1; layer <= 2; layer++)
            {
                for (int index = nearIndex - 4; index <= nearIndex + 4; index++)
                {
                    SisyBackgroundStoneField site =
                        director.FindStoneSite(layer, index);
                    if (site == null || !site.IsSiteActive) continue;
                    Assert.IsNotNull(site.GetStoneRenderer(0));
                    if (layer == 1) seenFar = true;
                    if (layer == 2) seenMid = true;
                }
            }
            Assert.IsTrue(seenFar && seenMid,
                "The two world activities must occupy different depths.");

            // Camera teleport changes which height-bands are assigned.
            camera.transform.position = new Vector3(4f, 298f, -10f);
            director.Refresh();
            Assert.Greater(director.VisibleStoneSiteCount, 0);
            Assert.IsNotNull(director.FindStoneSite(1, 12));
            Assert.IsTrue(director.FindStoneSite(1, 12).IsSiteActive);

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThreeParallaxLayersFollowCameraAndReuseStableRuins()
        {
            GameObject host = NewObject("Parallax test camera");
            Camera camera = host.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(0f, 55f, -10f);
            SisyBackgroundDirector director =
                host.AddComponent<SisyBackgroundDirector>();
            director.Initialize(camera, session.config);

            Assert.IsTrue(director.IsReady);
            Assert.AreEqual(3, director.LayerCount);
            Assert.AreEqual(22f, director.WorldChunkHeight, 0.001f);

            float[] factors = { 0.08f, 0.25f, 0.55f };
            Vector3[] initialRoots = new Vector3[3];
            int firstIndex = SisyBackgroundDirector.ChunkAtHeight(
                55f, director.WorldChunkHeight);
            Vector3[] initialShapes = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                Transform layer = director.GetLayerRoot(i);
                Assert.IsNotNull(layer);
                initialRoots[i] = layer.position;
                Assert.AreEqual(55f * (1f - factors[i]),
                    layer.position.y, 0.001f);
                Assert.AreEqual(0, layer.GetComponentsInChildren<
                    Collider2D>(true).Length,
                    "The background is purely graphical and may not collide.");
                Assert.AreEqual(0, layer.GetComponentsInChildren<
                    Rigidbody2D>(true).Length);
                SpriteRenderer[] images =
                    layer.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.Greater(images.Length, 0);
                for (int j = 0; j < images.Length; j++)
                    Assert.Less(images[j].sortingOrder, -2,
                        "No background geometry can cover the real platform.");

                Transform original = director.FindVisibleChunk(i, firstIndex);
                Assert.IsNotNull(original);
                initialShapes[i] = original.GetChild(1).localPosition;
            }

            // The exact same camera handles Test and Challenge.
            // Jumping to high altitude exercises 300m-range scrolling.
            camera.transform.position = new Vector3(6f, 299f, -10f);
            director.Refresh();
            for (int i = 0; i < 3; i++)
            {
                Transform layer = director.GetLayerRoot(i);
                Assert.AreEqual(6f * (1f - factors[i]),
                    layer.position.x, 0.001f);
                Assert.AreEqual(299f * (1f - factors[i]),
                    layer.position.y, 0.001f);
                int chunkIndex = SisyBackgroundDirector.ChunkAtHeight(
                    299f, director.WorldChunkHeight);
                Assert.IsNotNull(director.FindVisibleChunk(i, chunkIndex));
            }

            // Look down and travel back to an earlier altitude.
            // Every ruin is reconstructed with the same deterministic hash.
            camera.transform.position = new Vector3(0f, 55f, -10f);
            director.Refresh();
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(initialRoots[i],
                    director.GetLayerRoot(i).position);
                Transform returned =
                    director.FindVisibleChunk(i, firstIndex);
                Assert.IsNotNull(returned);
                Assert.AreEqual(initialShapes[i],
                    returned.GetChild(1).localPosition);
            }

            // Repeated refresh never allocates additional scenery chunks.
            int[] rendererCounts = new int[3];
            for (int i = 0; i < 3; i++)
                rendererCounts[i] = director.GetLayerRoot(i)
                    .GetComponentsInChildren<SpriteRenderer>(true).Length;
            for (int n = 0; n < 4; n++) director.Refresh();
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(rendererCounts[i],
                    director.GetLayerRoot(i)
                    .GetComponentsInChildren<SpriteRenderer>(true).Length);

            Object.Destroy(host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PieceTemperatureChangesOnlyOnPinAndResetsOnPoolReuse()
        {
            var owner = new TestOwner();
            var host = NewObject("Warm cool test - normal");
            var box = host.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 1f);
            host.AddComponent<SpriteRenderer>();
            var piece = host.AddComponent<FallingPiece>();
            piece.role = SisyPieceRole.Normal;
            piece.shape = SisyPieceShape.Square;

            piece.Rent(owner, piece, 70001, Vector2.zero,
                Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
            SpriteRenderer art = piece.visual;
            Assert.IsNotNull(art);
            Assert.IsTrue(SisyPixelPieceArt.IsPixelArt(art.sprite));
            var edge = host.GetComponent<SisyPinnedEdgeVisual>();
            Assert.IsNotNull(edge);
            SpriteRenderer rim = edge.EdgeRenderer;
            Assert.IsNotNull(rim);
            Assert.IsFalse(rim.enabled,
                "Falling normal pieces must have no pinned rim.");
            Assert.AreEqual(SisyPixelPieceArt.StateTemperature(
                    SisyPieceRole.Normal, false), art.color,
                "Falling normal stone should keep its authored sprite with a warm tint.");

            piece.Pin();
            Assert.IsTrue(rim.enabled,
                "Only pinned normal stones may show the pale outline.");
            var feedback = host.GetComponent<SisyPiecePinFeedback>();
            Assert.IsNotNull(feedback);
            Assert.IsTrue(feedback.IsFlashing);
            Assert.AreEqual(0.42f, rim.color.a, 0.001f);
            feedback.Advance(SisyPiecePinFeedback.FlashDuration);
            Assert.IsFalse(feedback.IsFlashing);
            Assert.AreEqual(0.20f, rim.color.a, 0.001f);
            Assert.AreEqual(SisyPixelPieceArt.StateTemperature(
                    SisyPieceRole.Normal, true), art.color,
                "Pinned normal stone should switch to a cool tint.");
            Assert.IsTrue(piece.IsPinned);
            Assert.AreEqual(new Vector2(1f, 1f), box.size,
                "Changing temperature must not affect physics collider size.");

            piece.ReturnToPool();
            Assert.IsFalse(rim.enabled,
                "Pool cleanup hides the rim before the stone can reappear.");
            piece.Rent(owner, piece, 70002, new Vector2(2f, 1f),
                Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
            Assert.AreSame(art, piece.visual,
                "Visual child must be reused, not added on each rental.");
            Assert.AreSame(rim, edge.EdgeRenderer,
                "Pooling must reuse the same pinned edge renderer.");
            Assert.IsFalse(rim.enabled,
                "Re-rented falling stone cannot inherit a pinned rim.");
            Assert.AreEqual(SisyPixelPieceArt.StateTemperature(
                    SisyPieceRole.Normal, false), art.color,
                "Reused stone must not keep the previous pinned color.");
            piece.ReturnToPool();
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpecialPieceTemperaturePreservesPhaseAlphaAndInactiveDim()
        {
            var owner = new TestOwner();
            var host = NewObject("Warm cool test - phase");
            var box = host.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.55f, 0.52f);
            host.AddComponent<SpriteRenderer>();
            var piece = host.AddComponent<FallingPiece>();
            piece.role = SisyPieceRole.Special;
            piece.shape = SisyPieceShape.Rectangle;
            var phase = host.AddComponent<SisyPhaseAnchorFeature>();

            piece.Rent(owner, piece, 70100, Vector2.zero,
                Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
            SpriteRenderer art = piece.visual;
            Assert.IsNotNull(art);
            var edge = host.GetComponent<SisyPinnedEdgeVisual>();
            Assert.IsNotNull(edge);
            Assert.IsFalse(edge.EdgeRenderer.enabled);
            Assert.AreEqual(SisyPixelPieceArt.StateTemperature(
                SisyPieceRole.Special, false), art.color,
                "OnRented feature tint must preserve warm state.");

            piece.Pin();
            Assert.IsTrue(edge.EdgeRenderer.enabled);
            var feedback = host.GetComponent<SisyPiecePinFeedback>();
            Assert.IsNotNull(feedback);
            Assert.IsTrue(feedback.IsFlashing);
            Assert.AreEqual(0.42f, edge.EdgeRenderer.color.a, 0.001f);
            feedback.Advance(SisyPiecePinFeedback.FlashDuration);
            Assert.IsFalse(feedback.IsFlashing);
            Assert.AreEqual(0.15f, edge.EdgeRenderer.color.a, 0.001f,
                "Colored special stones get a lower-opacity permanent edge.");
            Assert.AreEqual(SisyPixelPieceArt.StateTemperature(
                SisyPieceRole.Special, true), art.color,
                "OnPinned feature tint must preserve cool state.");

            piece.Tick(3.01f, -100f, 100f);
            piece.Tick(1.01f, -100f, 100f);
            Assert.AreEqual(SisyPhaseAnchorFeature.PhaseState.Intangible,
                phase.CurrentState,
                "Phase transition must still work after temperature integration.");
            Assert.AreEqual(0.22f, art.color.a, 0.001f,
                "The phase block must retain its existing translucency.");
            Assert.IsTrue(edge.EdgeRenderer.enabled);
            Assert.AreEqual(0.15f * 0.22f,
                edge.EdgeRenderer.color.a, 0.001f,
                "The pinned rim must fade together with the phase block.");
            Color pinned = SisyPixelPieceArt.StateTemperature(
                SisyPieceRole.Special, true);
            Assert.AreEqual(pinned.r, art.color.r, 0.001f);
            Assert.AreEqual(pinned.g, art.color.g, 0.001f);
            Assert.AreEqual(pinned.b, art.color.b, 0.001f);
            Assert.IsFalse(box.enabled,
                "Temperature must not affect intangible collision logic.");

            SisyPixelPieceArt.SetInactive(piece);
            Assert.IsFalse(edge.EdgeRenderer.enabled,
                "A spent special field loses its outline.");
            Assert.AreEqual(0.55f, art.color.r, 0.001f);
            Assert.AreEqual(0.55f, art.color.g, 0.001f);
            Assert.AreEqual(0.55f, art.color.b, 0.001f);
            piece.ReturnToPool();
            yield return null;
        }

        [Test]
        public void PinDustSamplesAllFourSidesInsteadOfOnlyTheBottom()
        {
            Bounds bounds = new Bounds(
                new Vector3(7f, 3f, 0f),
                new Vector3(2.15f, 0.38f, 0.1f));
            Assert.AreEqual(12, SisyPiecePinFeedback.DustMoteCount,
                "The subdued one-shot uses three motes on each side.");

            int top = 0, right = 0, bottom = 0, left = 0;
            for (int i = 0; i < SisyPiecePinFeedback.DustMoteCount; i++)
            {
                Vector2 sample = SisyPiecePinFeedback.PerimeterSample(
                    bounds, i);
                if (sample.y > bounds.max.y)
                {
                    top++;
                    Assert.That(sample.x,
                        Is.InRange(bounds.min.x, bounds.max.x));
                }
                else if (sample.x > bounds.max.x)
                {
                    right++;
                    Assert.That(sample.y,
                        Is.InRange(bounds.min.y, bounds.max.y));
                }
                else if (sample.y < bounds.min.y)
                {
                    bottom++;
                    Assert.That(sample.x,
                        Is.InRange(bounds.min.x, bounds.max.x));
                }
                else if (sample.x < bounds.min.x)
                {
                    left++;
                    Assert.That(sample.y,
                        Is.InRange(bounds.min.y, bounds.max.y));
                }
                else Assert.Fail("Perimeter dust must start outside the stone");
            }

            Assert.AreEqual(3, top);
            Assert.AreEqual(3, right);
            Assert.AreEqual(3, bottom);
            Assert.AreEqual(3, left);
        }

        [Test]
        public void PinDustPerimeterCanProjectOntoCircleOrTriangleCollider()
        {
            GameObject round = NewObject("Round dust perimeter check");
            CircleCollider2D circle = round.AddComponent<CircleCollider2D>();
            circle.radius = 0.58f;
            round.transform.position = new Vector3(4f, 2f, 0f);

            GameObject tri = NewObject("Triangle dust perimeter check");
            PolygonCollider2D triangle = tri.AddComponent<PolygonCollider2D>();
            triangle.pathCount = 1;
            triangle.SetPath(0, new[]
            {
                new Vector2(-0.5625f, -0.5625f),
                new Vector2(0.5625f, -0.5625f),
                new Vector2(0f, 0.5625f)
            });
            tri.transform.position = new Vector3(-3f, 2f, 0f);

            Physics2D.SyncTransforms();
            foreach (Collider2D collider in new Collider2D[] { circle, triangle })
            {
                Bounds b = collider.bounds;
                for (int i = 0; i < SisyPiecePinFeedback.DustMoteCount; i++)
                {
                    Vector2 sample =
                        SisyPiecePinFeedback.PerimeterSample(b, i);
                    Vector2 contact = collider.ClosestPoint(sample);
                    Assert.IsFalse(float.IsNaN(contact.x) ||
                        float.IsNaN(contact.y),
                        "A curved or triangular block needs a finite particle origin.");
                    Assert.LessOrEqual(Vector2.Distance(contact, b.center),
                        b.extents.magnitude + 0.002f,
                        "Dust should originate at the real shape, not a detached bounding-box corner.");
                }
            }
        }

        [UnityTest]
        public IEnumerator PinFeedbackFlashesOnlyTheRimAndReusesPixelDust()
        {
            var owner = new TestOwner();
            var host = NewObject("Pin one-shot test");
            BoxCollider2D collider = host.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.35f, 0.52f);
            host.AddComponent<SpriteRenderer>();
            FallingPiece piece = host.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Rectangle;
            piece.role = SisyPieceRole.Normal;

            Vector3 rootScale = new Vector3(1.2f, 0.82f, 1f);
            piece.Rent(owner, piece, 70200, new Vector2(2f, 5f),
                (Vector2)rootScale, 0f, Vector2.zero, 0f, 21f, 30f);

            var feedback = host.GetComponent<SisyPiecePinFeedback>();
            var outline = host.GetComponent<SisyPinnedEdgeVisual>();
            Assert.IsNotNull(feedback);
            Assert.IsNotNull(outline);
            Assert.IsFalse(feedback.IsFlashing);
            Assert.IsNull(feedback.DustSystem,
                "Unpinned pieces should not allocate a particle emitter.");
            Vector3 artScale = piece.visual.transform.localScale;
            Assert.AreEqual(rootScale, host.transform.localScale);

            piece.Pin();
            Assert.AreEqual(1, owner.Pins);
            Assert.IsTrue(piece.IsPinned);
            Assert.IsTrue(outline.EdgeRenderer.enabled);
            Assert.IsTrue(feedback.IsFlashing);
            Assert.AreEqual(SisyPiecePinFeedback.FlashDuration,
                feedback.FlashRemaining, 0.0001f);
            Assert.AreEqual(SisyPiecePinFeedback.DustMoteCount,
                feedback.LastDustCount);
            Assert.IsNotNull(feedback.DustSystem);
            ParticleSystem dust = feedback.DustSystem;
            Assert.AreEqual(ParticleSystemSimulationSpace.World,
                dust.main.simulationSpace);
            Assert.IsFalse(dust.main.playOnAwake);
            Assert.GreaterOrEqual(dust.main.maxParticles,
                SisyPiecePinFeedback.DustMoteCount,
                "All twelve motes must fit in the reused emitter.");
            Assert.AreEqual(rootScale, host.transform.localScale,
                "Pin flash must never scale the physics root.");
            Assert.AreEqual(artScale, piece.visual.transform.localScale,
                "The full-image stretched sprite must stay unchanged.");
            Assert.AreEqual(new Vector2(1.35f, 0.52f), collider.size);
            Assert.AreEqual(Vector3.one * 1.025f,
                outline.EdgeRenderer.transform.localScale,
                "Only the thin rim can get a tiny visual punch.");
            Assert.AreEqual(0.42f, outline.EdgeRenderer.color.a, 0.001f);

            feedback.Advance(0.06f);
            Assert.IsTrue(feedback.IsFlashing);
            Assert.That(outline.EdgeRenderer.color.a,
                Is.InRange(0.20f, 0.42f));
            feedback.Advance(0.10f);
            Assert.IsFalse(feedback.IsFlashing);
            Assert.AreEqual(Vector3.one,
                outline.EdgeRenderer.transform.localScale);
            Assert.AreEqual(0.20f, outline.EdgeRenderer.color.a, 0.001f,
                "Pin flash should settle back to the permanent orange rim.");
            Assert.IsTrue(outline.EdgeRenderer.enabled);

            piece.Pin();
            Assert.AreEqual(1, owner.Pins,
                "Repeated Pin() calls must never replay the one-shot.");
            Assert.IsFalse(feedback.IsFlashing);

            piece.ReturnToPool();
            Assert.IsFalse(feedback.IsFlashing);
            Assert.IsFalse(outline.EdgeRenderer.enabled);
            Assert.AreEqual(0, dust.particleCount,
                "Recycling must clear short-lived dust immediately.");

            piece.Rent(owner, piece, 70201, new Vector2(3f, 5f),
                Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
            Assert.AreSame(feedback,
                host.GetComponent<SisyPiecePinFeedback>());
            Assert.AreSame(dust, feedback.DustSystem,
                "Pooling must reuse the initial particle emitter.");
            Assert.IsFalse(feedback.IsFlashing);
            Assert.IsFalse(outline.EdgeRenderer.enabled);
            Assert.AreEqual(0, feedback.LastDustCount);

            piece.Pin();
            Assert.AreEqual(2, owner.Pins);
            Assert.IsTrue(feedback.IsFlashing);
            Assert.AreSame(dust, feedback.DustSystem);
            Assert.AreEqual(SisyPiecePinFeedback.DustMoteCount,
                feedback.LastDustCount);
            piece.ReturnToPool();
            yield return null;
        }

        [UnityTest]
        public IEnumerator PinFeedbackPreservesPhaseOpacityAfterFlash()
        {
            var owner = new TestOwner();
            var host = NewObject("Phase pin one-shot test");
            host.AddComponent<BoxCollider2D>().size = new Vector2(1.55f, 0.52f);
            host.AddComponent<SpriteRenderer>();
            FallingPiece piece = host.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Rectangle;
            piece.role = SisyPieceRole.Special;
            SisyPhaseAnchorFeature feature =
                host.AddComponent<SisyPhaseAnchorFeature>();

            piece.Rent(owner, piece, 70202, Vector2.zero,
                Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
            piece.Pin();
            var feedback = host.GetComponent<SisyPiecePinFeedback>();
            var outline = host.GetComponent<SisyPinnedEdgeVisual>();
            Assert.IsTrue(feedback.IsFlashing);
            Assert.AreEqual(0.42f, outline.EdgeRenderer.color.a, 0.001f);
            feedback.Advance(1f);
            Assert.AreEqual(0.15f, outline.EdgeRenderer.color.a, 0.001f);

            piece.Tick(3.01f, -100f, 100f);
            piece.Tick(1.01f, -100f, 100f);
            Assert.AreEqual(SisyPhaseAnchorFeature.PhaseState.Intangible,
                feature.CurrentState);
            Assert.AreEqual(0.22f, piece.visual.color.a, 0.001f);
            Assert.AreEqual(0.15f * 0.22f,
                outline.EdgeRenderer.color.a, 0.001f,
                "Phase translucency must modulate the permanent rim.");

            piece.ReturnToPool();
            yield return null;
        }

        [UnityTest]
        public IEnumerator SettingsAreAccessibleDuringPauseWithoutConsumingCheatInput()
        {
            Assert.IsTrue(session.IsPlaying);
            session.TogglePause();
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            Assert.AreEqual(0f, Time.timeScale);

            SisySettingsMenu.Open();
            Assert.IsTrue(SisySettingsMenu.IsOpen);
            foreach (char key in SisyCheatPhraseMatcher.Phrase)
                input.ReceiveCheatCharacter(key);
            yield return null;
            Assert.IsFalse(input.CheatTyping);
            Assert.AreEqual(0, input.TakeCheatCompletions());
            Assert.AreEqual(0, session.PendingCheatUpgrades);
            Assert.AreEqual(0f, Time.timeScale,
                "Settings never remove the system pause.");

            SisySettingsMenu.Close();
            Assert.IsFalse(SisySettingsMenu.IsOpen);
            foreach (char key in SisyCheatPhraseMatcher.Phrase)
                input.ReceiveCheatCharacter(key);
            yield return null;
            Assert.AreEqual(1, session.PendingCheatUpgrades,
                "Cheat remains usable after returning to paused system menu.");

            session.DiscardCheatUpgrade();
            session.TogglePause();
            Assert.IsTrue(session.IsPlaying);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest] public IEnumerator SecretPhraseWorksOnlyInSystemPauseAndDoesNotAutoResume()
        {
            Assert.IsTrue(session.IsPlaying);
            Assert.AreEqual(SisyRoundState.Playing, session.State);
            Assert.IsFalse(input.CheatInputEnabled);

            // The phrase, including Y, has NO effect during active gameplay.
            foreach (char key in SisyCheatPhraseMatcher.Phrase)
                input.ReceiveCheatCharacter(key);
            yield return null;
            Assert.IsFalse(input.CheatTyping);
            Assert.AreEqual(0, input.TakeCheatCompletions());
            Assert.AreEqual(0, session.PendingCheatUpgrades);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(session.IsPlaying);

            session.TogglePause();
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(input.CheatInputEnabled);
            Assert.IsFalse(session.IsPlaying);

            input.ReceiveCheatCharacter('y');
            Assert.IsTrue(input.CheatTyping);
            // Y does not change the state: it was already paused by Esc.
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            foreach (char key in SisyCheatPhraseMatcher.Phrase.Substring(1))
                input.ReceiveCheatCharacter(key);
            yield return null;

            Assert.IsFalse(input.CheatTyping);
            Assert.AreEqual(1, session.PendingCheatUpgrades);
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(input.CheatModalOpen);

            // Esc or Space is allowed to close the real system pause even
            // with unspent rewards; the credit remains available next time.
            session.TogglePause();
            Assert.AreEqual(SisyRoundState.Playing, session.State);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1, session.PendingCheatUpgrades);
            session.TogglePause();
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(input.CheatModalOpen);
            Assert.AreEqual(1, session.PendingCheatUpgrades);

            SisyGameplayEffectResult result;
            Assert.IsFalse(session.TrySpendCheatUpgrade(
                SisyAbilityType.BreakCooldown, out result),
                "Hard-only cooldown is never offered in Test mode.");
            Assert.AreEqual(1, session.PendingCheatUpgrades);

            Assert.IsTrue(session.TrySpendCheatUpgrade(
                SisyAbilityType.JumpPower, out result));
            Assert.AreEqual(1, session.AbilityLevels.jumpPower);
            Assert.AreEqual(0, session.PendingCheatUpgrades);
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            Assert.AreEqual(0f, Time.timeScale,
                "Spending the secret credit must not auto-resume.");

            // A second phrase works inside the SAME pause session.
            foreach (char key in SisyCheatPhraseMatcher.Phrase)
                input.ReceiveCheatCharacter(key);
            yield return null;
            Assert.AreEqual(1, session.PendingCheatUpgrades);
            Assert.IsTrue(session.TrySpendCheatUpgrade(
                SisyAbilityType.JumpPower, out result));
            Assert.AreEqual(2, session.AbilityLevels.jumpPower);
            Assert.AreEqual(0, session.PendingCheatUpgrades);
            Assert.AreEqual(0f, Time.timeScale);

            foreach (char key in SisyCheatPhraseMatcher.Phrase)
                input.ReceiveCheatCharacter(key);
            yield return null;
            Assert.AreEqual(1, session.PendingCheatUpgrades);
            Assert.IsFalse(session.TrySpendCheatUpgrade(
                SisyAbilityType.JumpPower, out result));
            Assert.AreEqual(1, session.PendingCheatUpgrades);
            session.DiscardCheatUpgrade();
            Assert.AreEqual(0, session.PendingCheatUpgrades);
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            Assert.AreEqual(0f, Time.timeScale);

            // Only an explicit resume returns the user to play.
            session.TogglePause();
            Assert.AreEqual(SisyRoundState.Playing, session.State);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(input.CheatInputEnabled);
            Assert.IsTrue(session.IsPlaying);
        }

        [UnityTest]
        public IEnumerator EscResumeCancelsPartialPhraseWithoutGrantingUpgrade()
        {
            session.TogglePause();
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            input.ReceiveCheatCharacter('y');
            input.ReceiveCheatCharacter('o');
            Assert.IsTrue(session.IsEnteringCheat);

            // Escape is also valid when the secret was only partly entered.
            Assert.IsTrue(SisyInput.ShouldTogglePause(true, true, false, true));
            session.TogglePause();
            Assert.IsTrue(session.IsPlaying);
            Assert.IsFalse(input.CheatTyping);
            Assert.AreEqual(0, session.PendingCheatUpgrades);
            Assert.AreEqual(1f, Time.timeScale);

            session.TogglePause();
            Assert.AreEqual(SisyRoundState.Paused, session.State);
            Assert.IsTrue(input.CheatInputEnabled);
            Assert.IsFalse(input.CheatTyping);
            session.TogglePause();
            yield return null;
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

        [UnityTest] public IEnumerator CameraLookDownActivatesAfterHeldUpThreshold()
        {
            var cameraObject = NewObject("Look-down camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;

            var follow = cameraObject.AddComponent<SisyCamera>();
            follow.target = player;
            follow.config = session.config;
            follow.lookDownHoldSeconds = 3f;
            follow.lookDownPlayerViewportY = 0.58f;
            follow.lookDownShiftSpeed = 100f;

            typeof(SisyInput).GetProperty("UpHeld").SetValue(input, true);
            SetField(follow, "upHeldSeconds", 3f);
            yield return null;

            Call(follow, "LateUpdate");
            Assert.IsTrue(follow.LookDownActive);

            typeof(SisyInput).GetProperty("UpHeld").SetValue(input, false);
            SetField(follow, "upHeldSeconds", 0f);
            SetField(follow, "lookDownBlend", 0f);
            Call(follow, "LateUpdate");
            Assert.IsFalse(follow.LookDownActive);
        }

        [UnityTest] public IEnumerator TestPassthroughIgnoresOnlyFallingPieces()
        {
            var prefabObject = NewObject("Passthrough piece prefab");
            prefabObject.AddComponent<BoxCollider2D>();
            prefabObject.AddComponent<SpriteRenderer>();
            var prefab = prefabObject.AddComponent<FallingPiece>();

            var groundObject = NewObject("Passthrough ground");
            var groundCollider = groundObject.AddComponent<BoxCollider2D>();
            groundObject.AddComponent<SisyGround>();

            var camera = NewObject("Passthrough camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 10f, -10f);

            var spawnerObject = NewObject("Passthrough spawner");
            spawnerObject.SetActive(false);
            var spawner = spawnerObject.AddComponent<SisySpawner>();
            spawner.session = session;
            spawner.player = player;
            spawner.gameCamera = camera;
            spawner.piecePrefab = prefab;
            session.spawner = spawner;
            spawnerObject.SetActive(true);

            spawner.SpawnOne();
            yield return null;

            FallingPiece spawned = null;
            foreach (var candidate in spawnerObject.GetComponentsInChildren<FallingPiece>())
            {
                if (candidate != null && candidate.IsActive)
                {
                    spawned = candidate;
                    break;
                }
            }

            Assert.IsNotNull(spawned);
            Assert.IsNotNull(spawned.Hitbox);

            spawner.SetTestPiecePassthrough(player.Hitbox, true);
            Assert.IsTrue(Physics2D.GetIgnoreCollision(player.Hitbox, spawned.Hitbox));
            Assert.IsFalse(Physics2D.GetIgnoreCollision(player.Hitbox, groundCollider));

            spawner.SpawnOne();
            yield return null;

            foreach (var candidate in spawnerObject.GetComponentsInChildren<FallingPiece>())
            {
                if (candidate != null && candidate.IsActive)
                    Assert.IsTrue(Physics2D.GetIgnoreCollision(player.Hitbox, candidate.Hitbox));
            }

            spawner.SetTestPiecePassthrough(player.Hitbox, false);
            foreach (var candidate in spawnerObject.GetComponentsInChildren<FallingPiece>())
            {
                if (candidate != null && candidate.IsActive)
                    Assert.IsFalse(Physics2D.GetIgnoreCollision(player.Hitbox, candidate.Hitbox));
            }

            Assert.IsFalse(Physics2D.GetIgnoreCollision(player.Hitbox, groundCollider));
        }

        [UnityTest] public IEnumerator BreakPreviewMatchesCKeyAndRetargetsAfterDeletion()
        {
            var spawnerObject = NewObject("Break preview test spawner");
            var spawner = spawnerObject.AddComponent<SisySpawner>();
            spawner.session = session;
            spawner.player = player;
            session.spawner = spawner;

            FallingPiece SpawnPinned(string name, float x, int id)
            {
                GameObject go = NewObject(name);
                go.AddComponent<BoxCollider2D>();
                go.AddComponent<SpriteRenderer>();
                FallingPiece piece = go.AddComponent<FallingPiece>();
                piece.Rent(spawner, piece, id, new Vector2(x, 0f),
                    Vector2.one, 0f, Vector2.zero, 0f, 21f, 60f);
                piece.Pin();
                return piece;
            }

            FallingPiece farther = SpawnPinned("Farther pinned block", -0.25f, 801);
            FallingPiece closer = SpawnPinned("Closer pinned block", 0.10f, 802);
            Physics2D.SyncTransforms();

            var indicator = NewObject("Break preview marker")
                .AddComponent<SisyBreakTargetIndicator>();
            indicator.session = session;
            indicator.spawner = spawner;
            indicator.player = player;
            indicator.Refresh();

            TextMesh letter = indicator.GetComponent<TextMesh>();
            MeshRenderer letterRenderer = indicator.GetComponent<MeshRenderer>();
            Assert.IsNotNull(letter);
            Assert.IsNotNull(letterRenderer);
            Assert.IsTrue(letterRenderer.enabled,
                "An eligible pinned piece should show a white C.");
            Assert.AreEqual("C", letter.text);
            Assert.AreEqual(TextAnchor.MiddleCenter, letter.anchor);
            Assert.AreEqual(TextAlignment.Center, letter.alignment);
            Assert.AreEqual(Color.white, letter.color);
            Assert.AreEqual(0.07f, letter.characterSize, 0.0001f,
                "C marker should stay smaller than the prototype player head.");
            Assert.AreSame(closer, spawner.FindNearestBreakable(player));
            Assert.AreSame(closer, indicator.CurrentTarget,
                "Preview must select the exact piece C will delete.");
            Assert.Less(
                Vector2.Distance(indicator.transform.position,
                    closer.Hitbox.bounds.center), 0.001f);
            // A pause/modal screen must not keep showing an actionable target.
            session.TogglePause();
            indicator.Refresh();
            Assert.IsNull(indicator.CurrentTarget);
            Assert.IsFalse(letterRenderer.enabled);
            session.TogglePause();
            indicator.Refresh();
            Assert.AreSame(closer, indicator.CurrentTarget);

            Assert.IsTrue(spawner.BreakNearest(player));
            Assert.IsFalse(closer.IsActive);
            indicator.Refresh();
            Assert.IsTrue(letterRenderer.enabled);
            Assert.AreSame(farther, indicator.CurrentTarget);
            Assert.AreSame(farther, spawner.FindNearestBreakable(player));

            Assert.IsTrue(spawner.BreakNearest(player));
            indicator.Refresh();
            Assert.IsNull(indicator.CurrentTarget);
            Assert.IsFalse(letterRenderer.enabled);
            Assert.IsFalse(spawner.BreakNearest(player));
            yield return null;
        }

        [UnityTest] public IEnumerator WallCheeseTimerResetsAwayFromWallAndFistPunchesTowardCenter()
        {
            session.config.wallCheeseNearWallDistance = 2f;
            session.config.wallCheesePunishSeconds = 0.30f;
            session.config.wallCheesePunchTravelSeconds = 0.65f;
            session.config.wallCheesePunchUpwardSpeed = 4.5f;

            var groundObject = NewObject("Wall punishment ground");
            groundObject.transform.position = new Vector3(0f, -0.5f, 0f);
            var ground = groundObject.AddComponent<BoxCollider2D>();
            ground.size = new Vector2(36f, 1f);
            groundObject.AddComponent<SisyGround>();

            var punisherObject = NewObject("Wall punishment");
            punisherObject.SetActive(false);
            var punisher = punisherObject.AddComponent<SisyWallCheesePunisher>();
            punisher.session = session;
            punisher.player = player;
            punisher.worldGround = ground;

            player.transform.position = new Vector3(-17f, 5f, 0f);
            Physics2D.SyncTransforms();

            punisher.Tick(0.20f);
            Assert.AreEqual(-1, punisher.CurrentWallSide);
            Assert.AreEqual(0.20f, punisher.WallSeconds, 0.0001f);
            Assert.IsFalse(punisher.PunchActive);

            player.transform.position = new Vector3(0f, 5f, 0f);
            Physics2D.SyncTransforms();
            punisher.Tick(0.10f);
            Assert.AreEqual(0, punisher.CurrentWallSide);
            Assert.AreEqual(0f, punisher.WallSeconds, 0.0001f);

            player.transform.position = new Vector3(-17f, 5f, 0f);
            Physics2D.SyncTransforms();
            punisher.Tick(0.31f);

            Assert.IsTrue(punisher.PunchActive);
            Assert.AreEqual(-1, punisher.LastPunchSide);

            punisher.Tick(0.21f);

            var body = player.GetComponent<Rigidbody2D>();
            Assert.Greater(body.linearVelocity.x, 0f);
            Assert.GreaterOrEqual(body.linearVelocity.y, 4.5f);
            Assert.Greater(player.ExternalHorizontalControlLockRemaining, 0f);

            punisher.Tick(1f);
            Assert.IsFalse(punisher.PunchActive);

            yield return null;
        }

        [UnityTest] public IEnumerator HeightTargetedLaunchUsesRiseAcceleration()
        {
            session.config.unitsPerMeter = 1f;
            session.config.riseAcceleration = 20f;

            player.LaunchUpToHeightMeters(700f);

            float expected = Mathf.Sqrt(2f * 20f * 700f);
            Assert.AreEqual(expected, player.VerticalSpeed, 0.0001f);
            Assert.IsFalse(player.Grounded);
            yield return null;
        }

        [UnityTest] public IEnumerator HeightTargetedTestLaunchBypassesUpwardRestSnapUntilApex()
        {
            player.LaunchUpToHeightMeters(120f);
            Assert.IsTrue(player.RestSnapBypassActive);

            var body = player.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.down;
            Call(player, "FixedUpdate");

            Assert.IsFalse(player.RestSnapBypassActive);
            yield return null;
        }

        [UnityTest] public IEnumerator GenericLaunchAppliesBounceSpeed()
        {
            player.LaunchUpward(14.5f);
            Assert.AreEqual(14.5f, player.VerticalSpeed, 0.0001f);
            Assert.IsFalse(player.Grounded);
            yield return null;
        }

        [UnityTest] public IEnumerator MovingAnchorRollsMotionOnPinAndReversesAtRange()
        {
            var go = NewObject("Moving anchor");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<SpriteRenderer>();

            var feature = go.AddComponent<SisyMovingAnchorFeature>();
            feature.minSpeed = 1.5f;
            feature.maxSpeed = 1.5f;
            feature.travelDistance = 1f;

            var piece = go.AddComponent<FallingPiece>();
            var owner = new TestOwner();
            piece.Rent(owner, piece, 101, Vector2.zero, Vector2.one,
                0f, Vector2.zero, 0f, 21f, 30f);

            Assert.AreEqual(0f, feature.CurrentSpeed, 0.0001f);
            Assert.AreEqual(0, feature.CurrentDirection);

            piece.Pin();

            var body = piece.GetComponent<Rigidbody2D>();
            Assert.AreEqual(RigidbodyType2D.Kinematic, body.bodyType);
            Assert.AreEqual(1.5f, feature.CurrentSpeed, 0.0001f);
            Assert.That(Mathf.Abs(feature.CurrentDirection), Is.EqualTo(1));
            Assert.AreEqual(
                feature.CurrentDirection * 1.5f,
                body.linearVelocity.x,
                0.0001f);

            int firstDirection = feature.CurrentDirection;
            piece.SetPinnedPositionX(firstDirection * 1.05f);
            piece.Tick(0.02f, -100f, 100f);

            Assert.AreEqual(-firstDirection, feature.CurrentDirection);
            Assert.AreEqual(
                feature.CurrentDirection * 1.5f,
                body.linearVelocity.x,
                0.0001f);

            yield return null;
        }

        [UnityTest]
        public IEnumerator MagnetAndRepulsorFieldIsCompletelyHiddenUntilPinned()
        {
            var owner = new TestOwner();

            for (int type = 0; type < 2; type++)
            {
                bool magnet = type == 0;
                var go = NewObject(magnet
                    ? "Blind-box magnet" : "Blind-box repulsor");
                go.AddComponent<CircleCollider2D>();
                go.AddComponent<SpriteRenderer>();

                SisyMagnetAnchorFeature gravityFeature = magnet
                    ? go.AddComponent<SisyMagnetAnchorFeature>() : null;
                SisyRepulsorAnchorFeature blastFeature = !magnet
                    ? go.AddComponent<SisyRepulsorAnchorFeature>() : null;

                var piece = go.AddComponent<FallingPiece>();
                piece.shape = SisyPieceShape.Circle;
                piece.Rent(owner, piece, 2100 + type, Vector2.zero,
                    Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);

                // New falling pieces must not even allocate the field visual.
                Assert.IsNull(go.GetComponent<SisyRadialFieldVisuals>(),
                    "Unpinned pieces must not create range rings.");
                Assert.IsNull(FindDirectChild(go.transform, "Field / Range"));
                Assert.IsNull(FindDirectChild(go.transform, "Field / Radius label"));
                Assert.AreEqual(0f,
                    magnet ? gravityFeature.radius : blastFeature.radius);
                piece.Tick(0.3f, -100f, 100f);
                Assert.IsNull(go.GetComponent<SisyRadialFieldVisuals>(),
                    "Falling updates must not spawn an animated preview.");

                // Pin rolls a new 3-8m value, then reveals its true circle.
                piece.Pin();
                SisyRadialFieldVisuals visuals =
                    go.GetComponent<SisyRadialFieldVisuals>();
                Assert.IsNotNull(visuals);
                Assert.IsTrue(visuals.IsVisible);
                float locked = magnet
                    ? gravityFeature.radius : blastFeature.radius;
                Assert.That(locked, Is.InRange(3f, 8f));
                Assert.AreEqual(locked, visuals.DisplayRadius, 0.0001f);
                Assert.IsTrue(visuals.RevealedRadiusText.EndsWith("m"));
                Assert.IsNotNull(FindDirectChild(go.transform, "Field / Range"));
                Assert.IsTrue(FindDirectChild(go.transform, "Field / Range")
                    .GetComponent<LineRenderer>().enabled);
                Assert.IsTrue(FindDirectChild(go.transform, "Field / Radius label")
                    .GetComponent<Renderer>().enabled);

                if (magnet)
                    Assert.AreEqual(1.3f, gravityFeature.PulseRemaining,
                        0.0001f);
                else
                    Assert.AreEqual(1.2f, blastFeature.PulseRemaining,
                        0.0001f);
                piece.Tick(0.17f, -100f, 100f);
                Assert.AreEqual(locked, visuals.DisplayRadius, 0.0001f,
                    "Once pinned, the actual radius remains constant.");

                piece.ReturnToPool();
                Assert.IsFalse(visuals.IsVisible);
                Assert.IsEmpty(visuals.RevealedRadiusText);
                Assert.IsFalse(FindDirectChild(go.transform, "Field / Range")
                    .GetComponent<LineRenderer>().enabled);
                Assert.IsFalse(FindDirectChild(go.transform, "Field / Radius label")
                    .GetComponent<Renderer>().enabled);

                // Reused piece: all previous visual and radius data is hidden.
                piece.Rent(owner, piece, 2200 + type, Vector2.zero,
                    Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
                Assert.IsFalse(visuals.IsVisible);
                Assert.AreEqual(0f, visuals.DisplayRadius);
                Assert.AreEqual(0f,
                    magnet ? gravityFeature.radius : blastFeature.radius);
                Assert.IsEmpty(visuals.RevealedRadiusText);
                piece.Tick(0.2f, -100f, 100f);
                Assert.IsFalse(visuals.IsVisible);

                piece.Pin();
                Assert.IsTrue(visuals.IsVisible);
                Assert.That(magnet ? gravityFeature.radius : blastFeature.radius,
                    Is.InRange(3f, 8f));
                piece.ReturnToPool();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator BothRadialFieldsExpireExactlyAfterSeventhPulseAndResetOnReuse()
        {
            var owner = new TestOwner();
            for (int kind = 0; kind < 2; kind++)
            {
                bool magnet = kind == 0;
                var sourceObject = NewObject(magnet
                    ? "Seven-pulse Magnet" : "Seven-pulse Repulsor");
                sourceObject.AddComponent<CircleCollider2D>();
                sourceObject.AddComponent<SpriteRenderer>();

                SisyMagnetAnchorFeature gravity = magnet
                    ? sourceObject.AddComponent<SisyMagnetAnchorFeature>() : null;
                SisyRepulsorAnchorFeature repel = magnet
                    ? null : sourceObject.AddComponent<SisyRepulsorAnchorFeature>();
                if (magnet)
                {
                    gravity.minRadius = gravity.maxRadius = 5.5f;
                    gravity.pulseIntervalSeconds = 1.3f;
                    gravity.maxPulses = 7;
                }
                else
                {
                    repel.minRadius = repel.maxRadius = 5.5f;
                    repel.pulseIntervalSeconds = 1.2f;
                    repel.maxPulses = 7;
                    repel.pinnedPushSpeed = 1.386f;
                }

                var source = sourceObject.AddComponent<FallingPiece>();
                source.shape = SisyPieceShape.Circle;
                source.Rent(owner, source, 3200 + kind, Vector2.zero,
                    Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
                Assert.AreEqual(0, magnet ? gravity.PulsesFired : repel.PulsesFired);
                Assert.IsNull(sourceObject.GetComponent<SisyRadialFieldVisuals>(),
                    "No range graphics appear before the anchor is fixed.");

                source.Pin();
                var visuals = sourceObject.GetComponent<SisyRadialFieldVisuals>();
                Assert.IsTrue(visuals.IsVisible);
                Assert.AreEqual(5.5f, visuals.DisplayRadius, 0.0001f);

                var targetObject = NewObject("Pulse test loose block " + kind);
                targetObject.AddComponent<BoxCollider2D>();
                targetObject.AddComponent<SpriteRenderer>();
                var target = targetObject.AddComponent<FallingPiece>();
                target.Rent(owner, target, 3300 + kind, new Vector2(2f, 0f),
                    Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
                Rigidbody2D targetBody = targetObject.GetComponent<Rigidbody2D>();

                var pinnedObject = NewObject("Pulse test pinned block " + kind);
                pinnedObject.AddComponent<BoxCollider2D>();
                pinnedObject.AddComponent<SpriteRenderer>();
                var pinned = pinnedObject.AddComponent<FallingPiece>();
                pinned.Rent(owner, pinned, 3400 + kind, new Vector2(-2f, 0f),
                    Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
                pinned.Pin();
                Rigidbody2D pinnedBody = pinnedObject.GetComponent<Rigidbody2D>();
                Physics2D.SyncTransforms();

                float interval = magnet ? 1.3f : 1.2f;
                for (int attempt = 1; attempt <= 7; attempt++)
                {
                    targetBody.linearVelocity = Vector2.zero;

                    // Preserve absolute pulse cadence, including the 0.01s
                    // overshoot from the previous tick. Do not assume the
                    // remaining time is always a full interval.
                    float expectedRemaining = interval - (attempt == 1 ? 0f : 0.01f);
                    Assert.AreEqual(expectedRemaining,
                        magnet ? gravity.PulseRemaining : repel.PulseRemaining, 0.0001f);
                    source.Tick(expectedRemaining - 0.05f, -100f, 100f);
                    Assert.AreEqual(attempt - 1,
                        magnet ? gravity.PulsesFired : repel.PulsesFired,
                        "The pulse counter cannot increment early.");
                    Assert.AreEqual(0f, targetBody.linearVelocity.x, 0.0001f,
                        "No loose-block impulse between pulses.");

                    source.Tick(0.06f, -100f, 100f);
                    Assert.AreEqual(attempt,
                        magnet ? gravity.PulsesFired : repel.PulsesFired);
                    if (magnet)
                        Assert.Less(targetBody.linearVelocity.x, -0.01f);
                    else
                        Assert.Greater(targetBody.linearVelocity.x, 0.01f);
                    Assert.AreEqual(attempt == 7,
                        magnet ? gravity.IsExhausted : repel.IsExhausted);

                    if (attempt < 7)
                    {
                        Assert.IsTrue(visuals.IsVisible);
                        Assert.AreEqual(5.5f, visuals.DisplayRadius, 0.0001f);
                    }
                }

                Assert.IsTrue(source.IsActive,
                    "Spent radial anchors remain in the world.");
                Assert.IsTrue(source.IsPinned,
                    "Depletion must never unpin the block.");
                Assert.AreEqual(RigidbodyType2D.Static,
                    sourceObject.GetComponent<Rigidbody2D>().bodyType);
                Assert.IsTrue(source.GetComponent<Collider2D>().enabled);
                Assert.IsFalse(visuals.IsVisible,
                    "After pulse 7 the entire field indicator must disappear.");
                Assert.AreEqual(0f, visuals.DisplayRadius);
                Assert.AreEqual(string.Empty, visuals.RevealedRadiusText);
                Assert.IsFalse(FindDirectChild(sourceObject.transform, "Field / Range")
                    .GetComponent<LineRenderer>().enabled);
                Assert.IsFalse(FindDirectChild(sourceObject.transform, "Field / Shockwave")
                    .GetComponent<LineRenderer>().enabled);
                Assert.IsFalse(FindDirectChild(sourceObject.transform, "Field / Radius label")
                    .GetComponent<Renderer>().enabled);
                Assert.AreEqual(0f, magnet ? gravity.radius : repel.radius);

                targetBody.linearVelocity = Vector2.zero;
                Vector2 pinnedBefore = pinnedBody.position;
                source.Tick(10f, -100f, 100f);
                Assert.AreEqual(7, magnet ? gravity.PulsesFired : repel.PulsesFired,
                    "There must never be an eighth pulse.");
                Assert.AreEqual(Vector2.zero, targetBody.linearVelocity,
                    "Spent anchors must never act on falling blocks.");
                Assert.AreEqual(pinnedBefore, pinnedBody.position,
                    "Spent Repulsor must also stop its continuous pinned drift.");

                source.ReturnToPool();
                Assert.AreEqual(0, magnet ? gravity.PulsesFired : repel.PulsesFired);
                Assert.IsFalse(magnet ? gravity.IsExhausted : repel.IsExhausted);
                source.Rent(owner, source, 3500 + kind, Vector2.zero,
                    Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
                Assert.IsFalse(visuals.IsVisible);
                source.Pin();
                Assert.IsTrue(visuals.IsVisible);
                Assert.AreEqual(0, magnet ? gravity.PulsesFired : repel.PulsesFired);
                Assert.AreEqual(interval,
                    magnet ? gravity.PulseRemaining : repel.PulseRemaining,
                    0.0001f);
                source.ReturnToPool();
                target.ReturnToPool();
                pinned.ReturnToPool();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StrongMagnetPullsPlayerAndLooseBlocksAndRecyclesVisuals()
        {
            var playerBody = player.GetComponent<Rigidbody2D>();
            player.transform.position = new Vector3(6f, 0f, 0f);
            playerBody.position = player.transform.position;
            playerBody.linearVelocity = Vector2.zero;
            playerBody.simulated = true;

            var owner = new TestOwner();
            var anchorObject = NewObject("Enhanced magnet");
            anchorObject.AddComponent<CircleCollider2D>();
            anchorObject.AddComponent<SpriteRenderer>();
            var feature = anchorObject.AddComponent<SisyMagnetAnchorFeature>();
            feature.minRadius = 8f;
            feature.maxRadius = 8f;
            feature.acceleration = 22f;
            feature.pulseIntervalSeconds = 1.3f;
            var magnet = anchorObject.AddComponent<FallingPiece>();
            magnet.shape = SisyPieceShape.Circle;
            magnet.Rent(owner, magnet, 1601, Vector2.zero, Vector2.one,
                0f, Vector2.zero, 0f, 21f, 30f);
            magnet.Pin();

            var visuals = magnet.GetComponent<SisyRadialFieldVisuals>();
            Assert.IsNotNull(visuals);
            Assert.IsTrue(visuals.IsVisible);
            Transform magnetRange = FindDirectChild(anchorObject.transform, "Field / Range");
            Transform magnetSweep = FindDirectChild(anchorObject.transform, "Field / Shockwave");
            Assert.IsNotNull(magnetRange);
            Assert.IsNotNull(magnetSweep);
            Assert.IsTrue(magnetRange.GetComponent<LineRenderer>().enabled,
                "Magnet must display the same always-on range circle as Repulsor.");
            Assert.IsFalse(magnetSweep.GetComponent<LineRenderer>().enabled,
                "The inward sweep must wait for the first 1.3-second pulse.");
            Assert.AreEqual(8f, visuals.DisplayRadius, 0.0001f);
            Assert.IsTrue(visuals.IsMagnet);
            Assert.IsNotNull(FindDirectChild(anchorObject.transform, "Field / Inward mote 0"));

            var targetObject = NewObject("Magnet loose target");
            targetObject.AddComponent<BoxCollider2D>();
            targetObject.AddComponent<SpriteRenderer>();
            var loose = targetObject.AddComponent<FallingPiece>();
            loose.Rent(owner, loose, 1602, new Vector2(3f, 2f), Vector2.one,
                0f, Vector2.zero, 0f, 21f, 30f);

            Physics2D.SyncTransforms();
            Rigidbody2D looseBody = loose.GetComponent<Rigidbody2D>();
            magnet.Tick(1.20f, -100f, 100f);
            Assert.AreEqual(0f, looseBody.linearVelocity.x, 0.0001f,
                "No pull may occur before the full 1.3-second interval.");
            Assert.IsFalse(magnetSweep.GetComponent<LineRenderer>().enabled,
                "The inward sweep and attraction must share the same timer.");
            Assert.AreEqual(0.10f, feature.PulseRemaining, 0.0001f);

            magnet.Tick(0.11f, -100f, 100f);
            Assert.Less(looseBody.linearVelocity.x,
                -0.1f, "A Magnet pulse must pull nearby loose blocks.");
            Assert.IsTrue(magnetSweep.GetComponent<LineRenderer>().enabled,
                "The physical pulse must launch the inward green wave.");
            float afterFirstPull = looseBody.linearVelocity.x;
            Call(player, "FixedUpdate");
            Assert.Less(playerBody.linearVelocity.x, -0.1f,
                "Magnet attraction must also affect player physics.");
            Call(player, "FixedUpdate");
            Assert.Less(playerBody.linearVelocity.x, -0.1f,
                "Magnetic drift should survive ordinary movement controls.");

            magnet.Tick(0.10f, -100f, 100f);
            Assert.Less(magnetSweep.GetComponent<LineRenderer>()
                .GetPosition(0).x, visuals.DisplayRadius,
                "The pulse's green wave should move inward.");
            Assert.AreEqual(afterFirstPull, looseBody.linearVelocity.x,
                0.0001f, "No additional continuous force between pulses.");

            magnet.Tick(1.21f, -100f, 100f);
            Assert.Less(looseBody.linearVelocity.x, afterFirstPull,
                "A second pull must occur on the next 1.3-second cycle.");
            Assert.IsTrue(feature.PulseRemaining > 0f);
            magnet.ReturnToPool();
            Assert.AreEqual(0f, feature.PulseRemaining,
                "A pooled magnet must not retain its previous pulse timer.");
            Assert.IsFalse(visuals.IsVisible,
                "Pooled anchors must not leave behind visible field rings.");
            playerBody.simulated = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator StrongRepulsorClearsLooseBlocksKnocksPlayerAndDrawsWave()
        {
            var playerBody = player.GetComponent<Rigidbody2D>();
            player.transform.position = new Vector3(4.5f, 0f, 0f);
            playerBody.position = player.transform.position;
            playerBody.linearVelocity = Vector2.zero;
            playerBody.simulated = true;

            var owner = new TestOwner();
            var anchorObject = NewObject("Enhanced repulsor");
            anchorObject.AddComponent<BoxCollider2D>();
            anchorObject.AddComponent<SpriteRenderer>();
            var feature = anchorObject.AddComponent<SisyRepulsorAnchorFeature>();
            feature.minRadius = 6f;
            feature.maxRadius = 6f;
            feature.impulse = 9.625f;
            feature.pulseIntervalSeconds = 1.2f;
            var repulsor = anchorObject.AddComponent<FallingPiece>();
            repulsor.Rent(owner, repulsor, 1701, Vector2.zero, Vector2.one,
                0f, Vector2.zero, 0f, 21f, 30f);
            repulsor.Pin();

            var targetObject = NewObject("Repulsor loose target");
            targetObject.AddComponent<BoxCollider2D>();
            targetObject.AddComponent<SpriteRenderer>();
            var loose = targetObject.AddComponent<FallingPiece>();
            loose.Rent(owner, loose, 1702, new Vector2(3f, 2f), Vector2.one,
                0f, Vector2.zero, 0f, 21f, 30f);

            Physics2D.SyncTransforms();
            repulsor.Tick(1.21f, -100f, 100f);
            Assert.Greater(loose.GetComponent<Rigidbody2D>().linearVelocity.x,
                0.1f, "Pulse must clear loose blocks outward.");
            Assert.Greater(playerBody.linearVelocity.x, 0.1f,
                "Pulse must throw a nearby player outward.");
            Assert.Greater(player.ExternalHorizontalControlLockRemaining, 0f,
                "The immediate knockback must survive the next control tick.");

            var visuals = repulsor.GetComponent<SisyRadialFieldVisuals>();
            Assert.IsNotNull(visuals);
            Assert.IsTrue(visuals.IsVisible);
            Assert.AreEqual(6f, visuals.DisplayRadius, 0.0001f);
            Assert.IsFalse(visuals.IsMagnet);
            Transform range = FindDirectChild(anchorObject.transform, "Field / Range");
            Assert.IsNotNull(range);
            LineRenderer circle = range.GetComponent<LineRenderer>();
            Assert.IsTrue(circle.enabled);
            // Once pinned, the visual circle exactly matches the locked
            // 6m trial radius on all four sides.
            Assert.AreEqual(6f, circle.GetPosition(0).x, 0.001f);
            Assert.AreEqual(-6f, circle.GetPosition(32).x, 0.001f);
            Assert.AreEqual(6f, circle.GetPosition(16).y, 0.001f);
            Assert.AreEqual(-6f, circle.GetPosition(48).y, 0.001f);
            Transform wave = FindDirectChild(anchorObject.transform, "Field / Shockwave");
            Assert.IsNotNull(wave);
            Assert.IsTrue(wave.GetComponent<LineRenderer>().enabled);
            repulsor.ReturnToPool();
            Assert.IsFalse(visuals.IsVisible);
            playerBody.simulated = false;
            yield return null;
        }

        [UnityTest] public IEnumerator MagnetAnchorPullsOnlyNearbyFallingPieces()
        {
            var owner = new TestOwner();

            FallingPiece MakePiece(string name, Vector2 position, bool pinned, bool magnet)
            {
                var go = NewObject(name);
                go.transform.position = position;
                go.AddComponent<CircleCollider2D>();
                go.AddComponent<SpriteRenderer>();

                if (magnet)
                {
                    var feature = go.AddComponent<SisyMagnetAnchorFeature>();
                    feature.minRadius = 5f;
                    feature.maxRadius = 5f;
                    feature.acceleration = 8f;
                }

                var piece = go.AddComponent<FallingPiece>();
                piece.shape = SisyPieceShape.Circle;
                piece.Rent(owner, piece, Random.Range(1, 100000), position, Vector2.one,
                    0f, Vector2.zero, 0f, 21f, 30f);

                if (pinned)
                    piece.Pin();

                return piece;
            }

            var magnet = MakePiece("Magnet", Vector2.zero, true, true);
            var nearbyFalling = MakePiece("Nearby falling", new Vector2(2f, 0f), false, false);
            var nearbyPinned = MakePiece("Nearby pinned", new Vector2(-2f, 0f), true, false);
            var farFalling = MakePiece("Far falling", new Vector2(8f, 0f), false, false);

            Physics2D.SyncTransforms();

            magnet.Tick(1.31f, -100f, 100f);

            var nearbyBody = nearbyFalling.GetComponent<Rigidbody2D>();
            var pinnedBody = nearbyPinned.GetComponent<Rigidbody2D>();
            var farBody = farFalling.GetComponent<Rigidbody2D>();

            Assert.Less(nearbyBody.linearVelocity.x, 0f);
            Assert.AreEqual(Vector2.zero, pinnedBody.linearVelocity);
            Assert.AreEqual(0f, farBody.linearVelocity.x, 0.0001f);

            yield return null;
        }

        [UnityTest]
        public IEnumerator RepulsorGraduallyPushesPinnedPiecesWithoutUnpinning()
        {
            var owner = new TestOwner();

            FallingPiece MakePiece(string name, Vector2 location, bool repulsor)
            {
                var go = NewObject(name);
                go.transform.position = location;
                go.AddComponent<BoxCollider2D>();
                go.AddComponent<SpriteRenderer>();
                if (repulsor)
                {
                    var feature = go.AddComponent<SisyRepulsorAnchorFeature>();
                    feature.minRadius = 6f;
                    feature.maxRadius = 6f;
                    feature.pinnedPushSpeed = 1.386f;
                    feature.pulseIntervalSeconds = 1.2f;
                }

                var piece = go.AddComponent<FallingPiece>();
                piece.Rent(owner, piece, Random.Range(1, 100000),
                    location, Vector2.one, 0f, Vector2.zero, 0f, 21f, 30f);
                return piece;
            }

            // First prove unpinned Repulsors have no push field.
            FallingPiece source = MakePiece(
                "Pinned drift Repulsor", Vector2.zero, true);
            FallingPiece right = MakePiece(
                "Pinned block right", new Vector2(3f, 0f), false);
            FallingPiece left = MakePiece(
                "Pinned block left", new Vector2(-3f, 0f), false);
            FallingPiece far = MakePiece(
                "Pinned block outside field", new Vector2(6.2f, 0f), false);
            right.Pin();
            left.Pin();
            far.Pin();

            Rigidbody2D rightBody = right.GetComponent<Rigidbody2D>();
            Rigidbody2D leftBody = left.GetComponent<Rigidbody2D>();
            Rigidbody2D farBody = far.GetComponent<Rigidbody2D>();

            Physics2D.SyncTransforms();
            source.Tick(0.1f, -100f, 100f);
            Assert.AreEqual(3f, rightBody.position.x, 0.0001f,
                "No repulsion until the source itself is pinned.");

            source.Pin();
            var feature = source.GetComponent<SisyRepulsorAnchorFeature>();
            Assert.AreEqual(1.386f, feature.pinnedPushSpeed, 0.0001f);

            source.Tick(0.1f, -100f, 100f);
            float firstRightX = rightBody.position.x;
            float firstLeftX = leftBody.position.x;
            Assert.Greater(firstRightX, 3f);
            Assert.Less(firstLeftX, -3f);
            Assert.Less(firstRightX - 3f, 0.25f,
                "Continuous push should be gradual, not an impulse jump.");
            Assert.AreEqual(1.1f, feature.PulseRemaining, 0.0001f,
                "Pinned drift must work before any outward pulse occurs.");

            source.Tick(0.1f, -100f, 100f);
            Assert.Greater(rightBody.position.x, firstRightX,
                "Each tick should push the right piece farther outward.");
            Assert.Less(leftBody.position.x, firstLeftX,
                "Each tick should push the left piece farther outward.");
            Assert.AreEqual(6.2f, farBody.position.x, 0.0001f,
                "A fixed piece just outside the pinned 6m range stays still.");
            Assert.AreEqual(Vector2.zero, rightBody.linearVelocity);
            Assert.AreEqual(Vector2.zero, leftBody.linearVelocity);
            Assert.IsTrue(right.IsPinned);
            Assert.IsTrue(left.IsPinned);
            Assert.IsTrue(far.IsPinned);
            Assert.AreEqual(RigidbodyType2D.Static, rightBody.bodyType);
            Assert.AreEqual(RigidbodyType2D.Static, leftBody.bodyType);
            Assert.AreEqual(Vector2.zero,
                source.GetComponent<Rigidbody2D>().position,
                "The Repulsor must not push itself.");

            source.ReturnToPool();
            yield return null;
        }

        [UnityTest] public IEnumerator RepulsorAnchorPulsesOnlyNearbyFallingPieces()
        {
            var owner = new TestOwner();

            FallingPiece MakePiece(string name, Vector2 position, bool pinned, bool repulsor)
            {
                var go = NewObject(name);
                go.transform.position = position;
                go.AddComponent<CircleCollider2D>();
                go.AddComponent<SpriteRenderer>();

                if (repulsor)
                {
                    var feature = go.AddComponent<SisyRepulsorAnchorFeature>();
                    feature.minRadius = 5f;
                    feature.maxRadius = 5f;
                    feature.pulseIntervalSeconds = 1.2f;
                    feature.impulse = 4.5f;
                }

                var piece = go.AddComponent<FallingPiece>();
                piece.shape = SisyPieceShape.Circle;
                piece.Rent(owner, piece, Random.Range(1, 100000), position, Vector2.one,
                    0f, Vector2.zero, 0f, 21f, 30f);

                if (pinned)
                    piece.Pin();

                return piece;
            }

            var repulsor = MakePiece("Repulsor", Vector2.zero, true, true);
            var feature = repulsor.GetComponent<SisyRepulsorAnchorFeature>();
            var nearbyFalling = MakePiece("Nearby falling", new Vector2(2f, 0f), false, false);
            var nearbyPinned = MakePiece("Nearby pinned", new Vector2(-2f, 0f), true, false);
            var farFalling = MakePiece("Far falling", new Vector2(8f, 0f), false, false);

            Physics2D.SyncTransforms();

            repulsor.Tick(0.6f, -100f, 100f);
            Assert.AreEqual(0f, nearbyFalling.GetComponent<Rigidbody2D>().linearVelocity.x, 0.0001f);

            repulsor.Tick(0.61f, -100f, 100f);

            var nearbyBody = nearbyFalling.GetComponent<Rigidbody2D>();
            var pinnedBody = nearbyPinned.GetComponent<Rigidbody2D>();
            var farBody = farFalling.GetComponent<Rigidbody2D>();

            Assert.Greater(nearbyBody.linearVelocity.x, 0f);
            Assert.AreEqual(Vector2.zero, pinnedBody.linearVelocity);
            Assert.AreEqual(0f, farBody.linearVelocity.x, 0.0001f);
            Assert.That(feature.PulseRemaining, Is.GreaterThan(0f));

            yield return null;
        }

        [UnityTest] public IEnumerator JesterBombFuseStartsOnSpawnAndDoesNotResetWhenPinned()
        {
            var owner = new TestOwner();

            FallingPiece MakePiece(string name, Vector2 position, bool pinned, bool jester)
            {
                var go = NewObject(name);
                go.transform.position = position;
                go.AddComponent<CircleCollider2D>();
                go.AddComponent<SpriteRenderer>();

                if (jester)
                {
                    var feature = go.AddComponent<SisyJesterBombFeature>();
                    feature.minFuseSeconds = 3f;
                    feature.maxFuseSeconds = 3f;
                    feature.warningSeconds = 0.8f;
                    feature.explosionRadius = 3.2f;
                    feature.playerKnockbackSpeed = 0f;
                }

                var piece = go.AddComponent<FallingPiece>();
                piece.shape = SisyPieceShape.Circle;
                piece.Rent(owner, piece, Random.Range(1, 100000), position, Vector2.one,
                    0f, Vector2.zero, 0f, 21f, 30f);

                if (pinned)
                    piece.Pin();

                return piece;
            }

            var jester = MakePiece("Jester bomb", Vector2.zero, false, true);
            var feature = jester.GetComponent<SisyJesterBombFeature>();
            var nearbyFalling = MakePiece("Nearby falling", new Vector2(1.2f, 0f), false, false);
            var nearbyPinned = MakePiece("Nearby pinned", new Vector2(-1.2f, 0f), true, false);
            var farFalling = MakePiece("Far falling", new Vector2(6f, 0f), false, false);

            Physics2D.SyncTransforms();

            Assert.AreEqual(3f, feature.RolledFuseSeconds, 0.0001f);
            Assert.AreEqual(3f, feature.FuseRemaining, 0.0001f);

            jester.Tick(1.2f, -100f, 100f);
            float beforePin = feature.FuseRemaining;
            Assert.That(beforePin, Is.EqualTo(1.8f).Within(0.0001f));

            jester.Pin();
            Assert.AreEqual(beforePin, feature.FuseRemaining, 0.0001f);

            jester.Tick(0.8f, -100f, 100f);
            Assert.That(feature.FuseRemaining, Is.EqualTo(1f).Within(0.0001f));
            Assert.IsTrue(jester.IsActive);

            jester.Tick(1.01f, -100f, 100f);

            Assert.IsFalse(jester.IsActive);
            Assert.IsFalse(nearbyFalling.IsActive);
            Assert.IsFalse(nearbyPinned.IsActive);
            Assert.IsTrue(farFalling.IsActive);

            yield return null;
        }

        [UnityTest] public IEnumerator CorruptAnchorInfectsNearestPinnedPieceAndLeavesNewAngle()
        {
            var owner = new TestOwner();

            FallingPiece MakePiece(string name, Vector2 position, bool pinned, bool corrupt)
            {
                var go = NewObject(name);
                go.transform.position = position;
                go.AddComponent<BoxCollider2D>();
                go.AddComponent<SpriteRenderer>();

                if (corrupt)
                {
                    var feature = go.AddComponent<SisyCorruptAnchorFeature>();
                    feature.radius = 4.5f;
                    feature.pulseIntervalSeconds = 1f;
                    feature.corruptionDurationSeconds = 2f;
                    feature.corruptionDegreesPerSecond = 90f;
                }

                var piece = go.AddComponent<FallingPiece>();
                piece.Rent(owner, piece, Random.Range(1, 100000), position, Vector2.one,
                    0f, Vector2.zero, 0f, 21f, 30f);

                if (pinned)
                    piece.Pin();

                return piece;
            }

            var corrupt = MakePiece("Corrupt anchor", Vector2.zero, true, true);
            var feature = corrupt.GetComponent<SisyCorruptAnchorFeature>();
            var nearestPinned = MakePiece("Nearest pinned", new Vector2(1.5f, 0f), true, false);
            var fartherPinned = MakePiece("Farther pinned", new Vector2(3f, 0f), true, false);
            var nearbyFalling = MakePiece("Nearby falling", new Vector2(1f, 0f), false, false);

            Physics2D.SyncTransforms();

            corrupt.Tick(1.01f, -100f, 100f);

            Assert.AreEqual(1, feature.LastPulseCorruptedCount);
            Assert.IsTrue(nearestPinned.IsCorrupted);
            Assert.IsFalse(fartherPinned.IsCorrupted);
            Assert.IsFalse(nearbyFalling.IsCorrupted);

            float startRotation = nearestPinned.GetComponent<Rigidbody2D>().rotation;
            nearestPinned.Tick(1f, -100f, 100f);
            float duringRotation = nearestPinned.GetComponent<Rigidbody2D>().rotation;
            Assert.AreNotEqual(startRotation, duringRotation);

            nearestPinned.Tick(1.1f, -100f, 100f);
            Assert.IsFalse(nearestPinned.IsCorrupted);

            float finalRotation = nearestPinned.GetComponent<Rigidbody2D>().rotation;
            nearestPinned.Tick(0.5f, -100f, 100f);
            Assert.AreEqual(
                finalRotation,
                nearestPinned.GetComponent<Rigidbody2D>().rotation,
                0.0001f);

            yield return null;
        }

        [UnityTest] public IEnumerator PhaseAnchorCyclesCollisionOffAndBackOn()
        {
            var go = NewObject("Phase anchor");
            var collider = go.AddComponent<BoxCollider2D>();
            go.AddComponent<SpriteRenderer>();

            var feature = go.AddComponent<SisyPhaseAnchorFeature>();
            feature.solidSeconds = 3f;
            feature.warningSeconds = 1f;
            feature.intangibleSeconds = 1.5f;

            var piece = go.AddComponent<FallingPiece>();
            var owner = new TestOwner();
            piece.Rent(owner, piece, 202, Vector2.zero, Vector2.one,
                0f, Vector2.zero, 0f, 21f, 30f);
            piece.Pin();

            Assert.AreEqual(SisyPhaseAnchorFeature.PhaseState.Solid, feature.CurrentState);
            Assert.IsTrue(collider.enabled);

            piece.Tick(3.1f, -100f, 100f);
            Assert.AreEqual(SisyPhaseAnchorFeature.PhaseState.Warning, feature.CurrentState);
            Assert.IsTrue(collider.enabled);

            piece.Tick(1.0f, -100f, 100f);
            Assert.AreEqual(SisyPhaseAnchorFeature.PhaseState.Intangible, feature.CurrentState);
            Assert.IsFalse(collider.enabled);

            piece.Tick(1.5f, -100f, 100f);
            Assert.AreEqual(SisyPhaseAnchorFeature.PhaseState.Solid, feature.CurrentState);
            Assert.IsTrue(collider.enabled);

            piece.ReturnToPool();
            Assert.IsTrue(collider.enabled);

            yield return null;
        }

        [UnityTest] public IEnumerator BombAnchorStartsOnPinAndDestroysNearbyPinnedPieces()
        {
            var owner = new TestOwner();

            FallingPiece MakePiece(string name, Vector2 position, bool pinned, bool bomb)
            {
                var go = NewObject(name);
                go.AddComponent<BoxCollider2D>();
                go.AddComponent<SpriteRenderer>();
                if (bomb)
                {
                    var feature = go.AddComponent<SisyBombAnchorFeature>();
                    feature.fuseSeconds = 3f;
                    feature.warningSeconds = 1f;
                    feature.explosionRadius = 2.8f;
                    feature.playerKnockbackSpeed = 0f;
                }

                var piece = go.AddComponent<FallingPiece>();
                piece.Rent(owner, piece, Random.Range(1, 100000), position, Vector2.one,
                    0f, Vector2.zero, 0f, 21f, 30f);
                if (pinned) piece.Pin();
                return piece;
            }

            var bomb = MakePiece("Bomb anchor", Vector2.zero, false, true);
            var bombFeature = bomb.GetComponent<SisyBombAnchorFeature>();
            var nearbyPinned = MakePiece("Nearby pinned", new Vector2(1.5f, 0f), true, false);
            var nearbyFalling = MakePiece("Nearby falling", new Vector2(1f, 0f), false, false);
            var farPinned = MakePiece("Far pinned", new Vector2(4f, 0f), true, false);

            Physics2D.SyncTransforms();

            bomb.Tick(4f, -100f, 100f);
            Assert.IsTrue(bomb.IsActive);
            Assert.IsFalse(bombFeature.FuseStarted);

            bomb.Pin();
            Assert.IsTrue(bombFeature.FuseStarted);
            bomb.Tick(2f, -100f, 100f);
            Assert.IsTrue(bomb.IsActive);

            bomb.Tick(1.1f, -100f, 100f);
            Assert.IsFalse(bomb.IsActive);
            Assert.IsFalse(nearbyPinned.IsActive);
            Assert.IsTrue(nearbyFalling.IsActive);
            Assert.IsTrue(farPinned.IsActive);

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
            player.transform.position = new Vector2(0f, station.supportCollider.bounds.max.y + 0.515f);
            Physics2D.SyncTransforms();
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

        [Test]
        public void RestStationsUseDeterministicMoonlitStoneWithoutTouchingSupport()
        {
            var host = NewObject("Rest stone test host");
            var first = SisyRestStationFactory.Create(host.transform,
                session, player, session.config, 1, 30f);
            var second = SisyRestStationFactory.Create(host.transform,
                session, player, session.config, 2, 100f);

            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Sprite shared = null;

            foreach (SisyRestStation rest in new[] { first, second })
            {
                Assert.IsNotNull(rest.supportCollider);
                Assert.IsTrue(rest.supportCollider.enabled);
                Assert.IsFalse(rest.supportCollider.isTrigger);
                Assert.IsNotNull(rest.supportEffector);
                Assert.IsTrue(rest.supportEffector.useOneWay);
                Assert.AreEqual(160f, rest.supportEffector.surfaceArc, 0.001f);

                Transform platform = rest.supportRoot;
                Assert.IsNotNull(platform);
                var component = platform.GetComponent<SisyRestPlatform>();
                Assert.IsNotNull(component);
                Transform art = platform.Find(SisyRestPlatform.ArtworkChildName);
                Assert.IsNotNull(art);
                var visual = art.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(visual);
                Assert.IsNotNull(visual.sprite);
                Assert.IsNotNull(visual.sharedMaterial);
                Assert.IsTrue(
                    visual.sharedMaterial.shader.name.Contains("Sprite-Unlit-Default") ||
                    visual.sharedMaterial.shader.name == "Sprites/Default");
                Assert.IsFalse(platform.GetComponent<SpriteRenderer>().enabled);
                Assert.AreEqual(Color.white, visual.color);
                Assert.AreEqual(2, visual.sortingOrder);
                Assert.AreEqual(0, art.GetComponentsInChildren<Collider2D>().Length);
                Physics2D.SyncTransforms();
                Assert.AreEqual(rest.supportCollider.bounds.size.x,
                    visual.bounds.size.x, 0.005f);
                Assert.AreEqual(rest.supportCollider.bounds.size.y,
                    visual.bounds.size.y, 0.005f);
                Assert.AreEqual(rest.supportCollider.bounds.center,
                    visual.bounds.center);

                // Repeated calls should reuse the same art child and shared
                // procedural sprite rather than creating duplicate layers.
                Assert.IsTrue(component.EnsureArtwork());
                Assert.AreSame(art, platform.Find(SisyRestPlatform.ArtworkChildName));
                Assert.AreEqual(1, platform.childCount);
                if (shared == null)
                    shared = visual.sprite;
                else
                    Assert.AreSame(shared, visual.sprite);

                var field = typeof(SisyRestStation).GetField("fadeRenderers",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field);
                var cached = (SpriteRenderer[])field.GetValue(rest);
                CollectionAssert.Contains(cached, visual,
                    "New visual must participate in rest station warning / fade / retirement.");
            }
            Assert.AreEqual(2, host.GetComponentsInChildren<SisyRestStation>().Length);
        }

        [UnityTest] public IEnumerator CommittedSceneLoadsAndNpcUpgradeWorksWithoutRegeneration()
        {
            yield return SceneManager.LoadSceneAsync("Sisyphus_100m", LoadSceneMode.Additive);
            yield return null; // Allow scene Start callbacks to create legacy-scene NPCs.
            var scene = SceneManager.GetSceneByName("Sisyphus_100m");
            SisyGameSession liveSession = null;
            SisyRestStation station = null;
            int stationCount = 0;
            bool found30m = false;
            bool found100m = false;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    Assert.IsNotNull(component, "Missing script in committed scene");
                var foundSession = root.GetComponentInChildren<SisyGameSession>();
                if (foundSession != null) liveSession = foundSession;
                var foundStations = root.GetComponentsInChildren<SisyRestStation>(true);
                for (int i = 0; i < foundStations.Length; i++)
                {
                    var foundStation = foundStations[i];
                    if (foundStation == null) continue;
                    stationCount++;
                    station = foundStation;
                    found30m |= Mathf.Abs(foundStation.transform.position.y - 30f) < 0.2f;
                    found100m |= Mathf.Abs(foundStation.transform.position.y - 100f) < 0.2f;
                }
            }
            Assert.IsNotNull(liveSession);
            Assert.IsNotNull(station);
            Assert.AreEqual(2, stationCount);
            Assert.IsTrue(found30m);
            Assert.IsTrue(found100m);
            Assert.AreEqual(120f,
                Object.FindFirstObjectByType<SisyTestLaunchPad>().launchHeightMeters,
                0.0001f);
            Assert.AreEqual(7f, station.retireDistanceWorld);
            Assert.IsNotNull(station.GetComponentInChildren<SisyNpc>());
            // Start the committed scene explicitly rather than relying on
            // title-screen input or the test runner's existing scene state.
            if (liveSession.State == SisyRoundState.ChoosingMode)
                liveSession.StartMode(SisyGameMode.Test);
            Assert.IsTrue(liveSession.IsPlaying);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (liveSession.spawner.TotalSpawned == 0 &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.Greater(liveSession.spawner.TotalSpawned, 0,
                "Committed scene must actually spawn stones.");

            var livePlayer = liveSession.player;
            var liveBody = livePlayer.GetComponent<Rigidbody2D>();
            // This test checks the committed scene wiring and NPC progression.
            // A separate regression exercises interpolated snap behavior.
            // Do not mix a teleported physics pose with an interpolated
            // rendering pose or depend on the prior frame's cached height.
            liveBody.interpolation = RigidbodyInterpolation2D.None;
            float top = station.supportCollider.bounds.max.y;
            Vector2 below = new Vector2(0f, top - 0.5f);
            livePlayer.transform.position = below;
            liveBody.position = below;
            liveBody.linearVelocity = Vector2.up;
            Physics2D.SyncTransforms();
            Call(station, "FixedUpdate");

            Vector2 arrival = new Vector2(0f, top + 0.1f);
            livePlayer.transform.position = arrival;
            liveBody.position = arrival;
            liveBody.linearVelocity = Vector2.up;
            Physics2D.SyncTransforms();
            Call(station, "FixedUpdate");
            Assert.IsTrue(station.HasConfirmedLanding,
                "Upward crossing must trigger real station landing: feet=" +
                livePlayer.Hitbox.bounds.min.y + ", top=" + top +
                ", velocity=" + liveBody.linearVelocity);
            Assert.IsTrue(liveSession.IsResting);
            var npc = station.GetComponentInChildren<SisyNpc>();
            Assert.IsTrue(npc.CanInteract);
            SisyGameplayEffectResult result;
            Assert.IsTrue(npc.TryApplyOffer(1, out result));
            Assert.AreEqual(1, liveSession.AbilityLevels.jumpPower);
            Assert.AreEqual(liveSession.config.baseJumpSpeed * 1.1f, liveSession.PlayerStats.JumpSpeed, 0.0001f);
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        private SisyRestStation MakeRestStation()
        {
            var go = NewObject("Regression rest station");
            go.SetActive(false);
            var station = go.AddComponent<SisyRestStation>();
            station.session = session;
            station.player = player;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(10f, 0.65f);
            collider.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            go.AddComponent<SisyGround>();
            go.AddComponent<SisyRestPlatform>().station = station;
            station.supportCollider = collider;
            station.supportEffector = effector;
            station.supportRoot = go.transform;
            station.fadeRoot = go.transform;
            go.SetActive(true);
            return station;
        }

        [UnityTest] public IEnumerator UndersideAndSideContactsCannotStopRain()
        {
            var station = MakeRestStation();
            yield return null;
            float top = station.supportCollider.bounds.max.y;
            foreach (var position in new[] { new Vector2(0f, top - 0.2f),
                new Vector2(0f, top + 3f), new Vector2(6f, top + 0.5f) })
            {
                player.transform.position = position;
                Physics2D.SyncTransforms();
                station.ConfirmPlayerLanded(player);
                Assert.IsFalse(station.HasBeenVisited, "An approach/side touch is not a landing: " + position);
                Assert.IsTrue(session.RainEnabled, "Approaching from below must keep rain available");
            }
        }

        [UnityTest] public IEnumerator InterpolatedSnapActuallyPlacesFeetAboveFloor()
        {
            var station = MakeRestStation();
            yield return null;
            player.enabled = false;
            var body = player.GetComponent<Rigidbody2D>();
            body.simulated = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.gravityScale = 0f;
            float top = station.supportCollider.bounds.max.y;
            player.transform.position = new Vector2(0f, top + 0.1f);
            body.position = player.transform.position;
            Physics2D.SyncTransforms();
            player.SnapToFloor(top);
            station.ConfirmPlayerLanded(player);
            Assert.GreaterOrEqual(player.Hitbox.bounds.min.y, top - 0.01f,
                "Rest cannot start while the interpolated collider is still below the floor");
            Assert.IsTrue(station.HasBeenVisited);
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            Assert.GreaterOrEqual(player.Hitbox.bounds.min.y, top - 0.03f);
        }

        [UnityTest] public IEnumerator FallingBelowRestFloorRestoresRainBelowThePlatform()
        {
            var station = MakeRestStation();
            yield return null;
            float top = station.supportCollider.bounds.max.y;
            player.transform.position = new Vector2(0f, top + 0.515f);
            Physics2D.SyncTransforms();
            station.ConfirmPlayerLanded(player);
            Assert.IsFalse(session.RainEnabled);
            player.transform.position = new Vector2(0f, -3f);
            Physics2D.SyncTransforms();
            Call(station, "FixedUpdate");
            Assert.IsTrue(session.RainEnabled, "Falling off without a jump must not leave rain paused");
            var prefabObject = NewObject("Recovery piece");
            prefabObject.AddComponent<BoxCollider2D>();
            prefabObject.AddComponent<SpriteRenderer>();
            var prefab = prefabObject.AddComponent<FallingPiece>();
            var camera = NewObject("Recovery camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 10f, -10f);
            var spawner = NewObject("Recovery spawner").AddComponent<SisySpawner>();
            spawner.session = session;
            spawner.player = player;
            spawner.gameCamera = camera;
            spawner.restStation = station;
            spawner.piecePrefab = prefab;
            spawner.SpawnOne();
            var spawned = spawner.GetComponentInChildren<FallingPiece>();
            Assert.IsNotNull(spawned);
            Assert.Less(spawned.transform.position.y, station.PlatformBottom,
                "The intact station must not catch all recovery rain above the stranded player");
        }

        [UnityTest] public IEnumerator SteepSlidingNeverUsesRunAnimationWithOrWithoutInput()
        {
            player.enabled = false;
            var body = player.GetComponent<Rigidbody2D>();
            body.simulated = true;
            body.gravityScale = 0f;
            var animation = player.gameObject.AddComponent<SisyPlayerAnimation>();
            animation.visual = player.visual;
            var slope = NewObject("Steep slide surface");
            slope.AddComponent<SisyGround>();
            slope.AddComponent<BoxCollider2D>().size = new Vector2(20f, 0.5f);
            foreach (float angle in new[] { 75f, -75f })
            foreach (float speed in new[] { 0.5f, 3f, 10f })
            foreach (float direction in new[] { 0f, 1f, -1f })
            {
                slope.transform.rotation = Quaternion.Euler(0, 0, angle);
                Vector2 tangent = slope.transform.right;
                Vector2 normal = slope.transform.up;
                Vector2 position = normal * (0.25f + 0.5f * (Mathf.Abs(normal.x) + Mathf.Abs(normal.y)));
                player.transform.position = position;
                body.position = position;
                body.linearVelocity = tangent * (-Mathf.Sign(angle) * speed);
                typeof(SisyInput).GetProperty("Horizontal").SetValue(input, direction);
                // Jump grip can accept a steep surface. That must not imply walkable footing for animation.
                typeof(SisyPlayer).GetProperty("Grounded").SetValue(player, true);
                Physics2D.SyncTransforms();
                yield return new WaitForFixedUpdate();
                Call(animation, "Update");
                string state = animation.GetType().GetField("state", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(animation).ToString();
                Assert.AreNotEqual("Run", state, "angle=" + angle + " speed=" + speed + " input=" + direction);
            }
        }

        [UnityTest] public IEnumerator FlatFootingRunsOnlyWithInputAndNaturalLandingPausesRain()
        {
            var station = MakeRestStation();
            player.enabled = false;
            var body = player.GetComponent<Rigidbody2D>();
            body.simulated = true;
            body.gravityScale = 1f;
            player.transform.position = new Vector2(0f, 2f);
            body.position = player.transform.position;
            var animation = player.gameObject.AddComponent<SisyPlayerAnimation>();
            player.transform.position = new Vector2(0f, 2f);
            body.position = player.transform.position;
            Physics2D.SyncTransforms();
            yield return new WaitForSeconds(0.7f);
            Assert.IsTrue(station.HasBeenVisited, "A real top landing must still enter rest: " + player.transform.position + " feet=" + player.Hitbox.bounds.min.y + " velocity=" + body.linearVelocity);
            Assert.IsFalse(session.RainEnabled);
            Assert.IsTrue(player.HasWalkableFootContact(55f));
            typeof(SisyPlayer).GetProperty("Grounded").SetValue(player, true);
            foreach (float direction in new[] { -1f, 0f, 1f })
            {
                typeof(SisyInput).GetProperty("Horizontal").SetValue(input, direction);
                Call(animation, "Update");
                string state = animation.GetType().GetField("state", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(animation).ToString();
                Assert.AreEqual(direction == 0f ? "Idle" : "Run", state);
            }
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
