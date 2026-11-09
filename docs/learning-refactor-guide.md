# 《西西弗斯的石頭》學習分支閱讀指南

分支：`learning/refactor-core-gameplay`

基底：`feature/v1.0-art-plate-0-100`，提交 `76b7fa23368ccf04fbae43ad1f95ae90463d8db5`。

目標是讓開發者能自行手敲重現主要玩法，並能追查資料來源、狀態修改和物件建立流程。本次保留既有序列化欄位、場景、Prefab、美術與能力規則。這不是刪減功能的入門 Demo。

## 四項重構

### 1. 輸入：先讀鍵盤，再判斷規則

閱讀 `Runtime/Input/SisyInputFrame.cs` → `SisyInput.ReadKeyboardFrame()` → `SisyInput.ApplyFrame()` → `TakeJump()` 等消費方法。

- `SisyInputFrame` 只是一份當幀資料，區分持續按住（Held）和剛按下（Pressed）。
- 新舊鍵盤後端只填資料；設定介面、暫停、作弊文字與遊戲操作的優先順序共用一份程式。
- 按下事件用 OR 保留，直到對應的 `Take...()` 消費。渲染與物理更新頻率不同時，不會因下一幀沒有再次按下而丟失跳躍。
- 保留新 Input System 優先於舊 Input Manager 的編譯分支；文字輸入仍由各後端讀取。
- `ApplyFrame()` 是資料處理入口，不會自動取消 `Update()` 的鍵盤輪詢。測試或其他輸入來源若直接呼叫它，要明確安排誰負責提供每幀資料；手機手勢未在本次實作。

練習：先只手寫 Horizontal、JumpPressed 和 TakeJump；再加入暫停與按住緩降。

### 2. 刪除：從生成器抽出完整的操作規則

閱讀 `Runtime/Pieces/SisyPieceRemoval.cs` → `SisySpawner` 尾端的轉交方法 → `SisyBreakTargetIndicator`。

- `SisyPieceRemoval` 決定目標、能否刪除、冷卻剩餘時間與顯示進度。
- `SisySpawner` 保留生成、活躍／固定集合、數量上限、統一回收與物件池。
- 原本 `BreakNearest`、`FindNearestBreakable`、`CalculateBreakCooldownSeconds` 及冷卻屬性仍可使用；既有 HUD、指示器與測試不必改接線。
- 先用碰撞體距離 0.30 判斷資格，再用中心距離挑最近者；這是兩個不同步驟。
- 成功回收後才開始冷卻；先記住方塊角色，避免回收清理改掉身分。
- 挑戰模式沿用普通 0.5 秒、功能／特殊 3 秒與能力倍率；測試模式維持無冷卻。
- 操作和 HUD 共用 `Time.time`，因此暫停會凍結兩者的進度。

練習：先只做資格篩選和最近目標，再加入「沒有目標不消耗冷卻」，最後接回收。

### 3. 玩家：共用重設，保留不同外力的意圖

閱讀 `Runtime/Player/SisyPlayer.cs` 中 `ResetAirborneState()`，再對照四個呼叫者。

| 方法 | 速度處理 | 額外處理 |
|---|---|---|
| `ApplyExternalVelocity` | 增加速度 | 保留落地後須重新按跳的限制 |
| `LaunchUpward` | 向上速度至少達到指定值 | 保留上述限制 |
| `LaunchUpToHeightMeters` | 由高度計算向上速度 | 暫時繞過休息站吸附、清除上述限制 |
| `PunchTowardWorldX` | 朝目標水平發射 | 設定控制鎖定、清除上述限制 |

共同重設只處理接地寬限、跳躍緩衝、緩降耗時和空中狀態。磁力殘留、斥力控制鎖定和物理更新中的速度結算順序未重寫。

練習：解釋「增加速度」和「保證最低向上速度」的差別，再手寫共用重設。不要把每種效果壓成帶多個布林參數的萬用函式。

### 4. 初始化：一個場景載入入口

從 `Runtime/Session/SisySceneBootstrap.cs` 開始，依序讀它呼叫的各個補建 helper。

只有此入口訂閱 `sceneLoaded`。它依序處理休息站、開場 NPC、測試跳板、反滑頭機制、刪除指示器、暫停選單和背景。

舊場景補建 helper 與 Editor SceneBuilder 暫時保留，避免舊場景缺少物件。這一輪集中的是「載入後由誰呼叫、依什麼順序呼叫」，沒有宣稱已經完成場景資產遷移，也沒有把所有 Factory 融成一個大類別。

開場 NPC 的補建現在也跟隨每次場景載入，而非只在應用啟動時執行。已有 NPC 會沿用，不會重複新增。

練習：在紙上寫出每個系統由場景、Factory 或 helper 中哪一方建立，再用 Inspector 與執行時 Hierarchy 對照。

## 建議手敲順序

1. 少量 Config + InputFrame + 基本玩家移動／落地。
2. 普通石頭生成、接觸固定與數量管理。
3. PieceRemoval 的選取、回收與冷卻。
4. Session 的暫停與重新開始。
5. AbilityProgression、PlayerStats 與一座休息站。
6. Temporary／Rotating／Moving／Bounce／Phase 功能。
7. 物件池、磁力／斥力、表現層與場景補建。

能力統一入口、功能方塊生命週期、休息站純狀態機維持原設計。讀不懂的視覺細節可以稍後學，不必為了練核心玩法先重寫背景。

## 驗證狀態與 Unity 驗收

此分支附有 `Tests/PlayMode/LearningRefactorTests.cs`，補充輸入邊緣保留、選單攔截、作弊碼空白、刪除資格、暫停冷卻、外力差異，以及初始化重入與場景重載的回歸測試。原有 EditMode 和 PlayMode 測試繼續保留。

編輯環境沒有 Unity Editor，未執行 Unity 編譯、Test Runner 或實機遊玩。靜態語法／差異檢查不能取代以下步驟：

1. 用專案記錄的 Unity 6000.0.61f1 開啟，確認 Console 無編譯錯誤。
2. 執行全部 EditMode 和 PlayMode 測試，尤其 `LearningRefactorTests` 與 `LearningSceneBootstrapTests`。
3. 測試模式與挑戰模式各啟動一次，確認左右、跳躍、快落、緩降和接觸固定。
4. 比對白色 C 指示器與刪除目標，測普通／特殊冷卻、沒有目標、暫停與恢復。
5. 設定開啟時 Esc 只返回；暫停時輸入作弊碼，空白不觸發恢復或跳躍。
6. 測彈跳、斥力、拳頭與測試跳板，確認速度和重新跳躍限制。
7. 休息站落地／離站後落石正常；重開兩次，確認 NPC、跳板、介面與背景沒有重複物件。
