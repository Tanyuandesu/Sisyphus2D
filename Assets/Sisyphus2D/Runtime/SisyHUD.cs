using UnityEngine;

namespace Sisyphus2D
{
    // Disposable test-only UI. Gameplay depends only on Session/Config, never on the HUD.
    public sealed class SisyHUD : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;
        public SisySpawner spawner;

        private GUIStyle labelStyle;
        private GUIStyle titleStyle;
        private GUIStyle bigStyle;
        private GUIStyle smallStyle;
        private GUIStyle centerStyle;

        void OnGUI()
        {
            if (session == null || session.config == null || player == null || spawner == null) return;
            CreateStyles();
            float width = Mathf.Min(Screen.width - 24f, 380f);
            GUI.Box(new Rect(12f, 12f, width, 276f), GUIContent.none);
            GUI.Label(new Rect(24f, 20f, width - 24f, 28f), "SISYPHUS 2D    /    100m", titleStyle);
            GUI.Label(new Rect(24f, 52f, width - 24f, 25f),
                string.Format("HEIGHT  {0:0.0}/{1:0} m      BEST  {2:0.0} m",
                    player.BestHeight / session.config.unitsPerMeter,
                    session.config.goalMeters, player.BestHeight / session.config.unitsPerMeter), labelStyle);
            GUI.Label(new Rect(24f, 78f, width - 24f, 25f),
                string.Format("KEPT  {0}/{1}    TOTAL  {2}    FALLING  {3}/{4}",
                    spawner.PinnedCount, session.MaxPinned, spawner.TotalPinned,
                    spawner.FallingCount, session.config.maxFalling), labelStyle);
            GUI.Label(new Rect(24f, 105f, width - 24f, 24f),
                string.Format("{0}    RAIN {1}    TIME {2:0.0}s",
                    session.IsHard ? "HARD" : "EASY", session.RainEnabled ? "ON" : "OFF", session.ElapsedSeconds), labelStyle);
            GUI.Label(new Rect(24f, 132f, width - 28f, 23f),
                string.Format("S: FAST FALL    Gravity {0:0.0}x    {1}",
                    session.FastFallMultiplier, player.Grounded ? "GROUND" : player.VerticalSpeed < 0f ? "FALLING" : "RISING"), labelStyle);
            float selected = GUI.HorizontalSlider(new Rect(29f, 169f, width - 48f, 20f),
                session.FastFallMultiplier, 1f, 6f);
            if (Mathf.Abs(selected - session.FastFallMultiplier) > 0.01f)
                session.SetFastFallMultiplier(Mathf.Round(selected * 4f) / 4f);
            GUI.Label(new Rect(24f, 190f, width - 24f, 20f), "1x                                      6x", smallStyle);

            GUI.Label(new Rect(24f, 211f, width - 28f, 23f),
                string.Format("JUMP SLOPE    <= {0:0} deg    0=FLAT / 89=STEEP", session.MaxJumpableSlopeAngle), labelStyle);
            float slope = GUI.HorizontalSlider(new Rect(29f, 242f, width - 48f, 20f),
                session.MaxJumpableSlopeAngle, 0f, 89f);
            if (Mathf.Abs(slope - session.MaxJumpableSlopeAngle) > 0.25f)
                session.SetMaxJumpableSlopeAngle(Mathf.Round(slope));
            GUI.Label(new Rect(24f, 261f, width - 24f, 20f), "0 deg                                   89 deg", smallStyle);

            float stripW = Mathf.Min(Screen.width - 24f, 760f);
            GUI.Box(new Rect(12f, Screen.height - 47f, stripW, 35f), GUIContent.none);
            GUI.Label(new Rect(22f, Screen.height - 42f, stripW - 22f, 26f),
                "A/D MOVE   SPACE JUMP   S FAST FALL   C BREAK   1/2 MODE   B RAIN   N +3   P PAUSE   R RESTART", smallStyle);

            if (session.State == SisyRoundState.Won || session.State == SisyRoundState.Paused)
            {
                float panelW = Mathf.Min(Screen.width - 30f, 440f);
                Rect rect = new Rect((Screen.width - panelW) * 0.5f, (Screen.height - 210f) * 0.5f, panelW, 210f);
                GUI.Box(rect, GUIContent.none);
                string heading = session.State == SisyRoundState.Won ? "100m  COMPLETE!" : "PAUSED";
                GUI.Label(new Rect(rect.x + 15f, rect.y + 20f, panelW - 30f, 60f), heading, bigStyle);
                GUI.Label(new Rect(rect.x + 15f, rect.y + 88f, panelW - 30f, 33f),
                    session.State == SisyRoundState.Won
                        ? string.Format("Time: {0:0.0}s    Pinned: {1}", session.FinishSeconds, spawner.TotalPinned)
                        : "Press P to resume", centerStyle);
                if (session.State == SisyRoundState.Paused)
                {
                    if (GUI.Button(new Rect(rect.x + 24f, rect.y + 151f, panelW * 0.44f, 36f), "RESUME")) session.TogglePause();
                    if (GUI.Button(new Rect(rect.x + panelW * 0.55f, rect.y + 151f, panelW * 0.39f, 36f), "RESTART")) session.Restart();
                }
                else if (GUI.Button(new Rect(rect.x + panelW * 0.25f, rect.y + 151f, panelW * 0.5f, 36f), "PLAY AGAIN  /  R"))
                    session.Restart();
            }
        }

        private void CreateStyles()
        {
            if (labelStyle != null) return;
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, normal = { textColor = new Color(0.84f, 0.94f, 0.92f) } };
            titleStyle = new GUIStyle(labelStyle) { fontSize = 19, fontStyle = FontStyle.Bold };
            bigStyle = new GUIStyle(titleStyle) { fontSize = 32, alignment = TextAnchor.MiddleCenter };
            smallStyle = new GUIStyle(labelStyle) { fontSize = 11 };
            centerStyle = new GUIStyle(labelStyle) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
        }
    }
}
