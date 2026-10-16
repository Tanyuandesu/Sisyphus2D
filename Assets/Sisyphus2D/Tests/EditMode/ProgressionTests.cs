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
            int[] widths = { 64,104,80,72,64,76,86,138,69,118,99,74,76,77,97 };
            int[] heights = { 64,48,64,72,64,46,33,24,69,29,33,74,76,77,56 };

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
                        piece.GetComponent<SpriteRenderer>().sprite.name);
                }
                finally { Object.DestroyImmediate(go); }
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
