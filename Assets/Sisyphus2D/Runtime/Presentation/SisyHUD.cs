using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Sisyphus2D
{
    // Disposable test-only UI. Gameplay depends only on Session/Config, never on the HUD.
    public sealed class SisyHUD : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;
        public SisySpawner spawner;
        public SisyRestStation restStation;
        public SisyNpc npc;

        private string npcMessage;
        private float npcMessageUntil;

        // Recording preference for the test-only status panel. It must not
        // disable this component, since it also renders NPC and title UI.
        private bool testStatusVisible = true;
        public bool TestStatusVisible { get { return testStatusVisible; } }

        public void ToggleTestStatus()
        {
            if (session == null || session.IsChallenge || !session.IsPlaying ||
                SisySettingsMenu.IsOpen) return;
            testStatusVisible = !testStatusVisible;
        }

        private void Update()
        {
            if (session == null || session.IsChallenge || !session.IsPlaying ||
                SisySettingsMenu.IsOpen) return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
                ToggleTestStatus();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F5))
                ToggleTestStatus();
#endif
        }

        // The application opens on its formal cover. Mode selection is a
        // separate second step, not the initial application screen.
        private bool showingTitle = true;
        public bool IsShowingTitle { get { return showingTitle; } }
        public void OpenModeSelection() { showingTitle = false; }
        public void ReturnToTitle() { showingTitle = true; }

        private GUIStyle labelStyle;
        private GUIStyle titleStyle;
        private GUIStyle bigStyle;
        private GUIStyle smallStyle;
        private GUIStyle centerStyle;

        // The tiny player-following C cooldown bar is render-only. Sampling
        // raw physics collider coordinates on every IMGUI pass causes 1px
        // vibration when the player's FixedUpdate and camera frame rates
        // differ. Cache a smooth screen-space anchor once per rendered frame.
        private bool overheadCooldownHasPosition;
        private Vector2 overheadCooldownPosition;
        private int overheadCooldownSampleFrame = -1;
        private Camera overheadCooldownCamera;
        private Vector2 overheadCooldownScreenSize;

        void OnGUI()
        {
            if (session == null || session.config == null || player == null || spawner == null) return;

            CreateStyles();
            SisyLocalization.SyncGuiStyles(labelStyle, titleStyle,
                bigStyle, smallStyle, centerStyle);
            bool squareText = SisyLocalization.Language ==
                SisyLanguage.TraditionalChinese;
            labelStyle.fontStyle = squareText ? FontStyle.Bold : FontStyle.Normal;
            smallStyle.fontStyle = squareText ? FontStyle.Bold : FontStyle.Normal;
            centerStyle.fontStyle = squareText ? FontStyle.Bold : FontStyle.Normal;

            if (session.State == SisyRoundState.ChoosingMode)
            {
                if (SisySettingsMenu.IsOpen)
                {
                    SisyTitleScreen.DrawBackground();
                    SisySettingsMenu.Draw();
                }
                else if (showingTitle)
                {
                    SisyTitleScreen.DrawTitle(
                        OpenModeSelection, SisySettingsMenu.Open);
                }
                else
                {
                    DrawModeSelection();
                    // Esc returns to the formal cover without starting
                    // any game mode. Back also has a visible button.
                    Event keyEvent = Event.current;
                    if (keyEvent != null &&
                        keyEvent.type == EventType.KeyDown &&
                        keyEvent.keyCode == KeyCode.Escape)
                    {
                        ReturnToTitle();
                        keyEvent.Use();
                    }
                }
                return;
            }

            // The system pause UI is a separate layer and continues to work
            // even when the gameplay HUD is absent or hidden.
            if (session.State == SisyRoundState.Paused)
                return;

            ResolveRestStationReference();
            ResolveNpcReference();

            if (session.IsChallenge)
                DrawChallengeHUD();
            else if (testStatusVisible)
            {
            float width = Mathf.Min(Screen.width - 24f, 430f);
            GUI.Box(new Rect(12f, 12f, width,
                session.IsChallenge ? 350f : 315f), GUIContent.none);

            GUI.Label(new Rect(24f, 20f, width - 24f, 28f),
                session.IsChallenge
                    ? SisyLocalization.Text("hard_title")
                    : SisyLocalization.Text("test_title"), titleStyle);

            GUI.Label(new Rect(24f, 50f, width - 24f, 25f),
                string.Format(SisyLocalization.Text("height_best"),
                    player.transform.position.y / session.config.unitsPerMeter,
                    player.BestHeight / session.config.unitsPerMeter), labelStyle);

            GUI.Label(new Rect(24f, 75f, width - 24f, 25f),
                string.Format(SisyLocalization.Text("kept_total"),
                    spawner.PinnedCount, session.MaxPinned, spawner.TotalPinned,
                    spawner.FallingCount, session.config.maxFalling), labelStyle);

            GUI.Label(new Rect(24f, 100f, width - 24f, 24f),
                string.Format(SisyLocalization.Text("status_time"),
                    session.IsHard ? SisyLocalization.Text("difficulty_hard") : SisyLocalization.Text("difficulty_easy"),
                    session.IsResting
                        ? (session.RainEnabled ? SisyLocalization.Text("rest_rain_on") : SisyLocalization.Text("rest_rain_off"))
                        : session.RainEnabled ? SisyLocalization.Text("rain_on") : SisyLocalization.Text("rain_off"),
                    session.ElapsedSeconds), labelStyle);

            ISisyAbilityLevels levels = session.AbilityLevels;
            SisyPlayerRuntimeStats stats = session.PlayerStats;

            GUI.Label(new Rect(24f, 132f, width - 24f, 23f),
                string.Format(SisyLocalization.Text("stat_grip"),
                    levels.slopeGrip + 1, stats.MaxJumpableSlopeAngle), labelStyle);

            GUI.Label(new Rect(24f, 155f, width - 24f, 23f),
                string.Format(SisyLocalization.Text("stat_jump"),
                    levels.jumpPower + 1, stats.JumpSpeed), labelStyle);

            GUI.Label(new Rect(24f, 178f, width - 24f, 23f),
                string.Format(SisyLocalization.Text("stat_air"),
                    levels.airControl + 1, stats.AirControlMultiplier * 100f), labelStyle);

            GUI.Label(new Rect(24f, 201f, width - 24f, 23f),
                string.Format(SisyLocalization.Text("stat_anchor"),
                    levels.anchorCapacity + 1, stats.MaxPinned), labelStyle);

            GUI.Label(new Rect(24f, 224f, width - 24f, 23f),
                string.Format(SisyLocalization.Text("stat_fast"),
                    levels.fastFall + 1,
                    stats.FastFallGravityMultiplier,
                    stats.FastFallTerminalMultiplier), labelStyle);

            GUI.Label(new Rect(24f, 247f, width - 24f, 23f),
                string.Format(SisyLocalization.Text("stat_slow"),
                    levels.slowDescent + 1,
                    stats.SlowDescentGravityMultiplier,
                    stats.SlowDescentTerminalMultiplier), labelStyle);

            if (session.IsChallenge)
            {
                float progress = Mathf.Clamp01(
                    player.BestHeight / Mathf.Max(
                        0.01f, session.config.challengeGoalMeters *
                        session.config.unitsPerMeter));
                float barWidth = Mathf.Max(0f, width - 32f);
                GUI.Box(new Rect(24f, 281f, barWidth, 17f), GUIContent.none);
                if (progress > 0f)
                {
                    Color previous = GUI.color;
                    GUI.color = new Color(0.36f, 0.84f, 0.67f);
                    GUI.DrawTexture(
                        new Rect(26f, 283f, (barWidth - 4f) * progress, 13f),
                        Texture2D.whiteTexture);
                    GUI.color = previous;
                }
                GUI.Label(new Rect(24f, 304f, width - 24f, 25f),
                    string.Format(
                        SisyLocalization.Text("stat_best_effect"),
                        player.BestHeight / session.config.unitsPerMeter,
                        session.GoalMeters,
                        SisyChallengeRules.EffectChance(
                            session.config,
                            player.transform.position.y /
                                session.config.unitsPerMeter) * 100f),
                    smallStyle);
            }
            else
            {
                GUI.Label(new Rect(24f, 281f, width - 24f, 22f),
                    SisyLocalization.Text("debug_presets"),
                    smallStyle);
            }

            }

            float stripW = Mathf.Min(Screen.width - 24f, 900f);
            GUI.Box(new Rect(12f, Screen.height - 47f, stripW, 35f), GUIContent.none);
            GUI.Label(new Rect(22f, Screen.height - 42f, stripW - 22f, 26f),
                session.IsChallenge
                    ? SisyLocalization.Text("controls_hard")
                    : SisyLocalization.Text("controls_test"),
                smallStyle);

            if (session.IsCompleted)
            {
                DrawChallengeVictory();
                return;
            }

            if (session.IsChallenge && session.IsPlaying)
                DrawOverheadBreakCooldown();

            if (session.IsResting)
            {
                float panelW = Mathf.Min(Screen.width - 30f, 480f);
                Rect restRect = new Rect((Screen.width - panelW) * 0.5f, 28f, panelW, 86f);
                GUI.Box(restRect, GUIContent.none);
                GUI.Label(new Rect(restRect.x + 12f, restRect.y + 8f, panelW - 24f, 32f),
                    SisyLocalization.Format("rest_station",
                        restStation != null
                            ? restStation.stationIndex.ToString("00") : "--"),
                    bigStyle);
                GUI.Label(new Rect(restRect.x + 12f, restRect.y + 48f, panelW - 24f, 24f),
                    session.RainEnabled
                        ? SisyLocalization.Text("rest_rain_message")
                        : SisyLocalization.Text("rest_still_message"),
                    centerStyle);
            }

            if (restStation != null && restStation.RetirementCountdownStarted)
            {
                float panelW = Mathf.Min(Screen.width - 30f, 420f);
                Rect retireRect = new Rect((Screen.width - panelW) * 0.5f, 122f, panelW, 64f);
                GUI.Box(retireRect, GUIContent.none);
                GUI.Label(new Rect(retireRect.x + 12f, retireRect.y + 8f, panelW - 24f, 24f),
                    SisyLocalization.Text("rest_retiring"), titleStyle);
                GUI.Label(new Rect(retireRect.x + 12f, retireRect.y + 33f, panelW - 24f, 22f),
                    string.Format(SisyLocalization.Text("rest_seconds"), restStation.RetirementSecondsRemaining),
                    centerStyle);
            }


            if (session.IsResting && npc != null && !npc.CanInteract)
            {
                float distance = Vector2.Distance(player.transform.position, npc.transform.position);
                float hintW = Mathf.Min(Screen.width - 30f, 340f);
                Rect hintRect = new Rect(
                    (Screen.width - hintW) * 0.5f,
                    Screen.height - 118f,
                    hintW,
                    38f);
                GUI.Box(hintRect, GUIContent.none);
                GUI.Label(
                    new Rect(hintRect.x + 10f, hintRect.y + 8f, hintW - 20f, 22f),
                    npc.UnavailableReason == SisyNpcOfferFailure.TooFar
                        ? string.Format(SisyLocalization.Text("npc_distance"), SisyLocalization.NpcName(npc.DisplayName), distance)
                        : SisyOfferPresentation.Failure(npc.UnavailableReason),
                    centerStyle);
            }

            if (npc != null && npc.CanInteract)
            {
                float panelW = Mathf.Min(Screen.width - 30f, 520f);
                int count = npc.Offers != null ? npc.Offers.Length : 0;
                float panelH = Mathf.Max(282f,
                    (session.IsChallenge ? 124f : 95f) + count * 32f);
                Rect npcRect = new Rect(
                    (Screen.width - panelW) * 0.5f,
                    Screen.height - panelH - 72f,
                    panelW,
                    panelH);

                GUI.Box(npcRect, GUIContent.none);
                GUI.Label(
                    new Rect(npcRect.x + 12f, npcRect.y + 10f, panelW - 24f, 30f),
                    SisyLocalization.NpcName(npc.DisplayName).ToUpperInvariant(),
                    titleStyle);

                GUI.Label(
                    new Rect(npcRect.x + 12f, npcRect.y + 42f, panelW - 24f, 24f),
                    SisyLocalization.Text("npc_choose"),
                    centerStyle);

                float buttonY = npcRect.y + 76f;

                for (int i = 0; i < count; i++)
                {
                    SisyGameplayEffect offer = npc.Offers[i];
                    if (offer == null) continue;

                    // Same concise +1 button format for every ability;
                    // show clear explanations in a dedicated line, not in
                    // one special-case button.
                    GUIContent offerContent = new GUIContent(
                        SisyOfferPresentation.Label(offer),
                        SisyOfferPresentation.Description(offer.ability));

                    if (GUI.Button(
                        new Rect(npcRect.x + 24f, buttonY, panelW - 48f, 28f),
                        offerContent))
                    {
                        ApplyNpcOffer(i);
                    }

                    buttonY += 32f;
                }

                if (session.IsChallenge)
                {
                    // Hover any entry for its explanation. This permanent
                    // fallback explains the only new ability even before hover.
                    string explanation = string.IsNullOrEmpty(GUI.tooltip)
                        ? SisyLocalization.Text("npc_cooldown_hint")
                        : GUI.tooltip;
                    GUI.Label(
                        new Rect(npcRect.x + 16f, buttonY + 4f,
                            panelW - 32f, 36f),
                        explanation, smallStyle);
                }
            }

            if (!string.IsNullOrEmpty(npcMessage) && Time.unscaledTime < npcMessageUntil)
            {
                float panelW = Mathf.Min(Screen.width - 30f, 420f);
                Rect messageRect = new Rect(
                    (Screen.width - panelW) * 0.5f,
                    Screen.height * 0.60f,
                    panelW,
                    54f);

                GUI.Box(messageRect, GUIContent.none);
                GUI.Label(
                    new Rect(messageRect.x + 12f, messageRect.y + 12f, panelW - 24f, 28f),
                    npcMessage,
                    centerStyle);
            }

        }

        private void DrawChallengeHUD()
        {
            float width = Mathf.Min(Screen.width - 24f, 415f);
            float units = Mathf.Max(0.01f, session.config.unitsPerMeter);
            float current = Mathf.Max(0f, player.transform.position.y / units);
            float best = player.BestHeight / units;
            float goal = session.GoalMeters;
            float step = Mathf.Max(1f, session.config.challengeRestEveryMeters);
            float next = Mathf.Min(goal, (Mathf.Floor(best / step) + 1f) * step);
            float chance = SisyChallengeRules.EffectChance(session.config, current);
            float progress = Mathf.Clamp01(best / Mathf.Max(1f, goal));

            GUI.Box(new Rect(12f, 12f, width, 219f), GUIContent.none);
            GUI.Label(new Rect(24f, 21f, width - 24f, 28f),
                SisyLocalization.Text("hard_title"), titleStyle);
            GUI.Label(new Rect(24f, 56f, width - 24f, 27f),
                string.Format(SisyLocalization.Text("challenge_height"),
                    current, best), labelStyle);
            GUI.Label(new Rect(24f, 87f, width - 24f, 25f),
                string.Format(SisyLocalization.Text("challenge_time"),
                    session.ElapsedSeconds, chance * 100f), labelStyle);
            GUI.Label(new Rect(24f, 116f, width - 24f, 25f),
                next >= goal
                    ? SisyLocalization.Text("next_finish")
                    : string.Format(SisyLocalization.Text("next_rest"), next),
                labelStyle);

            float barWidth = Mathf.Max(0f, width - 28f);
            GUI.Box(new Rect(24f, 154f, barWidth, 22f), GUIContent.none);
            if (progress > 0f)
            {
                Color previous = GUI.color;
                GUI.color = new Color(0.36f, 0.84f, 0.67f);
                GUI.DrawTexture(new Rect(27f, 157f,
                    (barWidth - 6f) * progress, 16f), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            GUI.Label(new Rect(24f, 183f, width - 24f, 25f),
                string.Format(SisyLocalization.Text("summit_progress"), progress * 100f),
                smallStyle);
            // The live C cooldown gauge now floats above the character's
            // head instead of consuming space in this fixed corner HUD.

            // Ability levels matter during the climb, but prototype physics
            // debug readouts do not belong in the hard-mode game HUD.
            if (Screen.width > 840f)
            {
                ISisyAbilityLevels lv = session.AbilityLevels;
                float x = Screen.width - 272f;
                GUI.Box(new Rect(x, 12f, 260f, 159f), GUIContent.none);
                GUI.Label(new Rect(x + 12f, 20f, 236f, 26f),
                    SisyLocalization.Text("ability_levels"), titleStyle);
                GUI.Label(new Rect(x + 12f, 51f, 240f, 22f),
                    string.Format(SisyLocalization.Text("lv_short1"),
                        lv.slopeGrip + 1, lv.jumpPower + 1,
                        lv.airControl + 1), labelStyle);
                GUI.Label(new Rect(x + 12f, 81f, 240f, 22f),
                    string.Format(SisyLocalization.Text("lv_short2"),
                        lv.anchorCapacity + 1, lv.fastFall + 1,
                        lv.slowDescent + 1), labelStyle);
                GUI.Label(new Rect(x + 12f, 107f, 240f, 20f),
                    string.Format(SisyLocalization.Text("anchored"),
                        spawner.PinnedCount, session.MaxPinned), smallStyle);
                GUI.Label(new Rect(x + 12f, 132f, 240f, 20f),
                    string.Format(SisyLocalization.Text("cooldown_level"),
                        lv.breakCooldown + 1), smallStyle);
            }
        }

        // Converts the player's collider top to GUI-space so the bar tracks
        // the actor regardless of height, camera movement or screen resolution.
        public static Rect GetOverheadCooldownBarRect(
            Camera camera, Bounds playerBounds)
        {
            if (camera == null)
                return new Rect(0f, 0f, 0f, 0f);

            Vector3 head = new Vector3(
                playerBounds.center.x, playerBounds.max.y + 0.26f,
                playerBounds.center.z);
            Vector3 screen = camera.WorldToScreenPoint(head);
            return new Rect(screen.x - 27f,
                Screen.height - screen.y - 4f, 54f, 8f);
        }

        // Decouple cosmetic motion from physics ticks. Subpixel changes are
        // ignored and exponential smoothing is frame-rate independent.
        // Large camera cuts / teleports snap immediately to the new location.
        public static Vector2 StabilizeOverheadCooldownPosition(
            Vector2 previous, Vector2 target, float unscaledDt)
        {
            Vector2 difference = target - previous;
            if (difference.sqrMagnitude >= 72f * 72f)
                return target;

            float blend = 1f - Mathf.Exp(
                -26f * Mathf.Max(0f, unscaledDt));
            Vector2 result = Vector2.Lerp(previous, target, blend);
            if (Mathf.Abs(difference.x) < 0.75f)
                result.x = previous.x;
            if (Mathf.Abs(difference.y) < 0.75f)
                result.y = previous.y;
            return result;
        }

        private void ResetOverheadCooldownTracking()
        {
            overheadCooldownHasPosition = false;
            overheadCooldownSampleFrame = -1;
            overheadCooldownCamera = null;
        }

        private void DrawOverheadBreakCooldown()
        {
            if (spawner == null || player == null || player.Hitbox == null ||
                spawner.BreakCooldownRemaining <= 0f)
            {
                ResetOverheadCooldownTracking();
                return;
            }

            Camera camera = spawner.gameCamera != null
                ? spawner.gameCamera : Camera.main;
            if (camera == null)
            {
                ResetOverheadCooldownTracking();
                return;
            }

            Vector3 anchor = new Vector3(
                player.Hitbox.bounds.center.x,
                player.Hitbox.bounds.max.y + 0.26f,
                player.Hitbox.bounds.center.z);
            Vector3 viewport = camera.WorldToViewportPoint(anchor);
            if (viewport.z <= 0f ||
                viewport.x < 0f || viewport.x > 1f ||
                viewport.y < 0f || viewport.y > 1f)
            {
                ResetOverheadCooldownTracking();
                return;
            }

            Rect targetBar = GetOverheadCooldownBarRect(
                camera, player.Hitbox.bounds);
            Vector2 targetPosition = new Vector2(
                targetBar.x, targetBar.y);
            Vector2 screenSize = new Vector2(
                Screen.width, Screen.height);

            if (!overheadCooldownHasPosition ||
                overheadCooldownCamera != camera ||
                overheadCooldownScreenSize != screenSize)
            {
                // A new cooldown, camera or screen resolution must never
                // animate in from the previous unrelated HUD position.
                overheadCooldownPosition = targetPosition;
                overheadCooldownHasPosition = true;
                overheadCooldownCamera = camera;
                overheadCooldownScreenSize = screenSize;
                overheadCooldownSampleFrame = Time.frameCount;
            }
            else if (overheadCooldownSampleFrame != Time.frameCount)
            {
                // OnGUI may run Layout + Repaint several times each frame.
                // Evolve the filter once; use the identical pixel geometry
                // for all GUI passes to eliminate intra-frame shimmer.
                overheadCooldownPosition =
                    StabilizeOverheadCooldownPosition(
                        overheadCooldownPosition, targetPosition,
                        Time.unscaledDeltaTime);
                overheadCooldownSampleFrame = Time.frameCount;
            }

            Rect bar = new Rect(
                Mathf.Round(overheadCooldownPosition.x),
                Mathf.Round(overheadCooldownPosition.y),
                targetBar.width, targetBar.height);

            Color previous = GUI.color;
            GUI.color = new Color(0.05f, 0.12f, 0.17f, 0.85f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);

            Rect filled = new Rect(bar.x + 1f, bar.y + 1f,
                Mathf.Round((bar.width - 2f) *
                    spawner.BreakCooldownProgress),
                bar.height - 2f);
            if (filled.width > 0f)
            {
                GUI.color = new Color(0.36f, 0.88f, 0.92f, 1f);
                GUI.DrawTexture(filled, Texture2D.whiteTexture);
            }

            GUI.color = previous;
        }

        private void DrawModeSelection()
        {
            SisyTitleScreen.DrawBackground();
            Color oldBackground = GUI.color;
            GUI.color = new Color(0.012f, 0.033f, 0.071f, 0.48f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                Texture2D.whiteTexture);
            GUI.color = oldBackground;

            float width = Mathf.Min(Screen.width - 28f, 540f);
            float height = 394f;
            Rect panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width, height);

            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 18f, width - 32f, 50f),
                "SISYPHUS 2D", bigStyle);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 72f, width - 32f, 28f),
                SisyLocalization.Text("menu_choose"), centerStyle);

            if (GUI.Button(new Rect(panel.x + 30f, panel.y + 116f, width - 60f, 44f),
                SisyLocalization.Text("menu_test")))
                session.StartMode(SisyGameMode.Test);

            GUI.Label(new Rect(panel.x + 25f, panel.y + 163f, width - 50f, 28f),
                SisyLocalization.Text("menu_test_desc"),
                centerStyle);

            if (GUI.Button(new Rect(panel.x + 30f, panel.y + 216f, width - 60f, 44f),
                SisyLocalization.Text("menu_hard")))
                session.StartMode(SisyGameMode.Challenge);

            GUI.Label(new Rect(panel.x + 20f, panel.y + 263f, width - 40f, 51f),
                SisyLocalization.Text("menu_hard_desc"),
                centerStyle);

            if (GUI.Button(new Rect(panel.x + 30f, panel.y + 334f,
                width - 60f, 42f), SisyLocalization.Text("back")))
                ReturnToTitle();
        }

        private void DrawChallengeVictory()
        {
            float width = Mathf.Min(Screen.width - 30f, 500f);
            float height = 242f;
            Rect panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width, height);

            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 24f, width - 24f, 54f),
                SisyLocalization.Text("victory_title"), bigStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 91f, width - 24f, 36f),
                string.Format(SisyLocalization.Text("clear_time"), session.ElapsedSeconds),
                centerStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 131f, width - 24f, 28f),
                SisyLocalization.Text("victory_complete"), centerStyle);

            if (GUI.Button(new Rect(panel.x + 22f, panel.y + 180f, width - 44f, 39f),
                SisyLocalization.Text("victory_return")))
                session.Restart();
        }

        private void ResolveRestStationReference()
        {
            SisyRestStation[] stations =
                FindObjectsByType<SisyRestStation>(FindObjectsSortMode.None);

            SisyRestStation active = null;
            SisyRestStation retiring = null;
            SisyRestStation nearest = null;
            float nearestDistance = float.PositiveInfinity;

            for (int i = 0; i < stations.Length; i++)
            {
                SisyRestStation candidate = stations[i];
                if (candidate == null) continue;

                if (candidate.IsActiveRest)
                {
                    active = candidate;
                    break;
                }

                if (retiring == null && candidate.RetirementCountdownStarted)
                    retiring = candidate;

                if (player != null)
                {
                    float distance = Mathf.Abs(
                        candidate.transform.position.y - player.transform.position.y);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearest = candidate;
                    }
                }
            }

            restStation = active ?? retiring ?? nearest ?? restStation;
        }

        private void ResolveNpcReference()
        {
            npc = SisyNpcInteraction.FindNearest(session, player, true)
                ?? SisyNpcInteraction.FindNearest(session, player, false);
        }

        private void ApplyNpcOffer(int index)
        {
            if (npc == null) return;

            SisyGameplayEffectResult result;
            SisyNpcOfferFailure failure;
            if (!npc.TryApplyOffer(index, out result, out failure))
            {
                npcMessage = SisyOfferPresentation.Failure(failure);
                npcMessageUntil = Time.unscaledTime + 2.5f;
                return;
            }

            npcMessage = string.Format(
                SisyLocalization.Text("npc_upgraded"),
                SisyOfferPresentation.AbilityLabel(result.ability),
                result.previousLevel + 1,
                result.newLevel + 1);

            npcMessageUntil = Time.unscaledTime + 2.5f;
        }

        private void CreateStyles()
        {
            if (labelStyle != null) return;

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.84f, 0.94f, 0.92f) }
            };

            titleStyle = new GUIStyle(labelStyle)
            {
                fontSize = 19,
                fontStyle = FontStyle.Bold
            };

            bigStyle = new GUIStyle(titleStyle)
            {
                fontSize = 28,
                alignment = TextAnchor.MiddleCenter
            };

            smallStyle = new GUIStyle(labelStyle) { fontSize = 11, wordWrap = true };

            centerStyle = new GUIStyle(labelStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
        }
    }
}
