using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    public enum SisyLanguage { English = 0, Japanese = 1, TraditionalChinese = 2 }

    // Runtime-only localization: one language choice is shared by the
    // title menu, in-game HUD, NPC offers and system pause/settings screens.
    public static class SisyLocalization
    {
        private const string LanguagePrefKey = "Sisyphus2D.Language.v1";
        private static readonly Dictionary<string, string[]> strings =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "spawn_menu_title", new[] { "STONE SPAWN CONTROL", "ブロック出現率設定", "石塊刷新控制台" } },
            { "spawn_menu_close", new[] { "Close (F4)", "閉じる (F4)", "關閉 (F4)" } },
            { "spawn_menu_custom", new[] { "CUSTOM MIX  |  All heights unlocked", "カスタム配分｜高度制限なし", "自訂比例｜解除高度限制" } },
            { "spawn_menu_default", new[] { "DEFAULT MIX  |  Changes with altitude", "標準配分｜高度に応じて変化", "預設比例｜隨高度變化" } },
            { "spawn_menu_help", new[] { "Adjust relative weights. Percentages show actual spawn odds.", "重みを調整すると、実際の出現率（%）が変わります。", "調節相對權重，百分比顯示實際刷新機率。" } },
            { "spawn_menu_restore", new[] { "Restore default", "標準に戻す", "恢復預設" } },
            { "spawn_menu_equal", new[] { "Equal mix", "均等配分", "平均分配" } },
            { "spawn_menu_solo", new[] { "Solo", "単独", "獨佔" } },
            { "spawn_menu_footer", new[] { "Solo = 100%  ·  Existing stones unaffected  ·  Rain / burst unchanged", "単独＝100%  ・  既存ブロックに影響なし  ・  落下・一括生成は従来通り", "獨佔＝100%  ·  不影響現有石塊  ·  方塊雨及批次生成維持原樣" } },
            { "spawn_menu_piece", new[] { "STONE", "ブロック", "石塊" } },
            { "spawn_menu_weight", new[] { "WEIGHT", "重み", "權重" } },
            { "spawn_menu_odds", new[] { "ODDS", "出現率", "機率" } },
            { "spawn_piece_normal_square", new[] { "Square", "正方形", "正方形" } },
            { "spawn_piece_normal_rectangle", new[] { "Rectangle", "長方形", "長方形" } },
            { "spawn_piece_normal_trapezoid", new[] { "Trapezoid", "台形", "梯形" } },
            { "spawn_piece_normal_triangle", new[] { "Triangle", "三角形", "三角形" } },
            { "spawn_piece_normal_circle", new[] { "Circle", "円形", "圓形" } },
            { "spawn_piece_temporary_anchor", new[] { "Temporary anchor", "時限固定", "臨時固定" } },
            { "spawn_piece_bounce", new[] { "Bounce", "反発台", "彈跳" } },
            { "spawn_piece_rotating_anchor", new[] { "Rotating anchor", "回転固定", "旋轉固定" } },
            { "spawn_piece_bomb_anchor", new[] { "Bomb anchor", "爆弾固定", "炸彈固定" } },
            { "spawn_piece_moving_anchor", new[] { "Moving anchor", "移動固定", "移動固定" } },
            { "spawn_piece_phase_anchor", new[] { "Phase anchor", "位相固定", "相位固定" } },
            { "spawn_piece_magnet_anchor", new[] { "Magnet anchor", "磁力固定", "磁力固定" } },
            { "spawn_piece_repulsor_anchor", new[] { "Repulsor anchor", "斥力固定", "斥力固定" } },
            { "spawn_piece_jester_bomb", new[] { "Jester bomb", "道化師爆弾", "小丑炸彈" } },
            { "spawn_piece_corrupt_anchor", new[] { "Corrupt anchor", "腐食固定", "腐化固定" } },
            { "title_name", new[] { "THE STONE OF SISYPHUS", "シーシュポスの石", "西西弗斯的石頭" } },
            { "title_start", new[] { "START", "スタート", "開始" } },
            { "menu_choose", new[] { "CHOOSE YOUR CLIMB", "挑戦するモードを選択", "選擇攀登模式" } },
            { "menu_test", new[] { "TEST MODE  /  ENDLESS", "テストモード ／ エンドレス", "測試模式／無盡" } },
            { "menu_test_desc", new[] { "Original world, NPC upgrades and debug tools.", "従来の世界、NPC強化、デバッグ機能あり", "原版世界、NPC強化與測試功能" } },
            { "menu_hard", new[] { "HARD MODE  /  REACH 300m", "ハードモード ／ 300mを目指す", "困難模式／攀登300公尺" } },
            { "menu_hard_desc", new[] { "30–95% special pieces; rest and upgrade every 50m.\nNo debug shortcuts. Reach 300m to win.", "特殊ブロック出現率30～95%。50mごとに休憩と強化。\nテスト用操作なし。300mでクリア。", "特殊方塊出現率30～95%；每50公尺休息並強化。\n無測試快捷鍵，抵達300公尺即通關。" } },
            { "settings", new[] { "SETTINGS", "設定", "設定" } },
            { "settings_title", new[] { "SETTINGS  /  LANGUAGE", "設定 ／ 言語", "設定／語言" } },
            { "settings_help", new[] { "Choose your display language. Changes apply immediately.", "表示言語を選択。すぐに反映されます。", "選擇顯示語言，變更立即生效。" } },
            { "settings_saved", new[] { "Your choice is saved for the next launch.", "選択した言語は次回起動時も保持されます。", "語言偏好會保留至下次啟動。" } },
            { "settings_fonts", new[] { "Traditional Chinese uses a bold, square-style CJK font when installed.", "日本語・繁体字には利用可能なCJKフォントを使用します。", "繁體中文優先採用方正粗黑體；依系統字型支援顯示。" } },
            { "back", new[] { "BACK", "戻る", "返回" } },
            { "paused", new[] { "PAUSED", "一時停止", "遊戲暫停" } },
            { "pause_info", new[] { "SYSTEM MENU  /  GAME TIME STOPPED", "システムメニュー ／ 時間停止中", "系統選單／遊戲時間停止" } },
            { "resume", new[] { "RESUME  /  ESC OR SPACE", "再開 ／ ESC または SPACE", "繼續／ESC 或空白鍵" } },
            { "restart", new[] { "RESTART", "やり直す", "重新開始" } },
            { "mode_select", new[] { "MODE SELECT", "モード選択へ", "返回模式選擇" } },
            { "secret_input", new[] { "SECRET INPUT  {0}/{1}", "秘密入力  {0}/{1}", "密語輸入  {0}/{1}" } },
            { "secret_typing", new[] { "Space types the phrase. Esc resumes the game.", "SPACEは文章入力。ESCでゲームを再開。", "空白鍵用於輸入密語；ESC 可恢復遊戲。" } },
            { "secret_idle", new[] { "Enter the secret phrase here while paused.\nEsc or Space resumes gameplay.", "一時停止中のみ秘密の言葉を入力できます。\nESC または SPACE で再開。", "只可在暫停期間輸入密語。\nESC 或空白鍵可繼續遊戲。" } },
            { "secret_upgrade", new[] { "SECRET ABILITY UPGRADE", "秘密の能力強化", "秘密能力強化" } },
            { "secret_credits", new[] { "Choose one +1 level  /  Remaining: {0}", "+1する能力を選択 ／ 残り：{0}", "選擇一項能力 +1／剩餘次數：{0}" } },
            { "max_level", new[] { "Max-level abilities cannot be upgraded.", "最大レベルの能力は強化できません。", "已達最高等級的能力無法再強化。" } },
            { "discard", new[] { "DISCARD ONE UNUSED CREDIT", "未使用の強化権を1回分放棄", "放棄一次未使用的強化機會" } },
            { "hard_title", new[] { "HARD CHALLENGE  /  300m", "ハードチャレンジ ／ 300m", "困難挑戰／300公尺" } },
            { "test_title", new[] { "SISYPHUS 2D  /  ABILITY TEST", "SISYPHUS 2D ／ 能力テスト", "西西弗斯之石／能力測試" } },
            { "height_best", new[] { "HEIGHT {0:0.0}m   BEST {1:0.0}m", "高度 {0:0.0}m ／ 最高 {1:0.0}m", "高度 {0:0.0}m／最高 {1:0.0}m" } },
            { "kept_total", new[] { "KEPT {0}/{1}  TOTAL {2}  FALLING {3}/{4}", "固定 {0}/{1} ／ 累計 {2} ／ 落下 {3}/{4}", "固定 {0}/{1}／累計 {2}／下落 {3}/{4}" } },
            { "difficulty_hard", new[] { "HARD", "ハード", "困難" } },
            { "difficulty_easy", new[] { "EASY", "イージー", "簡單" } },
            { "rest_rain_on", new[] { "REST / RAIN ON", "休憩／落下再開", "休息／方塊雨開啟" } },
            { "rest_rain_off", new[] { "REST / RAIN OFF", "休憩／落下停止", "休息／方塊雨停止" } },
            { "rain_on", new[] { "RAIN ON", "落下中", "方塊雨開啟" } },
            { "rain_off", new[] { "RAIN OFF", "落下停止", "方塊雨停止" } },
            { "status_time", new[] { "{0}   {1}   TIME {2:0.0}s", "{0} ／ {1} ／ 時間 {2:0.0}秒", "{0}／{1}／時間 {2:0.0}秒" } },
            { "stat_grip", new[] { "SLOPE GRIP L{0}  {1:0}deg", "斜面グリップ L{0}  {1:0}度", "斜坡抓地 L{0}／{1:0}度" } },
            { "stat_jump", new[] { "JUMP POWER L{0}  SPEED {1:0.00}", "ジャンプ力 L{0} ／ 速度 {1:0.00}", "跳躍能力 L{0}／速度 {1:0.00}" } },
            { "stat_air", new[] { "AIR CONTROL L{0}  {1:0}%", "空中制御 L{0} ／ {1:0}%", "空中操控 L{0}／{1:0}%" } },
            { "stat_anchor", new[] { "ANCHOR CAP. L{0}  {1} PIECES", "固定上限 L{0} ／ {1}個", "固定上限 L{0}／{1}塊" } },
            { "stat_fast", new[] { "FAST FALL L{0}  GRAV {1:0.0}x / MAX {2:0.0}x", "急降下 L{0} ／ 重力 {1:0.0}倍 ／ 上限 {2:0.0}倍", "快速下墜 L{0}／重力 {1:0.0}倍／終速 {2:0.0}倍" } },
            { "stat_slow", new[] { "SLOW DESCENT L{0}  GRAV {1:0.00}x / MAX {2:0.00}x", "緩降下 L{0} ／ 重力 {1:0.00}倍 ／ 上限 {2:0.00}倍", "緩慢下降 L{0}／重力 {1:0.00}倍／終速 {2:0.00}倍" } },
            { "stat_best_effect", new[] { "BEST {0:0.0}/{1:0}m  SPECIAL {2:0}%", "最高 {0:0.0}/{1:0}m ／ 特殊 {2:0}%", "最高 {0:0.0}/{1:0}m／特殊方塊 {2:0}%" } },
            { "debug_presets", new[] { "DEBUG: F1 INITIAL   F2 UPGRADED   F3 FINAL", "テスト：F1 初期 ／ F2 強化 ／ F3 最終", "測試：F1 初始／F2 強化／F3 最終" } },
            { "controls_hard", new[] { "A/D MOVE · SPACE/W/↑ JUMP · S/↓ FAST FALL · C BREAK · ESC PAUSE · R RESTART", "A/D 移動・SPACE/W/↑ ジャンプ・S/↓ 急降下・C 破壊・ESC 一時停止・R やり直し", "A/D 移動｜空白/W/↑ 跳躍｜S/↓ 快速下墜｜C 破壞｜ESC 暫停｜R 重開" } },
            { "controls_test", new[] { "A/D MOVE · SPACE/W/↑ JUMP/GLIDE · S/↓ FAST · SHIFT PASS · C BREAK · F1–F3 TEST · ESC PAUSE", "A/D 移動・SPACE/W/↑ ジャンプ/緩降下・S/↓ 急降下・SHIFT 透過・C 破壊・F1～F3 テスト・ESC 停止", "A/D 移動｜空白/W/↑ 跳躍／緩降｜S/↓ 快降｜SHIFT 穿透｜C 破壞｜F1～F3 測試｜ESC 暫停" } },
            { "rest_station", new[] { "REST STATION {0}", "休憩所 {0}", "休息站 {0}" } },
            { "rest_rain_message", new[] { "Rain resumed. NPC upgrade remains available until +7m.", "落下再開。NPCの強化は＋7mまで利用できます。", "方塊雨已恢復，NPC 強化可在上升 7 公尺內選擇。" } },
            { "rest_still_message", new[] { "Pieces have stopped. Jump to resume.", "ブロック落下停止中。ジャンプで再開。", "方塊暫停生成，跳躍後恢復。" } },
            { "rest_retiring", new[] { "REST STATION RETIRING", "休憩所が消滅します", "休息站即將消失" } },
            { "rest_seconds", new[] { "Support disappears in {0:0.0}s", "足場はあと {0:0.0} 秒で消滅", "支撐平台將在 {0:0.0} 秒後消失" } },
            { "npc_distance", new[] { "{0} DISTANCE {1:0.0}m", "{0} まで {1:0.0}m", "距離 {0}：{1:0.0}公尺" } },
            { "npc_choose", new[] { "Choose one ability upgrade.", "強化する能力を1つ選んでください。", "選擇一項能力強化。" } },
            { "npc_cooldown_hint", new[] { "C COOLDOWN: wait less between block deletions.", "Cクールダウン：連続でブロックを破壊するまでの待ち時間を短縮。", "C 鍵冷卻：縮短兩次破壞方塊之間的等待時間。" } },
            { "npc_upgraded", new[] { "{0}: L{1} → L{2}", "{0}：L{1} → L{2}", "{0}：L{1} → L{2}" } },
            { "challenge_height", new[] { "HEIGHT {0:0.0}m / BEST {1:0.0}m", "高度 {0:0.0}m ／ 最高 {1:0.0}m", "高度 {0:0.0}m／最高 {1:0.0}m" } },
            { "challenge_time", new[] { "TIME {0:0.0}s   SPECIAL {1:0}%", "時間 {0:0.0}秒 ／ 特殊 {1:0}%", "時間 {0:0.0}秒／特殊方塊 {1:0}%" } },
            { "next_finish", new[] { "NEXT TARGET / 300m FINISH", "次の目標 ／ 300m ゴール", "下個目標／300公尺終點" } },
            { "next_rest", new[] { "NEXT REST / {0:0}m +1 ABILITY", "次の休憩所 ／ {0:0}m 強化＋1", "下個休息站／{0:0}公尺 能力＋1" } },
            { "summit_progress", new[] { "SUMMIT PROGRESS {0:0}%", "頂上まで {0:0}%", "登頂進度 {0:0}%" } },
            { "ability_levels", new[] { "ABILITY LEVELS", "能力レベル", "能力等級" } },
            { "lv_short1", new[] { "GRIP L{0}  JUMP L{1}  AIR L{2}", "斜面 L{0} 跳躍 L{1} 空中 L{2}", "抓地 L{0}／跳躍 L{1}／空中 L{2}" } },
            { "lv_short2", new[] { "KEPT L{0}  FALL L{1}  GLIDE L{2}", "固定 L{0} 落下 L{1} 緩降 L{2}", "固定 L{0}／快降 L{1}／緩降 L{2}" } },
            { "anchored", new[] { "ANCHORED {0}/{1}", "固定済み {0}/{1}", "已固定 {0}/{1}" } },
            { "cooldown_level", new[] { "C COOLDOWN L{0}", "Cクールダウン L{0}", "C 鍵冷卻 L{0}" } },
            { "victory_title", new[] { "300m / SUMMIT REACHED", "300m ／ 登頂成功", "300公尺／登頂成功" } },
            { "clear_time", new[] { "CLEAR TIME {0:0.0}s", "クリア時間 {0:0.0}秒", "通關時間 {0:0.0}秒" } },
            { "victory_complete", new[] { "HARD CHALLENGE COMPLETE", "ハードチャレンジ達成", "困難挑戰完成" } },
            { "victory_return", new[] { "RETURN TO MODE SELECT", "モード選択へ戻る", "返回模式選擇" } },
            { "npc_wanderer", new[] { "WANDERER", "旅人", "旅人" } },
            { "npc_guide", new[] { "GUIDE", "案内人", "引導者" } },
            { "upgrade_set", new[] { "SET L{0}", "L{0}に設定", "設定為 L{0}" } },
            { "ability_grip", new[] { "SLOPE GRIP", "斜面グリップ", "斜坡抓地" } },
            { "ability_jump", new[] { "JUMP POWER", "ジャンプ力", "跳躍能力" } },
            { "ability_air", new[] { "AIR CONTROL", "空中制御", "空中操控" } },
            { "ability_anchor", new[] { "ANCHOR CAPACITY", "固定上限", "固定上限" } },
            { "ability_fast", new[] { "FAST FALL", "急降下", "快速下墜" } },
            { "ability_slow", new[] { "SLOW DESCENT", "緩降下", "緩慢下降" } },
            { "ability_break", new[] { "C COOLDOWN", "Cクールダウン", "C 鍵冷卻" } },
            { "desc_grip", new[] { "Jump from steeper surfaces.", "急な斜面からもジャンプできる。", "可從更陡峭的斜坡起跳。" } },
            { "desc_jump", new[] { "Jump higher.", "ジャンプできる高さが増える。", "跳得更高。" } },
            { "desc_air", new[] { "Steer more easily in the air.", "空中での方向操作がしやすくなる。", "更容易在空中控制方向。" } },
            { "desc_anchor", new[] { "Keep more blocks pinned at once.", "同時に固定できるブロックが増える。", "增加同時固定的方塊數。" } },
            { "desc_fast", new[] { "Fall faster while holding S / Down.", "S／下キー長押しでより速く落下する。", "按住 S／向下鍵時更快下墜。" } },
            { "desc_slow", new[] { "Descend more slowly while holding Space / W / Up.", "SPACE／W／上キー長押しでゆっくり落下する。", "按住空白／W／向上鍵時下降更慢。" } },
            { "desc_break", new[] { "Reduce the wait before C can delete another block.", "Cキーで次のブロックを壊すまでの待ち時間を短縮。", "縮短 C 鍵再次破壞方塊的冷卻時間。" } },
            { "desc_default", new[] { "Upgrade this ability.", "この能力を強化する。", "強化此能力。" } },
            { "fail_paused", new[] { "Resume the game to interact.", "操作するにはゲームを再開してください。", "請先恢復遊戲才能互動。" } },
            { "fail_requires_rest", new[] { "Available during rest.", "休憩中のみ利用できます。", "只能在休息期間使用。" } },
            { "fail_consumed", new[] { "Upgrade already chosen.", "この強化は選択済みです。", "已經選擇過強化。" } },
            { "fail_far", new[] { "Move closer to the NPC.", "NPCに近づいてください。", "請靠近 NPC。" } },
            { "fail_invalid", new[] { "This offer is unavailable.", "この強化は利用できません。", "此強化目前無法使用。" } },
            { "fail_nochange", new[] { "This offer cannot increase the ability level.", "この強化ではレベルが変わりません。", "此選項無法提升目前能力。" } },
            { "fail_unavailable", new[] { "This NPC is unavailable.", "このNPCとは交流できません。", "目前無法與此 NPC 互動。" } }
        };

        private static SisyLanguage currentLanguage = LoadLanguage();


        public static SisyLanguage Language { get { return currentLanguage; } }

        public static void SetLanguage(SisyLanguage language, bool save = true)
        {
            if (!Enum.IsDefined(typeof(SisyLanguage), language))
                language = SisyLanguage.English;
            currentLanguage = language;
            if (save)
            {
                PlayerPrefs.SetInt(LanguagePrefKey, (int)language);
                PlayerPrefs.Save();
            }
        }

        private static SisyLanguage LoadLanguage()
        {
            int stored = PlayerPrefs.GetInt(LanguagePrefKey, 0);
            return Enum.IsDefined(typeof(SisyLanguage), stored)
                ? (SisyLanguage)stored : SisyLanguage.English;
        }

        public static string Text(string id)
        {
            string[] values;
            if (!strings.TryGetValue(id, out values))
                return id; // Missing keys are visible during development.
            if (currentLanguage != SisyLanguage.English &&
                !IsLanguageFontAvailable)
                return values[0];
            return values[(int)currentLanguage];
        }

        public static string Format(string id, params object[] arguments)
        {
            return string.Format(Text(id), arguments);
        }

        public static string NpcName(string name)
        {
            if (string.Equals(name, "Wanderer",
                    StringComparison.OrdinalIgnoreCase))
                return Text("npc_wanderer");
            if (string.Equals(name, "Guide",
                    StringComparison.OrdinalIgnoreCase))
                return Text("npc_guide");
            return name ?? string.Empty; // Custom proper names are preserved.
        }

        // A font name in GetOSInstalledFontNames does NOT guarantee a
        // renderable face. In particular Unity may return a Font object whose
        // face fails to load, causing the entire IMGUI to display an internal
        // "Unable to load font face" message. Validate glyphs before use.
        // Cache both success and failure independently per language. A failed
        // OS font must not be retried (and log again) on every language change.
        private static readonly Dictionary<SisyLanguage, Font> verifiedFonts =
            new Dictionary<SisyLanguage, Font>();
        private static Font cachedPickerFont;
        private static bool triedPickerFont;

        public static Font ActiveFont
        {
            get
            {
                if (currentLanguage == SisyLanguage.English) return null;
                Font font;
                if (!verifiedFonts.TryGetValue(currentLanguage, out font))
                {
                    font = LoadCjkFont(currentLanguage);
                    verifiedFonts[currentLanguage] = font;
                }
                return font;
            }
        }

        // The picker mixes all three languages; when English is selected it
        // must still use a verified font for 日本語 and 繁體中文 labels.
        public static Font LanguagePickerFont
        {
            get
            {
                if (!triedPickerFont)
                {
                    triedPickerFont = true;
                    Font tcFont;
                    if (verifiedFonts.TryGetValue(
                            SisyLanguage.TraditionalChinese, out tcFont) &&
                        SupportsText(tcFont, SisyLanguage.TraditionalChinese, true))
                        cachedPickerFont = tcFont;
                    if (cachedPickerFont == null)
                        cachedPickerFont = LoadCjkFont(
                            SisyLanguage.TraditionalChinese, true);
                }
                return cachedPickerFont;
            }
        }

        private static Font LoadCjkFont(
            SisyLanguage language, bool needBothScripts = false)
        {
            Font packaged = Resources.Load<Font>("Fonts/SisyCJK");
            if (SupportsText(packaged, language, needBothScripts))
                return packaged;

            string[] installed;
            try { installed = Font.GetOSInstalledFontNames(); }
            catch (System.Exception) { return null; }
            if (installed == null || installed.Length == 0) return null;

            // Put commonly reliable native system fonts first; Noto Sans TC
            // is intentionally late because some Unity installations report
            // it as installed but fail to load its actual font face.
            string[] candidates = language == SisyLanguage.Japanese
                ? new[]
                {
                    "Yu Gothic", "Meiryo", "Hiragino Sans",
                    "Hiragino Kaku Gothic ProN", "MS Gothic",
                    "Noto Sans CJK JP", "Noto Sans JP",
                    "Microsoft JhengHei", "Arial Unicode MS"
                }
                : new[]
                {
                    "俐方體11號", "Cubic 11",
                    "Fusion Pixel 12px Traditional Chinese",
                    "Fusion Pixel 10px Traditional Chinese",
                    "Microsoft JhengHei", "Microsoft JhengHei UI",
                    "PingFang TC", "Heiti TC", "Noto Sans Mono CJK TC",
                    "Noto Sans CJK TC", "Source Han Sans TC",
                    "Yu Gothic", "Meiryo", "Hiragino Sans",
                    "Arial Unicode MS"
                };

            for (int i = 0; i < candidates.Length; i++)
            {
                for (int j = 0; j < installed.Length; j++)
                {
                    if (!string.Equals(candidates[i], installed[j],
                        System.StringComparison.OrdinalIgnoreCase))
                        continue;

                    Font trial = TryCreateUsableFont(
                        installed[j], language, needBothScripts);
                    if (trial != null) return trial;
                }
            }

            // Additional real font names may be present on Linux/other OSes.
            // Each candidate is still validated, not blindly assigned.
            for (int j = 0; j < installed.Length; j++)
            {
                string family = installed[j];
                if (family.IndexOf("CJK",
                        System.StringComparison.OrdinalIgnoreCase) < 0 &&
                    family.IndexOf("Han",
                        System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                Font trial = TryCreateUsableFont(
                    family, language, needBothScripts);
                if (trial != null) return trial;
            }

            return null;
        }

        private static Font TryCreateUsableFont(
            string family, SisyLanguage language, bool needBothScripts)
        {
            Font candidate = null;
            try
            {
                candidate = Font.CreateDynamicFontFromOSFont(family, 22);
                if (SupportsText(candidate, language, needBothScripts))
                    return candidate;
            }
            catch (System.Exception)
            {
                // The face may exist in the OS font list but be unavailable
                // to Unity's legacy IMGUI renderer.
            }
            if (candidate != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(candidate);
                else
                    UnityEngine.Object.DestroyImmediate(candidate);
            }
            return null;
        }

        // Validate both the OS font mapping and real glyph texture generation,
        // not merely the existence of a Font object with the requested name.
        private static bool SupportsText(
            Font font, SisyLanguage language, bool needBothScripts)
        {
            if (font == null) return false;
            string sample = language == SisyLanguage.Japanese
                ? "日本語設定A0" : "繁體中文設定A0";
            if (needBothScripts) sample = "日本語繁體中文設定A0";
            try
            {
                for (int i = 0; i < sample.Length; i++)
                    if (!font.HasCharacter(sample[i])) return false;

                if (font.dynamic)
                {
                    font.RequestCharactersInTexture(
                        sample, 22, FontStyle.Normal);
                    CharacterInfo info;
                    for (int i = 0; i < sample.Length; i++)
                        if (!font.GetCharacterInfo(
                            sample[i], out info, 22, FontStyle.Normal))
                            return false;
                }
                return true;
            }
            catch (System.Exception)
            {
                return false;
            }
        }

        // If this platform cannot supply a usable CJK font, do not render
        // kanji in Unity's Latin IMGUI font or, worse, a broken OS Font.
        // Preserve the user's selection but temporarily show legible English.
        public static bool IsLanguageFontAvailable
        {
            get { return currentLanguage == SisyLanguage.English ||
                         ActiveFont != null; }
        }

        private static Font defaultGuiFont;

        // Never set GUI.skin fonts to null: Unity 6 can then issue
        // "Can't Generate Mesh, No Font Asset has been assigned" and hide
        // ordinary English labels as well. Use the bundled legacy runtime
        // Latin face whenever no verified CJK font is available.
        private static Font SafeFallbackFont
        {
            get
            {
                if (defaultGuiFont == null)
                {
                    defaultGuiFont = Resources.GetBuiltinResource<Font>(
                        "LegacyRuntime.ttf");
                }
                return defaultGuiFont;
            }
        }

        public static void SyncGuiStyles(params GUIStyle[] styles)
        {
            Font safeFont = ActiveFont ?? SafeFallbackFont;
            // A valid non-null font is assigned to the entire IMGUI skin and
            // to cached component GUIStyles together. Previously assigning
            // null destroyed the Latin fallback for both labels and buttons.
            if (safeFont != null)
            {
                GUI.skin.font = safeFont;
                GUI.skin.label.font = safeFont;
                GUI.skin.button.font = safeFont;
                GUI.skin.box.font = safeFont;
            }

            if (styles == null) return;
            foreach (GUIStyle style in styles)
                if (style != null && safeFont != null)
                    style.font = safeFont;
        }
    }
}
