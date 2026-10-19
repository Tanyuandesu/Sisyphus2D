using NUnit.Framework;
using UnityEngine;

namespace Sisyphus2D.Tests
{
    public class ProgressionTests
    {
        private SisyGameConfig config;
        private SisyAbilityProgression progression;
        private SisyLanguage languageBeforeTest;

        [SetUp] public void SetUp()
        {
            languageBeforeTest = SisyLocalization.Language;
            SisyLocalization.SetLanguage(SisyLanguage.English, false);
            config = ScriptableObject.CreateInstance<SisyGameConfig>();
            progression = new SisyAbilityProgression();
            progression.Initialize(config);
        }
        [TearDown] public void TearDown()
        {
            Object.DestroyImmediate(config);
            SisyLocalization.SetLanguage(languageBeforeTest, false);
            SisySettingsMenu.Close();
        }

        [Test]
        public void PersistentRouteLandmarksCoverEveryRestBandAndContinueAboveGoal()
        {
            Assert.AreEqual(8, SisyBackgroundLandmark.RouteCount);
            bool beyondGoal = false;
            bool[] depthSeen = new bool[3];

            for (int i = 0; i < SisyBackgroundLandmark.RouteCount; i++)
            {
                SisyBackgroundLandmark.LandmarkSpec spec =
                    SisyBackgroundLandmark.RouteAt(i);
                Assert.IsNotEmpty(spec.name);
                Assert.That(spec.depthLayer, Is.InRange(0, 2));
                Assert.Greater(spec.topMeters, spec.bottomMeters);
                Assert.That(spec.horizontal, Is.InRange(-1f, 1f));
                depthSeen[spec.depthLayer] = true;
                if (spec.topMeters > 300f) beyondGoal = true;
            }
            Assert.IsTrue(beyondGoal,
                "The challenge may end at 300m but the world continues.");
            foreach (bool seen in depthSeen) Assert.IsTrue(seen);

            for (int meters = 0; meters <= 300; meters += 50)
            {
                int overlapping = 0;
                for (int i = 0; i < SisyBackgroundLandmark.RouteCount; i++)
                    if (SisyBackgroundLandmark.CoversHeight(
                        SisyBackgroundLandmark.RouteAt(i), meters))
                        overlapping++;
                Assert.Greater(overlapping, 0,
                    "Route must have a large landmark near " + meters + "m");
            }

            Assert.IsTrue(SisyBackgroundLandmark.CoversHeight(
                SisyBackgroundLandmark.RouteAt(0), 0f));
            Assert.IsTrue(SisyBackgroundLandmark.CoversHeight(
                SisyBackgroundLandmark.RouteAt(6), 300f));
        }

        [Test]
        public void LandmarkHeightProjectionUsesAbsoluteCameraWithoutDrift()
        {
            const float worldCenter = 205f;
            const float span = 74f;
            const float depth = 0.55f;
            Assert.AreEqual(205f,
                SisyBackgroundLandmark.ProjectedCenter(
                    worldCenter, 205f, depth), 0.0001f);
            Assert.IsTrue(SisyBackgroundLandmark.OverlapsView(
                worldCenter, span, 205f, depth, 5f));
            Assert.IsFalse(SisyBackgroundLandmark.OverlapsView(
                worldCenter, span, 20f, depth, 5f));
            Assert.IsFalse(SisyBackgroundLandmark.OverlapsView(
                worldCenter, span, 298f, depth, 5f));

            float original = SisyBackgroundLandmark.ProjectedCenter(
                worldCenter, 180f, depth);
            SisyBackgroundLandmark.ProjectedCenter(
                worldCenter, 240f, depth);
            Assert.AreEqual(original,
                SisyBackgroundLandmark.ProjectedCenter(
                    worldCenter, 180f, depth), 0.0001f);
            Assert.AreEqual(5f, SisyBackgroundLandmark.ProjectedCenter(
                5f, 5f, 0.08f), 0.0001f);
        }

        [Test]
        public void RemoteStoneFieldHeightScheduleAndSeedAreDeterministic()
        {
            Assert.IsFalse(SisyBackgroundDirector.HasStoneSite(0, 0));
            Assert.IsFalse(SisyBackgroundDirector.HasStoneSite(0, 30));

            Assert.IsTrue(SisyBackgroundDirector.HasStoneSite(1, 0));
            Assert.IsTrue(SisyBackgroundDirector.HasStoneSite(1, 3));
            Assert.IsTrue(SisyBackgroundDirector.HasStoneSite(2, 2));
            Assert.IsTrue(SisyBackgroundDirector.HasStoneSite(2, 5));
            Assert.IsFalse(SisyBackgroundDirector.HasStoneSite(0, 12, 0));
            Assert.IsFalse(SisyBackgroundDirector.HasStoneSite(1, 12, 99));
            Assert.IsFalse(SisyBackgroundDirector.HasStoneSite(2, 12, -1));

            Assert.AreEqual(3, SisyBackgroundDirector.FarSiteSlotsPerChunk);
            Assert.AreEqual(2, SisyBackgroundDirector.MidSiteSlotsPerChunk);
            int sitesAtFar = 0, sitesAtMid = 0;
            for (int index = 0; index < 30; index++)
            {
                for (int slot = 0; slot < 3; slot++)
                    if (SisyBackgroundDirector.HasStoneSite(1, index, slot))
                        sitesAtFar++;
                for (int slot = 0; slot < 2; slot++)
                    if (SisyBackgroundDirector.HasStoneSite(2, index, slot))
                        sitesAtMid++;
            }
            Assert.Greater(sitesAtFar, 20);
            Assert.Greater(sitesAtMid, 10);
            Assert.Less(sitesAtFar, 90);
            Assert.Less(sitesAtMid, 60);

            for (int slot = 0; slot < 3; slot++)
            {
                float x = SisyBackgroundDirector.SiteHorizontalFraction(
                    1, 9, slot);
                Assert.That(x, Is.InRange(0f, 1f));
                Assert.AreEqual(x, SisyBackgroundDirector.SiteHorizontalFraction(
                    1, 9, slot));
            }
            Assert.Less(
                SisyBackgroundDirector.SiteHorizontalFraction(1, 9, 0),
                SisyBackgroundDirector.SiteHorizontalFraction(1, 9, 1));
            Assert.Less(
                SisyBackgroundDirector.SiteHorizontalFraction(1, 9, 1),
                SisyBackgroundDirector.SiteHorizontalFraction(1, 9, 2));

            // Deterministic scenery seeds must be independent of refresh
            // order, while distant sites use distinct depth sequences.
            uint a = SisyBackgroundStoneField.Seed(9, 1);
            Assert.AreNotEqual(0u, a);
            Assert.AreEqual(a, SisyBackgroundStoneField.Seed(9, 1));
            Assert.AreNotEqual(a, SisyBackgroundStoneField.Seed(10, 1));
            Assert.AreNotEqual(a, SisyBackgroundStoneField.Seed(9, 2));
            Assert.AreEqual(7, SisyBackgroundStoneField.StoneCapacity);
        }

