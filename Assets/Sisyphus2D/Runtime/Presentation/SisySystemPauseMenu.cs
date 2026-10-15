using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sisyphus2D
{
    // A genuine system-level pause UI, independent of the gameplay HUD/NPCs.
    // The system Paused state is the only place where secret phrases work.
    public sealed class SisySystemPauseMenu : MonoBehaviour
    {
        public SisyGameSession session;

        private GUIStyle titleStyle;
        private GUIStyle headingStyle;
        private GUIStyle descriptionStyle;
        private GUIStyle buttonStyle;

        void OnGUI()
        {
            if (session == null || session.State != SisyRoundState.Paused)
                return;

            EnsureStyles();
            SisyLocalization.SyncGuiStyles(
                titleStyle, headingStyle, descriptionStyle, buttonStyle);
            bool squareText = SisyLocalization.Language ==
                SisyLanguage.TraditionalChinese;
            descriptionStyle.fontStyle =
                squareText ? FontStyle.Bold : FontStyle.Normal;
            buttonStyle.fontStyle =
                squareText ? FontStyle.Bold : FontStyle.Normal;

            Color previousColor = GUI.color;
            GUI.color = new Color(0.025f, 0.065f, 0.10f, 0.80f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                Texture2D.whiteTexture);
            GUI.color = previousColor;

            if (SisySettingsMenu.IsOpen)
            {
                SisySettingsMenu.Draw();
                return;
            }

            if (session.PendingCheatUpgrades > 0)
                DrawUpgradeChoice();
            else
                DrawPauseControls();
        }

        private void DrawPauseControls()
        {
            float width = Mathf.Min(Screen.width - 30f, 445f);
            const float height = 420f;
            Rect panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f, width, height);

            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 16f,
                width - 32f, 46f), SisyLocalization.Text("paused"), titleStyle);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 65f,
                width - 32f, 25f),
                SisyLocalization.Text("pause_info"), headingStyle);

            if (GUI.Button(new Rect(panel.x + 28f, panel.y + 108f,
                width - 56f, 42f), SisyLocalization.Text("resume"), buttonStyle))
                session.TogglePause();

            if (GUI.Button(new Rect(panel.x + 28f, panel.y + 159f,
                width - 56f, 37f), SisyLocalization.Text("restart"), buttonStyle))
                session.Restart();

            if (GUI.Button(new Rect(panel.x + 28f, panel.y + 205f,
                width - 56f, 37f), SisyLocalization.Text("mode_select"), buttonStyle))
                session.Restart();

            if (GUI.Button(new Rect(panel.x + 28f, panel.y + 250f,
                width - 56f, 37f), SisyLocalization.Text("settings"), buttonStyle))
                SisySettingsMenu.Open();

            if (session.IsEnteringCheat)
            {
                GUI.Label(new Rect(panel.x + 16f, panel.y + 304f,
                    width - 32f, 27f),
                    SisyLocalization.Format("secret_input",
                        session.input.CheatTypedLength,
                        SisyCheatPhraseMatcher.Phrase.Length), headingStyle);
                GUI.Label(new Rect(panel.x + 16f, panel.y + 338f,
                    width - 32f, 42f),
                    SisyLocalization.Text("secret_typing"),
                    descriptionStyle);
            }
            else
            {
                GUI.Label(new Rect(panel.x + 16f, panel.y + 310f,
                    width - 32f, 55f),
                    SisyLocalization.Text("secret_idle"),
                    descriptionStyle);
            }
        }

        private void DrawUpgradeChoice()
        {
            int count = session.IsChallenge ? 7 : 6;
            float width = Mathf.Min(Screen.width - 30f, 535f);
            float height = 151f + count * 35f;
            Rect panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f, width, height);

            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 10f,
                width - 28f, 36f),
                SisyLocalization.Text("secret_upgrade"), headingStyle);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 48f,
                width - 28f, 26f),
                SisyLocalization.Format("secret_credits",
                    session.PendingCheatUpgrades), descriptionStyle);

            float y = panel.y + 79f;
            for (int i = 0; i < count; i++)
            {
                SisyAbilityType ability = (SisyAbilityType)i;
                bool enabled = session.AbilityLevels.Get(ability) < 2;
                bool previousEnabled = GUI.enabled;
                GUI.enabled = enabled;

                GUIContent offer = new GUIContent(
                    SisyOfferPresentation.Label(new SisyGameplayEffect
                    {
                        ability = ability, value = 1
                    }),
                    SisyOfferPresentation.Description(ability));

                if (GUI.Button(new Rect(panel.x + 25f, y,
                    width - 50f, 29f), offer, buttonStyle))
                {
                    SisyGameplayEffectResult result;
                    session.TrySpendCheatUpgrade(ability, out result);
                }

                GUI.enabled = previousEnabled;
                y += 35f;
            }

            GUI.Label(new Rect(panel.x + 16f, y + 2f,
                width - 32f, 21f),
                string.IsNullOrEmpty(GUI.tooltip)
                    ? SisyLocalization.Text("max_level")
                    : GUI.tooltip, descriptionStyle);

            if (GUI.Button(new Rect(panel.x + 25f, y + 29f,
                (width - 58f) * 0.64f, 29f),
                SisyLocalization.Text("discard"), buttonStyle))
                session.DiscardCheatUpgrade();

            if (GUI.Button(new Rect(panel.x + 33f + (width - 58f) * 0.64f,
                y + 29f, (width - 58f) * 0.36f, 29f),
                SisyLocalization.Text("settings"), buttonStyle))
                SisySettingsMenu.Open();
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            headingStyle = new GUIStyle(titleStyle)
            {
                fontSize = 18
            };
            descriptionStyle = new GUIStyle(titleStyle)
            {
                fontSize = 13,
                fontStyle = FontStyle.Normal,
                wordWrap = true
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15
            };
        }
    }

    // Run-time compatibility with already generated worlds. The pause menu
    // is not parented to a station, player, or HUD and needs no scene rebuild.
    public static class SisySystemPauseMenuBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureInScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureInScene(scene);
        }

        private static void EnsureInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return;

            SisySystemPauseMenu existing =
                Object.FindFirstObjectByType<SisySystemPauseMenu>();
            if (existing != null) return;

            SisyGameSession session =
                Object.FindFirstObjectByType<SisyGameSession>();
            if (session == null) return;

            GameObject go = new GameObject("SYSTEM / Pause Menu");
            SisySystemPauseMenu menu = go.AddComponent<SisySystemPauseMenu>();
            menu.session = session;
        }
    }
}
