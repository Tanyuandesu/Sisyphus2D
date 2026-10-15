using UnityEngine;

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

        private GUIStyle labelStyle;
        private GUIStyle titleStyle;
        private GUIStyle bigStyle;
        private GUIStyle smallStyle;
        private GUIStyle centerStyle;

        void OnGUI()
        {
            if (session == null || session.config == null || player == null || spawner == null) return;

            CreateStyles();

            if (session.State == SisyRoundState.ChoosingMode)
            {
                DrawModeSelection();
                return;
            }

            // Secret rewards are modal, independent from proximity to any NPC.
            if (session.PendingCheatUpgrades > 0)
            {
                DrawCheatUpgradeMenu();
                return;
            }

            if (session.IsEnteringCheat)
            {
                DrawCheatEntryHint();
                return;
            }

            ResolveRestStationReference();
            ResolveNpcReference();

            if (session.IsChallenge)
                DrawChallengeHUD();
            else
            {
            float width = Mathf.Min(Screen.width - 24f, 430f);
            GUI.Box(new Rect(12f, 12f, width,
                session.IsChallenge ? 350f : 315f), GUIContent.none);

            GUI.Label(new Rect(24f, 20f, width - 24f, 28f),
                session.IsChallenge
                    ? "SISYPHUS 2D    /    HARD 300m"
                    : "SISYPHUS 2D    /    ABILITY TEST", titleStyle);

            GUI.Label(new Rect(24f, 50f, width - 24f, 25f),
                string.Format("HEIGHT  {0:0.0} m      BEST  {1:0.0} m",
                    player.transform.position.y / session.config.unitsPerMeter,
                    player.BestHeight / session.config.unitsPerMeter), labelStyle);

            GUI.Label(new Rect(24f, 75f, width - 24f, 25f),
                string.Format("KEPT  {0}/{1}    TOTAL  {2}    FALLING  {3}/{4}",
                    spawner.PinnedCount, session.MaxPinned, spawner.TotalPinned,
                    spawner.FallingCount, session.config.maxFalling), labelStyle);

            GUI.Label(new Rect(24f, 100f, width - 24f, 24f),
                string.Format("{0}    {1}    TIME {2:0.0}s",
                    session.IsHard ? "HARD" : "EASY",
                    session.IsResting
                        ? (session.RainEnabled ? "REST / RAIN ON" : "REST / RAIN OFF")
                        : session.RainEnabled ? "RAIN ON" : "RAIN OFF",
                    session.ElapsedSeconds), labelStyle);

            ISisyAbilityLevels levels = session.AbilityLevels;
            SisyPlayerRuntimeStats stats = session.PlayerStats;

            GUI.Label(new Rect(24f, 132f, width - 24f, 23f),
                string.Format("SLOPE GRIP   L{0}   {1:0} deg",
                    levels.slopeGrip + 1, stats.MaxJumpableSlopeAngle), labelStyle);

            GUI.Label(new Rect(24f, 155f, width - 24f, 23f),
                string.Format("JUMP POWER   L{0}   speed {1:0.00}",
                    levels.jumpPower + 1, stats.JumpSpeed), labelStyle);

            GUI.Label(new Rect(24f, 178f, width - 24f, 23f),
                string.Format("AIR CONTROL  L{0}   {1:0}%",
                    levels.airControl + 1, stats.AirControlMultiplier * 100f), labelStyle);

            GUI.Label(new Rect(24f, 201f, width - 24f, 23f),
                string.Format("ANCHOR CAP.  L{0}   {1} pieces",
                    levels.anchorCapacity + 1, stats.MaxPinned), labelStyle);

            GUI.Label(new Rect(24f, 224f, width - 24f, 23f),
                string.Format("FAST FALL    L{0}   gravity {1:0.0}x / terminal {2:0.0}x",
                    levels.fastFall + 1,
                    stats.FastFallGravityMultiplier,
                    stats.FastFallTerminalMultiplier), labelStyle);

            GUI.Label(new Rect(24f, 247f, width - 24f, 23f),
                string.Format("SLOW DESCENT L{0}   gravity {1:0.00}x / terminal {2:0.00}x",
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
                        "BEST {0:0.0} / {1:0}m    EFFECT PIECES {2:0}%",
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
                    "DEBUG PRESETS:  F1 INITIAL   F2 UPGRADED   F3 FINAL",
                    smallStyle);
            }

            }

            float stripW = Mathf.Min(Screen.width - 24f, 900f);
            GUI.Box(new Rect(12f, Screen.height - 47f, stripW, 35f), GUIContent.none);
            GUI.Label(new Rect(22f, Screen.height - 42f, stripW - 22f, 26f),
                session.IsChallenge
                    ? "A/D MOVE   SPACE/W/UP JUMP + SLOW DESCENT   S/DOWN FAST FALL   C BREAK NEAREST   P PAUSE   R RESTART"
                    : "A/D MOVE   SPACE/W/UP JUMP + HOLD SLOW DESCENT   S/DOWN FAST FALL   SHIFT PASS PIECES   C BREAK   F1/F2/F3 ABILITY TEST   P PAUSE   R RESTART",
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
                    restStation != null
                        ? "REST STATION " + restStation.stationIndex.ToString("00")
                        : "REST STATION",
                    bigStyle);
                GUI.Label(new Rect(restRect.x + 12f, restRect.y + 48f, panelW - 24f, 24f),
                    session.RainEnabled
                        ? "Rain resumed. NPC upgrade remains available until +7m."
                        : "Piece spawning paused. Jump once to resume.",
                    centerStyle);
            }

            if (restStation != null && restStation.RetirementCountdownStarted)
            {
                float panelW = Mathf.Min(Screen.width - 30f, 420f);
                Rect retireRect = new Rect((Screen.width - panelW) * 0.5f, 122f, panelW, 64f);
                GUI.Box(retireRect, GUIContent.none);
                GUI.Label(new Rect(retireRect.x + 12f, retireRect.y + 8f, panelW - 24f, 24f),
                    "REST STATION RETIRING", titleStyle);
                GUI.Label(new Rect(retireRect.x + 12f, retireRect.y + 33f, panelW - 24f, 22f),
                    string.Format("Support disappears in {0:0.0}s", restStation.RetirementSecondsRemaining),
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
                        ? string.Format("{0} DISTANCE  {1:0.0} m", npc.DisplayName, distance)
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
                    npc.DisplayName.ToUpperInvariant(),
                    titleStyle);

                GUI.Label(
                    new Rect(npcRect.x + 12f, npcRect.y + 42f, panelW - 24f, 24f),
                    "Choose one ability upgrade.",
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
                        ? "C COOLDOWN: wait less between C-key block deletions."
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

            if (session.State == SisyRoundState.Paused)
            {
                float panelW = Mathf.Min(Screen.width - 30f, 440f);
                Rect rect = new Rect((Screen.width - panelW) * 0.5f,
                    (Screen.height - 258f) * 0.5f, panelW, 258f);

                GUI.Box(rect, GUIContent.none);
                GUI.Label(new Rect(rect.x + 15f, rect.y + 20f, panelW - 30f, 60f),
                    "PAUSED", bigStyle);
                GUI.Label(new Rect(rect.x + 15f, rect.y + 88f, panelW - 30f, 33f),
                    "Press P to resume", centerStyle);

                if (GUI.Button(new Rect(rect.x + 24f, rect.y + 151f, panelW * 0.44f, 36f), "RESUME"))
                    session.TogglePause();

                if (GUI.Button(new Rect(rect.x + panelW * 0.55f, rect.y + 151f, panelW * 0.39f, 36f), "RESTART"))
                    session.Restart();

                if (GUI.Button(new Rect(rect.x + 24f, rect.y + 201f, panelW - 48f, 35f),
                    "MODE SELECT"))
                    session.Restart();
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
                "HARD CHALLENGE  /  300m", titleStyle);
            GUI.Label(new Rect(24f, 56f, width - 24f, 27f),
                string.Format("HEIGHT  {0:0.0}m   /   BEST  {1:0.0}m",
                    current, best), labelStyle);
            GUI.Label(new Rect(24f, 87f, width - 24f, 25f),
                string.Format("TIME  {0:0.0}s    EFFECT PIECES  {1:0}%",
                    session.ElapsedSeconds, chance * 100f), labelStyle);
            GUI.Label(new Rect(24f, 116f, width - 24f, 25f),
                next >= goal
                    ? "NEXT TARGET  /  300m FINISH"
                    : string.Format("NEXT REST  /  {0:0}m  +1 ABILITY", next),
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
                string.Format("SUMMIT PROGRESS   {0:0}%", progress * 100f),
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
                    "ABILITY LEVELS", titleStyle);
                GUI.Label(new Rect(x + 12f, 51f, 240f, 22f),
                    string.Format("GRIP L{0}   JUMP L{1}   AIR L{2}",
                        lv.slopeGrip + 1, lv.jumpPower + 1,
                        lv.airControl + 1), labelStyle);
                GUI.Label(new Rect(x + 12f, 81f, 240f, 22f),
                    string.Format("KEPT L{0}   FALL L{1}   GLIDE L{2}",
                        lv.anchorCapacity + 1, lv.fastFall + 1,
                        lv.slowDescent + 1), labelStyle);
                GUI.Label(new Rect(x + 12f, 107f, 240f, 20f),
                    string.Format("ANCHORED {0}/{1}",
                        spawner.PinnedCount, session.MaxPinned), smallStyle);
                GUI.Label(new Rect(x + 12f, 132f, 240f, 20f),
                    string.Format("C COOLDOWN  L{0}",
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

        private void DrawOverheadBreakCooldown()
        {
            if (spawner == null || player == null || player.Hitbox == null ||
                spawner.BreakCooldownRemaining <= 0f)
                return;

            Camera camera = spawner.gameCamera != null
                ? spawner.gameCamera : Camera.main;
            if (camera == null)
                return;

            Vector3 anchor = new Vector3(
                player.Hitbox.bounds.center.x,
                player.Hitbox.bounds.max.y + 0.26f,
                player.Hitbox.bounds.center.z);
            Vector3 viewport = camera.WorldToViewportPoint(anchor);
            if (viewport.z <= 0f ||
                viewport.x < 0f || viewport.x > 1f ||
                viewport.y < 0f || viewport.y > 1f)
                return;

            Rect bar = GetOverheadCooldownBarRect(
                camera, player.Hitbox.bounds);

            Color previous = GUI.color;
            GUI.color = new Color(0.05f, 0.12f, 0.17f, 0.85f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);

            Rect filled = new Rect(bar.x + 1f, bar.y + 1f,
                (bar.width - 2f) * spawner.BreakCooldownProgress,
                bar.height - 2f);
            if (filled.width > 0f)
            {
                GUI.color = new Color(0.36f, 0.88f, 0.92f, 1f);
                GUI.DrawTexture(filled, Texture2D.whiteTexture);
            }

            GUI.color = previous;
        }

        private void DrawCheatEntryHint()
        {
            float width = Mathf.Min(Screen.width - 28f, 450f);
            Rect rect = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - 112f) * 0.5f, width, 112f);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 10f,
                    width - 24f, 30f),
                "SECRET PHRASE", titleStyle);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 44f,
                    width - 24f, 28f),
                string.Format("INPUT  {0}/{1}",
                    session.input.CheatTypedLength,
                    SisyCheatPhraseMatcher.Phrase.Length),
                centerStyle);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 78f,
                    width - 24f, 22f),
                "Finish the phrase, or press ESC to cancel.",
                smallStyle);
        }

        private void DrawCheatUpgradeMenu()
        {
            int count = session.IsChallenge ? 7 : 6;
            float width = Mathf.Min(Screen.width - 30f, 520f);
            float height = 150f + count * 34f;
            Rect panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width, height);

            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 12f,
                width - 24f, 33f), "SECRET ABILITY UPGRADE", titleStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 45f,
                width - 24f, 26f),
                string.Format("Choose +1 level  /  Credits remaining: {0}",
                    session.PendingCheatUpgrades), centerStyle);

            float y = panel.y + 78f;
            bool hasAvailableAbility = false;
            for (int i = 0; i < count; i++)
            {
                SisyAbilityType ability = (SisyAbilityType)i;
                bool available = session.AbilityLevels.Get(ability) < 2;
                if (available) hasAvailableAbility = true;
                bool previousEnabled = GUI.enabled;
                GUI.enabled = available;

                GUIContent content = new GUIContent(
                    SisyOfferPresentation.Label(new SisyGameplayEffect
                    {
                        ability = ability, value = 1
                    }), SisyOfferPresentation.Description(ability));

                if (GUI.Button(new Rect(panel.x + 24f, y,
                    width - 48f, 28f), content))
                {
                    SisyGameplayEffectResult result;
                    if (session.TrySpendCheatUpgrade(ability, out result))
                    {
                        npcMessage = string.Format("{0}: L{1} -> L{2}",
                            SisyOfferPresentation.AbilityLabel(result.ability),
                            result.previousLevel + 1, result.newLevel + 1);
                        npcMessageUntil = Time.unscaledTime + 2.5f;
                    }
                }

                GUI.enabled = previousEnabled;
                y += 34f;
            }

            GUI.Label(new Rect(panel.x + 16f, y + 4f, width - 32f, 24f),
                hasAvailableAbility
                    ? (string.IsNullOrEmpty(GUI.tooltip)
                        ? "Select an ability. Each completed phrase grants one upgrade."
                        : GUI.tooltip)
                    : "Every available ability is already at maximum.",
                smallStyle);
            if (GUI.Button(new Rect(panel.x + 24f, y + 33f,
                width - 48f, 25f), "DISCARD ONE UNUSED CREDIT"))
                session.DiscardCheatUpgrade();
        }

        private void DrawModeSelection()
        {
            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), GUIContent.none);

            float width = Mathf.Min(Screen.width - 28f, 540f);
            float height = 336f;
            Rect panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width, height);

            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 18f, width - 32f, 50f),
                "SISYPHUS 2D", bigStyle);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 72f, width - 32f, 28f),
                "CHOOSE YOUR CLIMB", centerStyle);

            if (GUI.Button(new Rect(panel.x + 30f, panel.y + 116f, width - 60f, 44f),
                "TEST MODE  /  ENDLESS"))
                session.StartMode(SisyGameMode.Test);

            GUI.Label(new Rect(panel.x + 25f, panel.y + 163f, width - 50f, 28f),
                "Original world, NPCs, probability curves and debug controls.",
                centerStyle);

            if (GUI.Button(new Rect(panel.x + 30f, panel.y + 216f, width - 60f, 44f),
                "HARD MODE  /  REACH 300m"))
                session.StartMode(SisyGameMode.Challenge);

            GUI.Label(new Rect(panel.x + 20f, panel.y + 263f, width - 40f, 51f),
                "30% to 95% effect-bearing pieces; 50m rest + upgrade intervals.\nNo testing shortcuts. Reach 300m to clear.",
                centerStyle);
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
                "300m  /  SUMMIT REACHED", bigStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 91f, width - 24f, 36f),
                string.Format("CLEAR TIME   {0:0.0}s", session.ElapsedSeconds),
                centerStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 131f, width - 24f, 28f),
                "HARD CHALLENGE COMPLETE", centerStyle);

            if (GUI.Button(new Rect(panel.x + 22f, panel.y + 180f, width - 44f, 39f),
                "RETURN TO MODE SELECT"))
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
                "{0}: L{1} -> L{2}",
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

            smallStyle = new GUIStyle(labelStyle) { fontSize = 11 };

            centerStyle = new GUIStyle(labelStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter
            };
        }
    }
}