        [Test]
        public void DiffuseAirborneLatticeCoversEveryDepthWithoutScreenLock()
        {
            Vector2 cameraA = new Vector2(1f, 25f);
            Vector2 cameraB = new Vector2(5f, 55f);
            foreach (float depth in new[] { 0.08f, 0.25f, 0.55f })
            {
                Vector2 anchor = new Vector2(3.2f, 10.6f);
                Vector2 a = SisyBackgroundDriftLayer.ProjectLatticePoint(
                    cameraA, depth, anchor);
                Vector2 b = SisyBackgroundDriftLayer.ProjectLatticePoint(
                    cameraB, depth, anchor);
                Vector2 delta = b - a;
                Assert.AreEqual(
                    (cameraB.x - cameraA.x) * (1f - depth),
                    delta.x, 0.0001f);
                Assert.AreEqual(
                    (cameraB.y - cameraA.y) * (1f - depth),
                    delta.y, 0.0001f);

                int original = SisyBackgroundDriftLayer.LatticeIndex(
                    cameraA.y, depth, 2.4f);
                Assert.AreEqual(original,
                    SisyBackgroundDriftLayer.LatticeIndex(
                        cameraA.y, depth, 2.4f));
            }
            Assert.AreEqual(-1,
                SisyBackgroundDriftLayer.LatticeIndex(-0.1f, 0.25f, 2.4f));
        }

        [Test]
        public void BackgroundParallaxDependsOnAbsoluteCameraPosition()
        {
            Vector2 point = new Vector2(17f, 200f);
            Vector2 cameraStart = new Vector2(0f, 10f);
            Vector2 cameraLookDown = new Vector2(6f, 45f);
            float[] depths = { 0.08f, 0.25f, 0.55f };

            foreach (float depth in depths)
            {
                Vector2 expected = cameraLookDown * (1f - depth) +
                    point * depth;
                Vector2 result = SisyBackgroundDirector.ProjectWorldPoint(
                    point, cameraLookDown, depth);
                Assert.AreEqual(expected.x, result.x, 0.0001f);
                Assert.AreEqual(expected.y, result.y, 0.0001f);

                // Recomputing with the original camera pose is independent
                // of the intermediate look-down projection.
                Vector2 before = SisyBackgroundDirector.ProjectWorldPoint(
                    point, cameraStart, depth);
                Vector2 mid = SisyBackgroundDirector.ProjectWorldPoint(
                    point, cameraLookDown, depth);
                Vector2 after = SisyBackgroundDirector.ProjectWorldPoint(
                    point, cameraStart, depth);
                Assert.AreEqual(before, after);
                Assert.AreNotEqual(before, mid);
                Vector2 shift = SisyBackgroundDirector.CameraOffset(
                    cameraLookDown, depth) -
                    SisyBackgroundDirector.CameraOffset(
                        cameraStart, depth);
                Assert.AreEqual(
                    (cameraLookDown.x - cameraStart.x) * (1f - depth),
                    shift.x, 0.0001f);
                Assert.AreEqual(
                    (cameraLookDown.y - cameraStart.y) * (1f - depth),
                    shift.y, 0.0001f);
            }
        }

        [Test]
        public void BackgroundChunksAndRuinsAreStableAcrossCameraReturns()
        {
            const float chunk = 22f;
            Assert.AreEqual(0, SisyBackgroundDirector.ChunkAtHeight(0f, chunk));
            Assert.AreEqual(2, SisyBackgroundDirector.ChunkAtHeight(50f, chunk));
            Assert.AreEqual(13, SisyBackgroundDirector.ChunkAtHeight(300f, chunk));
            Assert.AreEqual(-1, SisyBackgroundDirector.ChunkAtHeight(-0.1f, chunk));

            // Hash-based shapes are determined only by segment/depth/index,
            // not frame count or UnityEngine.Random's gameplay seed.
            float v = SisyBackgroundDirector.Variation(5, 1, 19);
            Assert.AreEqual(v, SisyBackgroundDirector.Variation(5, 1, 19));
            Assert.That(v, Is.InRange(0f, 1f));
            Assert.AreNotEqual(v, SisyBackgroundDirector.Variation(6, 1, 19));
        }

        [Test]
        public void PixelAtlasHasFifteenCorrectSilhouettesAndPointFiltering()
        {
            string[] keys =
            {
                "normal_square", "normal_rectangle", "normal_trapezoid",
                "normal_triangle", "normal_circle", "temporary_anchor",
                "bounce", "rotating_anchor", "bomb_anchor",
                "moving_anchor", "phase_anchor", "magnet_anchor",
                "repulsor_anchor", "jester_bomb", "corrupt_anchor"
            };
            // Whole-user-image source regions; renderer scales separately
            // to collision extents at runtime without cropping.
            int[] widths = { 128,208,160,144,128,151,173,275,138,237,198,148,151,154,195 };
            int[] heights = { 128,96,128,144,128,92,67,49,138,59,67,148,151,154,113 };

            for (int i = 0; i < keys.Length; i++)
            {
                Sprite sprite = SisyPixelPieceArt.GetSprite(keys[i]);
                Assert.IsNotNull(sprite, "Missing Resources atlas sprite: " + keys[i]);
                Assert.AreEqual(widths[i], sprite.rect.width, 0.001f);
                Assert.AreEqual(heights[i], sprite.rect.height, 0.001f);
                Assert.AreEqual(SisyPixelPieceArt.PixelsPerUnit,
                    sprite.pixelsPerUnit, 0.001f);
                Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
                Assert.IsTrue(SisyPixelPieceArt.IsPixelArt(sprite));
            }
        }

