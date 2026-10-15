using UnityEngine;

namespace Sisyphus2D
{
    // A settings panel shared by title screen and system pause.
    // It renders in unscaled OnGUI, so it also works at Time.timeScale = 0.
    public static class SisySettingsMenu
    {
        public static bool IsOpen { get; private set; }

        public static void Open() { IsOpen = true; }
        public static void Close() { IsOpen = false; }

        public static void Draw()
        {
            if (!IsOpen) return;
            SisyLocalization.SyncGuiStyles();

            float width = Mathf.Min(Screen.width - 30f, 510f);
            const float height = 414f;
            Rect panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width, height);

            GUI.Box(panel, GUIContent.none);

            GUIStyle title = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            GUIStyle description = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                wordWrap = true
            };
            GUIStyle button = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            SisyLocalization.SyncGuiStyles(title, description, button);
            // Draw all three native language names with CJK glyph support
            // even when the currently selected language is English.
            Font pickerFont = SisyLocalization.LanguagePickerFont;
            if (pickerFont != null)
            {
                title.font = pickerFont;
                description.font = pickerFont;
                button.font = pickerFont;
                GUI.skin.label.font = pickerFont;
                GUI.skin.button.font = pickerFont;
            }
            if (SisyLocalization.Language == SisyLanguage.TraditionalChinese)
            {
                title.fontStyle = FontStyle.Bold;
                description.fontStyle = FontStyle.Bold;
                button.fontStyle = FontStyle.Bold;
            }

            GUI.Label(new Rect(panel.x + 20f, panel.y + 18f,
                width - 40f, 45f), SisyLocalization.Text("settings_title"), title);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 68f,
                width - 36f, 36f), SisyLocalization.Text("settings_help"), description);

            string[] choices = pickerFont != null
                ? new[] { "English", "日本語", "繁體中文（方塊字）" }
                : new[] { "English", "Japanese", "Traditional Chinese (Block)" };
            for (int i = 0; i < choices.Length; i++)
            {
                bool selected = (int)SisyLocalization.Language == i;
                Color before = GUI.backgroundColor;
                if (selected)
                    GUI.backgroundColor = new Color(0.45f, 0.88f, 0.74f);
                if (GUI.Button(new Rect(panel.x + 35f,
                    panel.y + 112f + i * 45f, width - 70f, 38f),
                    (selected ? "[x]  " : "[ ]  ") + choices[i], button))
                    SisyLocalization.SetLanguage((SisyLanguage)i);
                GUI.backgroundColor = before;
            }

            GUI.Label(new Rect(panel.x + 20f, panel.y + 255f,
                width - 40f, 40f),
                SisyLocalization.IsLanguageFontAvailable
                    ? SisyLocalization.Text("settings_fonts")
                    : "No usable CJK font. English is shown until a compatible font is installed.",
                description);
            GUI.Label(new Rect(panel.x + 20f, panel.y + 304f,
                width - 40f, 23f),
                SisyLocalization.Text("settings_saved"), description);

            if (GUI.Button(new Rect(panel.x + 35f, panel.y + 352f,
                width - 70f, 40f), SisyLocalization.Text("back"), button))
                Close();
        }
    }
}
