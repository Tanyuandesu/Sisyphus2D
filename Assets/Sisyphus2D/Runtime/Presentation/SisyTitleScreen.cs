using UnityEngine;

namespace Sisyphus2D
{
    // Formal main/title artwork presentation. The existing SisyHUD is still
    // responsible for the next (mode-selection) step, gameplay, and victory.
    // Art lives at Resources/Title/OfficialCover.png and is never modified.
    public static class SisyTitleScreen
    {
        private static Texture2D cover;
        private static float nextCoverLookupAt;
        private static bool reportedMissingCover;

        public static bool HasCover
        {
            get
            {
                EnsureCover();
                return cover != null;
            }
        }

        private static void EnsureCover()
        {
            if (cover != null) return;

            // Allow a cover imported while the Editor is running to be found
            // without restarting Unity. Do not repeat disk/resource lookups
            // for every IMGUI Layout/Repaint event.
            if (Time.realtimeSinceStartup < nextCoverLookupAt)
                return;
            nextCoverLookupAt = Time.realtimeSinceStartup + 1f;

            // Unity projects may import this PNG as Texture2D or Sprite.
            cover = Resources.Load<Texture2D>("Title/OfficialCover");
            if (cover == null)
            {
                Sprite sprite = Resources.Load<Sprite>("Title/OfficialCover");
                if (sprite != null) cover = sprite.texture;
            }

            if (cover == null && !reportedMissingCover)
            {
                reportedMissingCover = true;
                Debug.LogWarning(
                    "[Sisyphus Title] Cover image not found. Copy the " +
                    "original PNG to Assets/Sisyphus2D/Resources/Title/" +
                    "OfficialCover.png and wait for Unity to import it. " +
                    "Pulling this branch downloads the UI code, not the " +
                    "separately provided binary artwork package.");
            }
        }

        public static void DrawBackground()
        {
            Rect full = new Rect(0f, 0f, Screen.width, Screen.height);
            EnsureCover();
            Color previous = GUI.color;
            if (cover != null)
            {
                GUI.color = Color.white;
                // Image is composed for 4:3; centered ScaleAndCrop retains
                // cover art without stretching on 16:9 and 16:10 displays.
                GUI.DrawTexture(full, cover, ScaleMode.ScaleAndCrop);
            }
            else
            {
                GUI.color = new Color(0.06f, 0.12f, 0.22f, 1f);
                GUI.DrawTexture(full, Texture2D.whiteTexture);
            }
            GUI.color = previous;
        }

        // Both buttons stay inside the rightmost 30% on desktop sizes,
        // leaving the bottom-left protagonist and cat completely unobscured.
        public static Rect ButtonRect(int screenWidth, int screenHeight, int index)
        {
            float w = Mathf.Max(240f, screenWidth);
            float h = Mathf.Max(320f, screenHeight);
            float scale = Mathf.Clamp(
                Mathf.Min(w / 1280f, h / 720f), 0.72f, 1.35f);
            float width = Mathf.Min(w * 0.255f, 314f * scale);
            float height = 54f * scale;
            float margin = Mathf.Max(20f * scale, w * 0.042f);
            float x = w - margin - width;
            float firstY = h * 0.655f;
            return new Rect(x, firstY + Mathf.Clamp(index, 0, 1) *
                (height + 15f * scale), width, height);
        }

        public static Rect TitleRect(int screenWidth, int screenHeight)
        {
            float w = Mathf.Max(240f, screenWidth);
            float h = Mathf.Max(320f, screenHeight);
            float margin = Mathf.Max(24f, w * 0.042f);
            float width = Mathf.Min(w * 0.54f, 820f);
            return new Rect(w - margin - width, h * 0.16f,
                width, Mathf.Max(64f, h * 0.105f));
        }

        public static void DrawTitle(System.Action onStart, System.Action onSettings)
        {
            DrawBackground();
#if UNITY_EDITOR
            // Fail visibly while authoring instead of silently showing an
            // empty navy screen when the original binary PNG was not copied.
            if (!HasCover)
            {
                GUIStyle missingStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleLeft
                };
                SisyLocalization.SyncGuiStyles(missingStyle);
                missingStyle.normal.textColor = new Color(1f, 0.89f, 0.67f);
                GUI.Label(
                    new Rect(30f, Screen.height * 0.42f,
                        Screen.width * 0.61f, 114f),
                    "COVER IMAGE MISSING\n" +
                    "Place OfficialCover.png in:\n" +
                    "Assets/Sisyphus2D/Resources/Title/",
                    missingStyle);
            }
#endif
            float scale = Mathf.Clamp(Mathf.Min(
                Screen.width / 1280f, Screen.height / 720f), 0.72f, 1.35f);

            // Low-opacity navy panels improve legibility without placing a
            // large overlay across the painting or the characters.
            GUIStyle logo = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontSize = Mathf.RoundToInt(42f * scale),
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(22f * scale),
                fontStyle = FontStyle.Bold
            };
            SisyLocalization.SyncGuiStyles(logo, buttonStyle);
            logo.normal.textColor = new Color(1f, 0.965f, 0.90f, 1f);
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;

            Rect title = TitleRect(Screen.width, Screen.height);
            string titleText = SisyLocalization.Text("title_name");
            GUIStyle shadow = new GUIStyle(logo);
            shadow.normal.textColor = new Color(0.03f, 0.06f, 0.12f, 0.94f);
            GUI.Label(new Rect(title.x + 3f, title.y + 4f,
                title.width, title.height), titleText, shadow);
            GUI.Label(title, titleText, logo);

            for (int i = 0; i < 2; i++)
            {
                Rect button = ButtonRect(Screen.width, Screen.height, i);
                Color previous = GUI.color;
                GUI.color = new Color(0.018f, 0.043f, 0.10f, 0.73f);
                GUI.DrawTexture(button, Texture2D.whiteTexture);
                GUI.color = Color.white;
                Rect inset = new Rect(button.x + 4f, button.y + 4f,
                    button.width - 8f, button.height - 8f);
                bool clicked = GUI.Button(inset,
                    SisyLocalization.Text(i == 0 ? "title_start" : "settings"),
                    buttonStyle);
                GUI.color = previous;
                if (!clicked) continue;
                if (i == 0 && onStart != null) onStart();
                if (i == 1 && onSettings != null) onSettings();
            }
        }
    }
}