        [Test]
        public void TemperatureTintKeepsPixelArtReadableAndDistinguishesPinnedState()
        {
            Color looseNormal = SisyPixelPieceArt.StateTemperature(
                SisyPieceRole.Normal, false);
            Color pinnedNormal = SisyPixelPieceArt.StateTemperature(
                SisyPieceRole.Normal, true);
            Color looseSpecial = SisyPixelPieceArt.StateTemperature(
                SisyPieceRole.Special, false);
            Color pinnedSpecial = SisyPixelPieceArt.StateTemperature(
                SisyPieceRole.Special, true);
            Color pinnedFunctional = SisyPixelPieceArt.StateTemperature(
                SisyPieceRole.Functional, true);

            Assert.Greater(looseNormal.r, looseNormal.b,
                "Falling stone should have a mild warm temperature.");
            Assert.Greater(pinnedNormal.b, pinnedNormal.r,
                "Pinned stone should have a mild cool temperature.");
            Assert.Greater(looseSpecial.r, looseSpecial.b);
            Assert.Greater(pinnedSpecial.b, pinnedSpecial.r);
            Assert.AreEqual(pinnedSpecial, pinnedFunctional);
            Assert.Greater(looseNormal.r - looseNormal.b,
                looseSpecial.r - looseSpecial.b,
                "Colored special blocks need a subtler temperature shift.");
            Assert.Greater(pinnedNormal.b - pinnedNormal.r,
                pinnedSpecial.b - pinnedSpecial.r);
            Assert.AreEqual(1f, looseNormal.a);
            Assert.AreEqual(1f, pinnedSpecial.a);

            foreach (Color color in new[]
                { looseNormal, pinnedNormal, looseSpecial, pinnedSpecial })
            {
                Assert.That(color.r, Is.InRange(0.90f, 1f));
                Assert.That(color.g, Is.InRange(0.90f, 1f));
                Assert.That(color.b, Is.InRange(0.90f, 1f));
            }
        }

        [Test]
        public void PixelArtTintPreservesSymbolsAndPhaseOpacity()
        {
            GameObject host = new GameObject("Pixel art tint");
            try
            {
                SpriteRenderer sr = host.AddComponent<SpriteRenderer>();
                sr.sprite = SisyPixelPieceArt.GetSprite("phase_anchor");
                Assert.IsNotNull(sr.sprite);
                SisyPixelPieceArt.SetTint(sr,
                    new Color(0.56f, 0.34f, 1f, 0.22f));
                Assert.AreEqual(Color.white.r, sr.color.r, 0.001f);
                Assert.AreEqual(Color.white.g, sr.color.g, 0.001f);
                Assert.AreEqual(Color.white.b, sr.color.b, 0.001f);
                Assert.AreEqual(0.22f, sr.color.a, 0.001f);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void PixelArtIdentityUsesFeatureNotSharedRectangleShape()
        {
            // Every one of these pieces is a Rectangle; shape alone would
            // give them the SAME sprite, which was the original visual bug.
            System.Type[] features =
            {
                typeof(SisyTemporaryAnchorFeature),
                typeof(SisyBounceFeature),
                typeof(SisyRotatingAnchorFeature),
                typeof(SisyMovingAnchorFeature),
                typeof(SisyPhaseAnchorFeature)
            };
            string[] expected =
            {
                "temporary_anchor", "bounce",
                "rotating_anchor", "moving_anchor", "phase_anchor"
            };
            for (int i = 0; i < features.Length; i++)
            {
                GameObject go = new GameObject("Pixel art identity " + expected[i]);
                try
                {
                    go.AddComponent<BoxCollider2D>();
                    go.AddComponent<Rigidbody2D>();
                    go.AddComponent<SpriteRenderer>();
                    FallingPiece piece = go.AddComponent<FallingPiece>();
                    piece.shape = SisyPieceShape.Rectangle;
                    piece.role = SisyPieceRole.Functional;
                    go.AddComponent(features[i]);
                    Assert.AreEqual(expected[i], SisyPixelPieceArt.IdentityOf(piece));
                    Assert.IsTrue(SisyPixelPieceArt.TryApply(piece));
                    Assert.AreEqual("SisyPixel/" + expected[i],
                        piece.visual.sprite.name);
                    Assert.AreNotSame(go.transform, piece.visual.transform,
                        "Independent art child must not scale the collider.");
                    Assert.IsFalse(go.GetComponent<SpriteRenderer>().enabled,
                        "Root renderer must not double-draw the art.");
                    Assert.AreEqual(SpriteDrawMode.Simple, piece.visual.drawMode);
                    Vector2 drawn = Vector2.Scale(
                        piece.visual.sprite.bounds.size,
                        (Vector2)piece.visual.transform.localScale);
                    Assert.AreEqual(1f, drawn.x, 0.001f);
                    Assert.AreEqual(1f, drawn.y, 0.001f);
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void PinnedBorderIsOnlyOutsideTheSilhouetteAndNeverCopiesArt()
        {
            foreach (string key in new[]
            {
                "normal_square", "normal_rectangle", "normal_trapezoid",
                "normal_triangle", "normal_circle", "temporary_anchor",
                "bounce", "rotating_anchor", "bomb_anchor",
                "moving_anchor", "phase_anchor", "magnet_anchor",
                "repulsor_anchor", "jester_bomb", "corrupt_anchor"
            })
            {
                GameObject go = new GameObject("Outline mask check " + key);
                try
                {
                    go.AddComponent<BoxCollider2D>();
                    go.AddComponent<Rigidbody2D>();
                    SpriteRenderer root = go.AddComponent<SpriteRenderer>();
                    FallingPiece piece = go.AddComponent<FallingPiece>();

                    // Test every authored sprite even when a role would
                    // normally require its matching feature component.
                    GameObject image = new GameObject("Artwork");
                    image.transform.SetParent(go.transform, false);
                    SpriteRenderer art = image.AddComponent<SpriteRenderer>();
                    art.sprite = SisyPixelPieceArt.GetSprite(key);
                    Assert.IsNotNull(art.sprite);
                    piece.visual = art;
                    var border = go.AddComponent<SisyPinnedEdgeVisual>();
                    border.Configure(piece, art);

                    Assert.IsNotNull(border.EdgeRenderer,
                        "Border should exist for " + key);
                    Sprite outline = border.EdgeRenderer.sprite;
                    Assert.AreEqual(art.sprite.rect.width + 6f,
                        outline.rect.width, 0.001f);
                    Assert.AreEqual(art.sprite.rect.height + 6f,
                        outline.rect.height, 0.001f);
                    Assert.AreEqual(art.sprite.pixelsPerUnit,
                        outline.pixelsPerUnit, 0.001f);
                    Assert.AreEqual(FilterMode.Point,
                        outline.texture.filterMode);
                    Assert.IsFalse(border.EdgeRenderer.enabled);
                    Assert.Less(border.EdgeRenderer.sortingOrder,
                        art.sortingOrder);
                    Assert.AreEqual(Vector3.one,
                        border.EdgeRenderer.transform.localScale);
                    Assert.AreEqual(0, border.EdgeRenderer
                        .GetComponents<Collider2D>().Length);
                    Color32[] colors = outline.texture.GetPixels32();
                    int width = outline.texture.width;
                    int height = outline.texture.height;
                    Assert.AreEqual(0, colors[0].a);
                    Assert.AreEqual(0,
                        colors[(height / 2) * width + width / 2].a,
                        "No duplicated artwork is allowed inside the block.");

                    int borderPixels = 0;
                    for (int i = 0; i < colors.Length; i++)
                        if (colors[i].a > 0) borderPixels++;
                    Assert.Greater(borderPixels, 0,
                        "The silhouette needs an external rim for " + key);
                    Assert.Less(borderPixels, colors.Length * 0.30f,
                        "Only a thin outline is allowed, not a full overlay.");

                    // Only graphic renderers may be added, not physics bodies.
                    Assert.AreSame(go.transform,
                        go.GetComponent<BoxCollider2D>().transform);
                    Assert.AreSame(root,
                        go.GetComponent<SpriteRenderer>());
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void UserAtlasStretchesEntireImageToBoxWithoutChangingPhysics()
        {
            GameObject go = new GameObject("User art stretch test");
            try
            {
                BoxCollider2D collision = go.AddComponent<BoxCollider2D>();
                collision.size = new Vector2(2.15f, 0.38f);
                collision.offset = new Vector2(0.08f, -0.03f);
                go.AddComponent<Rigidbody2D>();
                SpriteRenderer source = go.AddComponent<SpriteRenderer>();
                FallingPiece piece = go.AddComponent<FallingPiece>();
                piece.shape = SisyPieceShape.Rectangle;
                piece.role = SisyPieceRole.Special;
                go.AddComponent<SisyRotatingAnchorFeature>();

                Assert.IsTrue(SisyPixelPieceArt.TryApply(piece));
                SpriteRenderer art = piece.visual;
                Assert.IsNotNull(art);
                Assert.AreNotSame(source, art);
                Assert.AreSame(go.transform, collision.transform);
                Assert.AreEqual(new Vector2(2.15f, 0.38f), collision.size);
                Assert.AreEqual(new Vector2(0.08f, -0.03f),
                    (Vector2)art.transform.localPosition);
                Assert.IsFalse(source.enabled);
                Assert.IsTrue(art.enabled);
                Assert.AreEqual(SpriteDrawMode.Simple, art.drawMode);

                Vector2 drawn = Vector2.Scale(art.sprite.bounds.size,
                    (Vector2)art.transform.localScale);
                Assert.AreEqual(collision.size.x, drawn.x, 0.001f);
                Assert.AreEqual(collision.size.y, drawn.y, 0.001f);
                Assert.AreEqual("SisyPixel/rotating_anchor", art.sprite.name);

                // Re-apply/reuse must not create accumulating renderer
                // children, alter the parent's scale, or revert to crop.
                Vector3 rootScale = new Vector3(1.3f, 0.8f, 1f);
                go.transform.localScale = rootScale;
                Assert.IsTrue(SisyPixelPieceArt.TryApply(piece));
                Assert.AreEqual(rootScale, go.transform.localScale);
                Assert.AreEqual(2,
                    go.GetComponentsInChildren<SpriteRenderer>().Length - 1,
                    "Exactly one artwork renderer and one border renderer; no duplicates.");
                Assert.AreEqual(collision.size.x,
                    art.sprite.bounds.size.x * art.transform.localScale.x,
                    0.001f);
                Assert.AreEqual(collision.size.y,
                    art.sprite.bounds.size.y * art.transform.localScale.y,
                    0.001f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void UserAtlasFitsCircleAndTrapezoidToColliderLocalBounds()
        {
            GameObject round = new GameObject("User magnet stretch");
            GameObject trapezoid = new GameObject("User corrupt stretch");
            try
            {
                CircleCollider2D circle = round.AddComponent<CircleCollider2D>();
                circle.radius = 0.58f;
                Vector2 center, size;
                Assert.IsTrue(SisyPixelPieceArt.TryGetLocalColliderRect(
                    circle, out center, out size));
                Assert.AreEqual(1.16f, size.x, 0.001f);
                Assert.AreEqual(1.16f, size.y, 0.001f);

                PolygonCollider2D polygon =
                    trapezoid.AddComponent<PolygonCollider2D>();
                polygon.pathCount = 1;
                polygon.SetPath(0, new[]
                {
                    new Vector2(-0.76f, -0.44f),
                    new Vector2(0.76f, -0.44f),
                    new Vector2(0.50f, 0.44f),
                    new Vector2(-0.50f, 0.44f)
                });
                Assert.IsTrue(SisyPixelPieceArt.TryGetLocalColliderRect(
                    polygon, out center, out size));
                Assert.AreEqual(1.52f, size.x, 0.001f);
                Assert.AreEqual(0.88f, size.y, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(round);
                Object.DestroyImmediate(trapezoid);
            }
        }

        [Test]
        public void OverheadCooldownBarIgnoresSubpixelJitterButTracksMovement()
        {
            Vector2 previous = new Vector2(100f, 200f);

            // Tiny collider/camera disagreements should not vibrate the 8px bar.
            Vector2 jitter = SisyHUD.StabilizeOverheadCooldownPosition(
                previous, new Vector2(100.4f, 199.6f), 1f / 60f);
            Assert.AreEqual(previous, jitter);

            Vector2 moved = SisyHUD.StabilizeOverheadCooldownPosition(
                previous, new Vector2(120f, 210f), 1f / 60f);
            Assert.Greater(moved.x, previous.x);
            Assert.Less(moved.x, 120f);
            Assert.Greater(moved.y, previous.y);
            Assert.Less(moved.y, 210f);
            Assert.AreEqual(previous,
                SisyHUD.StabilizeOverheadCooldownPosition(
                    previous, new Vector2(120f, 210f), 0f));
        }

        [Test]
        public void OverheadCooldownBarSmoothingIsFrameRateIndependentAndSnapsOnTeleport()
        {
            Vector2 start = new Vector2(60f, 160f);
            Vector2 target = new Vector2(90f, 185f);
            Vector2 singleFrame = SisyHUD.StabilizeOverheadCooldownPosition(
                start, target, 0.04f);
            Vector2 halfFrame = SisyHUD.StabilizeOverheadCooldownPosition(
                start, target, 0.02f);
            halfFrame = SisyHUD.StabilizeOverheadCooldownPosition(
                halfFrame, target, 0.02f);
            Assert.AreEqual(singleFrame.x, halfFrame.x, 0.001f);
            Assert.AreEqual(singleFrame.y, halfFrame.y, 0.001f);

            Vector2 teleport = new Vector2(500f, 150f);
            Assert.AreEqual(teleport,
                SisyHUD.StabilizeOverheadCooldownPosition(
                    start, teleport, 1f / 60f),
                "Teleporting or cutting the camera must not drag the HUD bar.");
        }

        [Test]
        public void OfficialTitleShowsFirstAndModesOnlyAfterClickingStart()
        {
            GameObject host = new GameObject("Formal title flow test");
            try
            {
                SisyHUD hud = host.AddComponent<SisyHUD>();
                Assert.IsTrue(hud.IsShowingTitle,
                    "Startup enters the cover instead of mode selection.");

                hud.OpenModeSelection();
                Assert.IsFalse(hud.IsShowingTitle,
                    "Start opens the existing mode selector.");

                hud.ReturnToTitle();
                Assert.IsTrue(hud.IsShowingTitle,
                    "Back restores the cover without restarting gameplay.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void OfficialTitleButtonsStayOnRightAndDoNotObscureLeftSideArtwork()
        {
            Rect start = SisyTitleScreen.ButtonRect(1448, 1086, 0);
            Rect settings = SisyTitleScreen.ButtonRect(1448, 1086, 1);
            Rect logo = SisyTitleScreen.TitleRect(1448, 1086);

            Assert.Greater(start.xMin, 1448f * 0.65f,
                "The main menu must not obscure the left-side hero and cat.");
            Assert.Greater(settings.xMin, 1448f * 0.65f);
            Assert.Greater(settings.yMin, start.yMax);
            Assert.LessOrEqual(settings.xMax, 1448f);
            Assert.LessOrEqual(settings.yMax, 1086f);
            Assert.Greater(logo.xMin, 1448f * 0.38f);
            Assert.Less(logo.yMax, start.yMin);
            Assert.AreEqual(start.width, settings.width, 0.001f);
        }

        [Test]
        public void OfficialTitleLayoutAdaptsToWideAndCompactScreens()
        {
            foreach (Vector2Int resolution in new[]
            {
                new Vector2Int(1280, 720),
                new Vector2Int(1920, 1080),
                new Vector2Int(960, 720)
            })
            {
                Rect start = SisyTitleScreen.ButtonRect(
                    resolution.x, resolution.y, 0);
                Rect settings = SisyTitleScreen.ButtonRect(
                    resolution.x, resolution.y, 1);
                Assert.Greater(start.xMin, resolution.x * 0.60f);
                Assert.LessOrEqual(settings.xMax, resolution.x);
                Assert.LessOrEqual(settings.yMax, resolution.y);
                Assert.GreaterOrEqual(start.yMin, 0f);
                Assert.Greater(settings.yMin, start.yMax);
            }
        }

        [Test]
        public void OfficialTitleLabelsSwitchWithLanguage()
        {
            SisyLanguage[] languages =
            {
                SisyLanguage.English,
                SisyLanguage.Japanese,
                SisyLanguage.TraditionalChinese
            };
            for (int i = 0; i < languages.Length; i++)
            {
                SisyLocalization.SetLanguage(languages[i], false);
                string name = SisyLocalization.Text("title_name");
                string startLabel = SisyLocalization.Text("title_start");
                Assert.IsNotEmpty(name);
                Assert.IsNotEmpty(startLabel);
                Assert.AreNotEqual("title_start", startLabel);
                Assert.AreNotEqual("title_name", name);
                Assert.IsNotEmpty(SisyLocalization.Text("settings"));
            }
        }

        [Test]
        public void UnityLegacyRuntimeFontIsAvailableForImGuiFallback()
        {
            // In Unity 6, Arial.ttf is no longer a supported built-in name.
            // An explicit, valid fallback prevents all UI labels/buttons
            // from rendering engine error text when CJK fonts fail.
            Font fallback = Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf");
            Assert.IsNotNull(fallback,
                "The Unity 6 Latin fallback must exist.");
            Assert.IsTrue(fallback.HasCharacter('A'));
            Assert.IsTrue(fallback.HasCharacter('0'));
            SisyLocalization.SetLanguage(SisyLanguage.English, false);
            Assert.IsTrue(SisyLocalization.IsLanguageFontAvailable);
            Assert.AreEqual("SETTINGS  /  LANGUAGE",
                SisyLocalization.Text("settings_title"));
        }

        [Test]
        public void ThreeLanguagesUpdateExistingMenusNpcAbilitiesAndMessages()
        {
            SisyLanguage[] languages =
            {
                SisyLanguage.English,
                SisyLanguage.Japanese,
                SisyLanguage.TraditionalChinese
            };
            string[] menus = { "SETTINGS  /  LANGUAGE", "設定 ／ 言語", "設定／語言" };
            string[] pauses = { "PAUSED", "一時停止", "遊戲暫停" };
            string[] skills = { "JUMP POWER", "ジャンプ力", "跳躍能力" };
            string[] names = { "GUIDE", "案内人", "引導者" };

            for (int i = 0; i < languages.Length; i++)
            {
                SisyLocalization.SetLanguage(languages[i], false);
                // On devices without a usable CJK face, the safe English
                // fallback must appear instead of an internal font error.
                int translated = SisyLocalization.IsLanguageFontAvailable ? i : 0;
                Assert.AreEqual(menus[translated],
                    SisyLocalization.Text("settings_title"));
                Assert.AreEqual(pauses[translated],
                    SisyLocalization.Text("paused"));
                Assert.AreEqual(skills[translated],
                    SisyOfferPresentation.AbilityLabel(SisyAbilityType.JumpPower));
                Assert.AreEqual(names[translated], SisyLocalization.NpcName("Guide"));
                Assert.IsNotEmpty(SisyOfferPresentation.Description(
                    SisyAbilityType.BreakCooldown));
                Assert.IsNotEmpty(SisyOfferPresentation.Failure(
                    SisyNpcOfferFailure.RequiresRest));
                Assert.IsTrue(SisyLocalization.Format(
                    "secret_credits", 3).Contains("3"));
                Assert.IsTrue(SisyLocalization.Format(
                    "challenge_height", 17.5f, 24.2f).Contains("17"));
                Assert.AreEqual("UNKNOWN_NONSENSE",
                    SisyLocalization.Text("UNKNOWN_NONSENSE"),
                    "Missing translation keys should be visible in development.");
            }

            SisyLocalization.SetLanguage((SisyLanguage)999, false);
            Assert.AreEqual(SisyLanguage.English, SisyLocalization.Language);
        }

        [Test]
        public void LanguagePickerIsIndependentOfGameplayPauseAndPreservesPreviousChoice()
        {
            const string key = "Sisyphus2D.Language.v1";
            bool hadSavedChoice = PlayerPrefs.HasKey(key);
            int previousSavedChoice = PlayerPrefs.GetInt(key, 0);
            try
            {
                SisySettingsMenu.Open();
                Assert.IsTrue(SisySettingsMenu.IsOpen);
                SisyLocalization.SetLanguage(SisyLanguage.TraditionalChinese);
                Assert.AreEqual((int)SisyLanguage.TraditionalChinese,
                    PlayerPrefs.GetInt(key));
                SisyLocalization.SetLanguage(SisyLanguage.Japanese);
                Assert.AreEqual((int)SisyLanguage.Japanese,
                    PlayerPrefs.GetInt(key));
                SisySettingsMenu.Close();
                Assert.IsFalse(SisySettingsMenu.IsOpen);
                Assert.AreEqual(
                    SisyLocalization.IsLanguageFontAvailable
                        ? "設定 ／ 言語" : "SETTINGS  /  LANGUAGE",
                    SisyLocalization.Text("settings_title"));
            }
            finally
            {
                if (hadSavedChoice)
                    PlayerPrefs.SetInt(key, previousSavedChoice);
                else
                    PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                SisySettingsMenu.Close();
            }
        }

        [Test] public void UpgradeRebuildsBeforeNotifyingAndDoesNotChangeConfig()
        {
            float original = config.baseJumpSpeed;
            int notifications = 0;
            progression.StatsChanged += () => {
                notifications++;
                Assert.AreEqual(original * 1.1f, progression.Stats.JumpSpeed, 0.0001f);
            };
            var result = progression.Apply(new SisyGameplayEffect { ability = SisyAbilityType.JumpPower });
            Assert.IsTrue(result.Changed);
            Assert.AreEqual(1, progression.Levels.jumpPower);
            Assert.AreEqual(1, notifications);
            Assert.AreEqual(original, config.baseJumpSpeed);
        }

        [Test] public void CapAndNoOpDoNotEmitChanges()
        {
            progression.SetLevel(SisyAbilityType.JumpPower, 2);
            int events = 0;
            progression.EffectApplied += _ => events++;
            progression.StatsChanged += () => events++;
            var result = progression.Apply(new SisyGameplayEffect { ability = SisyAbilityType.JumpPower });
            Assert.IsFalse(result.applied);
            Assert.AreEqual(0, events);
            Assert.AreEqual(2, progression.Levels.jumpPower);
        }

        [Test] public void SetAndDebugPathsPublishAndResolveStats()
        {
            int changes = 0;
            progression.EffectApplied += _ => changes++;
            progression.SetLevel(SisyAbilityType.AnchorCapacity, 1);
            Assert.AreEqual(16, progression.Stats.MaxPinned);
            progression.SetDebugTier(2);
            Assert.AreEqual(7, changes);
            Assert.AreEqual(20, progression.Stats.MaxPinned);
            Assert.AreEqual(89f, progression.Stats.MaxJumpableSlopeAngle);
            progression.SetLevel(SisyAbilityType.JumpPower, -100);
            Assert.AreEqual(config.baseJumpSpeed, progression.Stats.JumpSpeed);
        }

        [Test] public void InvalidEffectsAreRejectedAndLargeUpgradeDoesNotOverflow()
        {
            Assert.IsFalse(progression.Apply(null).applied);
            Assert.IsFalse(progression.Apply(new SisyGameplayEffect { ability = (SisyAbilityType)999 }).applied);
            Assert.IsFalse(progression.Apply(new SisyGameplayEffect { operation = (SisyGameplayEffectOperation)999 }).applied);
            progression.SetLevel(SisyAbilityType.SlopeGrip, 1);
            progression.Apply(new SisyGameplayEffect { value = int.MaxValue });
            Assert.AreEqual(2, progression.Levels.slopeGrip);
        }

        [Test] public void AbilityReadModelHasNoPublicMutationMethods()
        {
            Assert.IsNull(typeof(ISisyAbilityLevels).GetMethod("Set"));
            Assert.IsNull(typeof(SisyAbilityLevels).GetMethod("Set"));
            Assert.IsNull(typeof(SisyAbilityLevels).GetField("jumpPower"));
            Assert.IsNull(typeof(SisyAbilityLevels).GetProperty("jumpPower").GetSetMethod());
        }

        [Test] public void IndependentPlayerGravityPreservesBaseline()
        {
            Assert.AreEqual(21f * 1.08f, config.easyPlayerFallGravity);
            Assert.AreEqual(29f * 1.08f, config.hardPlayerFallGravity);
            config.easy.boxGravity = 100f;
            Assert.AreEqual(21f * 1.08f, config.easyPlayerFallGravity);
        }

        [Test] public void SlowDescentDecayHoldsThenFadesThroughLowerTiers()
        {
            var tier = new SisyFloatTier(0.665f, 0.495f, 0.34f);
            const float stage = 3f;

            // L3: full for 3s, then 3s linear to L2, 3s to L1, 3s to normal fall.
            Assert.AreEqual(0.34f,
                SisySlowDescentDecay.ResolveMultiplier(tier, 2, 0f, stage), 0.0001f);
            Assert.AreEqual(0.34f,
                SisySlowDescentDecay.ResolveMultiplier(tier, 2, 3f, stage), 0.0001f);
            Assert.AreEqual((0.34f + 0.495f) * 0.5f,
                SisySlowDescentDecay.ResolveMultiplier(tier, 2, 4.5f, stage), 0.0001f);
            Assert.AreEqual(0.495f,
                SisySlowDescentDecay.ResolveMultiplier(tier, 2, 6f, stage), 0.0001f);
            Assert.AreEqual(0.665f,
                SisySlowDescentDecay.ResolveMultiplier(tier, 2, 9f, stage), 0.0001f);
            Assert.AreEqual(1f,
                SisySlowDescentDecay.ResolveMultiplier(tier, 2, 12f, stage), 0.0001f);

            // Lower starting tiers exhaust sooner.
            Assert.AreEqual(1f,
                SisySlowDescentDecay.ResolveMultiplier(tier, 1, 9f, stage), 0.0001f);
            Assert.AreEqual(1f,
                SisySlowDescentDecay.ResolveMultiplier(tier, 0, 6f, stage), 0.0001f);
        }

        [Test] public void SlowDescentTiersResolveToCurrentTuning()
        {
            progression.SetLevel(SisyAbilityType.SlowDescent, 0);
            Assert.AreEqual(0.684f, progression.Stats.SlowDescentGravityMultiplier, 0.0001f);
            Assert.AreEqual(0.665f, progression.Stats.SlowDescentTerminalMultiplier, 0.0001f);

            progression.SetLevel(SisyAbilityType.SlowDescent, 1);
            Assert.AreEqual(0.495f, progression.Stats.SlowDescentGravityMultiplier, 0.0001f);
            Assert.AreEqual(0.495f, progression.Stats.SlowDescentTerminalMultiplier, 0.0001f);

            progression.SetLevel(SisyAbilityType.SlowDescent, 2);
            Assert.AreEqual(0.34f, progression.Stats.SlowDescentGravityMultiplier, 0.0001f);
            Assert.AreEqual(0.34f, progression.Stats.SlowDescentTerminalMultiplier, 0.0001f);
        }

        [Test]
        public void EnhancedRadialSpecialFieldsShareOneConfigAcrossModes()
        {
            // This config is used by both Test and Challenge, not per-difficulty
            // versions of the special templates.
            Assert.AreEqual(3f, config.magnetSpecialMinRadius, 0.0001f);
            Assert.AreEqual(8f, config.magnetSpecialRadius, 0.0001f);
            Assert.AreEqual(22f, config.magnetSpecialAcceleration, 0.0001f);
            Assert.AreEqual(1.3f,
                config.magnetSpecialPulseIntervalSeconds, 0.0001f);
            Assert.AreEqual(7, config.radialSpecialMaxPulses);
            Assert.AreEqual(0.75f,
                config.magnetSpecialPlayerForceMultiplier, 0.0001f);
            Assert.AreEqual(3f, config.repulsorSpecialMinRadius, 0.0001f);
            Assert.AreEqual(8f, config.repulsorSpecialRadius, 0.0001f);
            Assert.AreEqual(9.625f, config.repulsorSpecialImpulse, 0.0001f);
            Assert.AreEqual(8.75f * 1.1f,
                config.repulsorSpecialImpulse, 0.0001f);
            Assert.AreEqual(7.7f,
                config.repulsorSpecialImpulse *
                config.repulsorSpecialPlayerImpulseMultiplier, 0.0001f);
            Assert.AreEqual(1.2f,
                config.repulsorSpecialPulseIntervalSeconds, 0.0001f);
            Assert.AreEqual(0.8f,
                config.repulsorSpecialPlayerImpulseMultiplier, 0.0001f);
            Assert.AreEqual(1.386f, config.repulsorSpecialPinnedPushSpeed,
                0.0001f);
            Assert.AreEqual(1.26f * 1.1f,
                config.repulsorSpecialPinnedPushSpeed, 0.0001f);

            GameObject host = new GameObject("Radial field factory test");
            try
            {
                FallingPiece magnet =
                    SisySpecialPieceFactory.CreateMagnetAnchorTemplate(
                        host.transform, config);
                FallingPiece repulsor =
                    SisySpecialPieceFactory.CreateRepulsorAnchorTemplate(
                        host.transform, config);

                var attraction = magnet.GetComponent<SisyMagnetAnchorFeature>();
                var knockback = repulsor.GetComponent<SisyRepulsorAnchorFeature>();
                Assert.AreEqual(config.magnetSpecialMinRadius,
                    attraction.minRadius, 0.0001f);
                Assert.AreEqual(config.magnetSpecialRadius,
                    attraction.maxRadius, 0.0001f);
                Assert.AreEqual(config.magnetSpecialRadius,
                    attraction.radius, 0.0001f);
                Assert.AreEqual(config.magnetSpecialAcceleration,
                    attraction.acceleration, 0.0001f);
                Assert.AreEqual(config.magnetSpecialPulseIntervalSeconds,
                    attraction.pulseIntervalSeconds, 0.0001f);
                Assert.AreEqual(config.radialSpecialMaxPulses,
                    attraction.maxPulses);
                Assert.AreEqual(config.magnetSpecialPlayerForceMultiplier,
                    attraction.playerForceMultiplier, 0.0001f);
                Assert.AreEqual(config.repulsorSpecialMinRadius,
                    knockback.minRadius, 0.0001f);
                Assert.AreEqual(config.repulsorSpecialRadius,
                    knockback.maxRadius, 0.0001f);
                Assert.AreEqual(config.repulsorSpecialRadius,
                    knockback.radius, 0.0001f);
                Assert.AreEqual(config.repulsorSpecialImpulse,
                    knockback.impulse, 0.0001f);
                Assert.AreEqual(config.repulsorSpecialPulseIntervalSeconds,
                    knockback.pulseIntervalSeconds, 0.0001f);
                Assert.AreEqual(config.radialSpecialMaxPulses,
                    knockback.maxPulses);
                Assert.AreEqual(config.repulsorSpecialPlayerImpulseMultiplier,
                    knockback.playerImpulseMultiplier, 0.0001f);
                Assert.AreEqual(config.repulsorSpecialPinnedPushSpeed,
                    knockback.pinnedPushSpeed, 0.0001f);

                // The outer edge remains noticeably responsive.
                Assert.AreEqual(0.45f,
                    SisyMagnetAnchorFeature.Attenuation(8f, 8f),
                    0.0001f);
                Assert.AreEqual(0.5f,
                    SisyRepulsorAnchorFeature.Attenuation(8f, 8f),
                    0.0001f);
                Assert.AreEqual(1f,
                    SisyMagnetAnchorFeature.Attenuation(0f, 8f),
                    0.0001f);
                Assert.AreEqual(1f,
                    SisyRepulsorAnchorFeature.Attenuation(0f, 8f),
                    0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test] public void ChallengeCDeleteAbilityReducesBothCooldownsByRequiredTiers()
        {
            Assert.AreEqual(0.5f, config.challengeNormalBreakCooldownSeconds, 0.0001f);
            Assert.AreEqual(3f, config.challengeEffectBreakCooldownSeconds, 0.0001f);

            Assert.AreEqual(1f, progression.Stats.BreakCooldownMultiplier, 0.0001f);
            Assert.AreEqual(0, progression.Levels.breakCooldown);

            var upgrade = new SisyGameplayEffect {
                ability = SisyAbilityType.BreakCooldown, value = 1
            };
            Assert.IsTrue(progression.Apply(upgrade).Changed);
            Assert.AreEqual(1, progression.Levels.breakCooldown);
            Assert.AreEqual(0.7f, progression.Stats.BreakCooldownMultiplier, 0.0001f);
            Assert.AreEqual(0.35f,
                config.challengeNormalBreakCooldownSeconds *
                progression.Stats.BreakCooldownMultiplier, 0.0001f);
            Assert.AreEqual(2.1f,
                config.challengeEffectBreakCooldownSeconds *
                progression.Stats.BreakCooldownMultiplier, 0.0001f);

            Assert.IsTrue(progression.Apply(upgrade).Changed);
            Assert.AreEqual(2, progression.Levels.breakCooldown);
            Assert.AreEqual(0.3f, progression.Stats.BreakCooldownMultiplier, 0.0001f);
            Assert.AreEqual(0.15f,
                config.challengeNormalBreakCooldownSeconds *
                progression.Stats.BreakCooldownMultiplier, 0.0001f);
            Assert.AreEqual(0.9f,
                config.challengeEffectBreakCooldownSeconds *
                progression.Stats.BreakCooldownMultiplier, 0.0001f);
            Assert.IsFalse(progression.Apply(upgrade).Changed);
        }

        [TestCase(SisyPieceRole.Normal, 1f, 0.50f)]
        [TestCase(SisyPieceRole.Functional, 1f, 3f)]
        [TestCase(SisyPieceRole.Special, 1f, 3f)]
        [TestCase(SisyPieceRole.Normal, 0.7f, 0.35f)]
        [TestCase(SisyPieceRole.Functional, 0.7f, 2.10f)]
        [TestCase(SisyPieceRole.Special, 0.7f, 2.10f)]
        [TestCase(SisyPieceRole.Normal, 0.3f, 0.15f)]
        [TestCase(SisyPieceRole.Functional, 0.3f, 0.90f)]
        [TestCase(SisyPieceRole.Special, 0.3f, 0.90f)]
        public void DeletionCooldownUsesRoleAndAbilityMultiplier(
            SisyPieceRole role, float multiplier, float expected)
        {
            Assert.AreEqual(expected,
                SisySpawner.CalculateBreakCooldownSeconds(
                    config, role, multiplier), 0.0001f);
        }

        [Test] public void OldDebugPresetLeavesChallengeOnlyAbilityUntouched()
        {
            progression.SetLevel(SisyAbilityType.BreakCooldown, 1);
            progression.SetDebugTier(2);
            Assert.AreEqual(1, progression.Levels.breakCooldown);
            Assert.AreEqual(0.7f, progression.Stats.BreakCooldownMultiplier, 0.0001f);
        }

        [Test] public void NpcAbilityDescriptionsStayReadableAndButtonsStayUniform()
        {
            foreach (SisyAbilityType ability in System.Enum.GetValues(
                typeof(SisyAbilityType)))
            {
                string explanation = SisyOfferPresentation.Description(ability);
                Assert.IsFalse(string.IsNullOrEmpty(explanation),
                    "Every ability must have a short explanation: " + ability);
                Assert.AreEqual(
                    SisyOfferPresentation.AbilityLabel(ability) + "  +1",
                    SisyOfferPresentation.Label(new SisyGameplayEffect
                    {
                        ability = ability, value = 1
                    }),
                    "The C upgrade should not be the only one with a custom button label.");
            }

            Assert.That(
                SisyOfferPresentation.Description(SisyAbilityType.BreakCooldown),
                Does.Contain("C"));
            Assert.AreEqual("C COOLDOWN  +1",
                SisyOfferPresentation.Label(new SisyGameplayEffect
                {
                    ability = SisyAbilityType.BreakCooldown
                }));
        }

        [Test] public void OfferLabelsReflectOperationAndAmount()
        {
            Assert.AreEqual("JUMP POWER  +2", SisyOfferPresentation.Label(new SisyGameplayEffect {
                ability = SisyAbilityType.JumpPower, value = 2 }));
            Assert.AreEqual("JUMP POWER  SET L3", SisyOfferPresentation.Label(new SisyGameplayEffect {
                ability = SisyAbilityType.JumpPower, operation = SisyGameplayEffectOperation.SetAbilityLevel, value = 2 }));
        }

        [Test] public void RestLifecyclePreservesLandingDepartureAndRetirementOrder()
        {
            var rest = new SisyRestLifecycle();
            Assert.IsFalse(rest.Depart());
            Assert.IsFalse(rest.BeginRetirement(15f));
            Assert.IsTrue(rest.Land());
            Assert.IsFalse(rest.Land());
            Assert.IsTrue(rest.IsResting);
            Assert.IsTrue(rest.Depart());
            Assert.IsFalse(rest.Depart());
            Assert.IsTrue(rest.IsResting);
            Assert.IsTrue(rest.BeginRetirement(15f));
            Assert.IsFalse(rest.IsResting);
            Assert.IsFalse(rest.Tick(0f));
            Assert.AreEqual(15f, rest.SecondsRemaining);
            Assert.IsFalse(rest.Tick(14f));
            Assert.IsTrue(rest.Tick(1f));
            Assert.AreEqual(SisyRestPhase.Retired, rest.Phase);
            Assert.IsFalse(rest.Tick(1f));
            Assert.IsFalse(rest.Land());
        }

        [Test] public void SharedNpcAssetContainsAllSixAbilityOffers()
        {
            var npc = Resources.Load<SisyNpcDefinition>("Npc/RestWanderer");
            Assert.IsNotNull(npc);
            Assert.AreEqual(6, npc.offers.Length);
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual((SisyAbilityType)i, npc.offers[i].ability);
                Assert.AreEqual(1, npc.offers[i].value);
                Assert.AreEqual(SisyGameplayEffectOperation.UpgradeAbility, npc.offers[i].operation);
            }
        }
    }
}
