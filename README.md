# Mouse Trail Collector

一個收集 FPS 瞄準軌跡的資料蒐集器。同時記錄「人手瞄準」與「模擬 AI 視覺輔助瞄準」的滑鼠軌跡，用來訓練能辨識 AI 視覺型外掛的機器學習模型。

![StartUI 畫面](png/001.png)

> ⚠️ 專案仍在開發中，尚未發布可遊玩的版本。

---

## 專案宗旨

現在的 AI 視覺外掛不讀取遊戲記憶體，而是擷取畫面、用影像辨識找到敵人，再移動滑鼠瞄準，傳統的反作弊很難抓到。

本專案在 Unity 裡做了一個簡化的射擊靶場，讓貢獻者在「無輔助」與「模擬 AI 輔助」兩種情況下遊玩，記錄滑鼠的原始軌跡，作為分辨兩者的模型訓練資料。研究成果預計用於學術論文與開源的防護機制。

## 目前進度

| 項目 | 狀態 |
|---|---|
| StartUI（設定、同意書、地圖/武器選擇、測試入口） | ✅ 完成 |
| 測試場景與玩家移動（類 Apex 手感） | ✅ 完成 |
| 第一人稱視角（Apex 靈敏度與 FOV 換算） | ✅ 完成 |
| 武器與射擊 | 🚧 未開始 |
| 敵人 / 移動靶 | 🚧 未開始 |
| 模擬視覺模型與輔助瞄準 | 🚧 未開始 |
| 軌跡記錄器與資料匯出 | 🚧 未開始 |
| 正式地圖（森林、地下室、沙漠） | 🚧 未開始 |

---

## 給貢獻者

### 操作方式

| 按鍵 | 動作 |
|---|---|
| WASD | 移動（按 W 時自動衝刺） |
| 滑鼠 | 瞄準 |
| Space | 跳躍 |
| Left Shift | 蹲下 / 滑鏟（衝刺中按下） |
| R | 換彈 |
| Esc | 退出 |

### 設定說明

- **靈敏度**：與 Apex Legends 相同的換算（滑鼠每移動 1 單位 = 0.022° × 靈敏度），可以直接填你平常在 Apex 用的數值。
- **FOV**：與 Apex 的定義相同，以 4:3 畫面為基準的水平 FOV。支援任意解析度與比例。
- **輔助設定**：
  - **無輔助**：不使用任何輔助，記錄純人手的軌跡。
  - **平滑跟槍**：依照準心到敵人的距離，按輔助強度的比例把準心往敵人拉。
  - **動態靈敏度**：靠近敵人時降低靈敏度、遠離時提高，類似手把的輔助瞄準。
  - **輔助強度**：1% ~ 100%，數值越高輔助越明顯。
  - **模型辨識延遲**：模擬 AI 從擷取畫面到輸出的延遲。可勾選「啟用延遲抖動」，讓每次延遲隨機 ±5ms。
  - **進階輔助設定（可選）**：可單獨取消垂直或水平方向的輔助。
- 建議無輔助與有輔助的遊玩次數盡量維持 1 : 1。

輔助只在本程式內作用，不會影響其他遊戲，也不會修改電腦上的其他程式。

### 收集哪些資料

本程式只在遊戲回合進行中記錄，不會記錄遊戲以外的任何操作：

- 螢幕解析度與更新率
- StartUI 上的設定（ID、靈敏度、FOV、輔助設定、地圖與武器）
- 回合中的滑鼠移動、按鍵、開槍與命中，以及敵人的位置

所有資料只存在你的電腦裡，**不會自動上傳**。遊玩結束後由你自行匯出成 zip 檔，透過 Discord 回傳。若想撤回資料，請在 Discord 聯絡我們。

匿名貢獻者不需要填 ID；若希望出現在貢獻者名單中，可以在 StartUI 填寫自定義 ID。

StartUI 顯示的滑鼠回報率，是在 StartUI 開啟期間透過 Windows 的低階滑鼠鉤子（`WH_MOUSE_LL`）量測滑鼠事件的間隔算出來的；只計算間隔、不儲存任何內容，離開 StartUI 就會解除。

---

## 給開發者

### 環境

- Unity **6000.5.8f1**
- Universal Render Pipeline（URP）
- Input System（新版輸入系統）
- 目前只支援 Windows（回報率偵測使用 Win32 API）

### 開啟方式

1. Clone 本專案。
2. 用 Unity Hub 以 6000.5.8f1 開啟專案資料夾。
3. 開啟 `Assets/Scenes/StartUI.unity` 並按 Play。按「測試」可直接進入測試場景。

### 專案結構

```
Assets/
├─ Scenes/
│  ├─ StartUI.unity           開始畫面
│  ├─ InGame.unity            正式遊戲場景 (建置中)
│  └─ Test.unity              測試場景 (40m × 40m 箱庭)
└─ Stript/
   ├─ Common/
   │  └─ GameSettings.cs      StartUI 與遊戲場景共用的設定 (存成 JSON)
   ├─ StartUI_Interactions/   StartUI 上每個 UI 功能各一支小腳本
   └─ InGame/
      ├─ PlayerLook.cs        第一人稱視角、靈敏度與 FOV 換算、輔助接口
      ├─ ApexMovementRules.cs 把 MotionCore 的移動調成 Apex 手感
      └─ Test/                測試場景專用腳本
```

程式風格：一個功能一支小 MonoBehaviour，UI 參照在 Inspector 拖入，註解使用中文。歡迎照同樣的方式延伸。

### 設定檔位置

StartUI 按下開始或測試後，設定會存到：

```
%USERPROFILE%/AppData/LocalLow/DefaultCompany/Mouse trail collector/settings.json
```

### 對第三方套件的修改

角色移動使用 MotionCore（`Assets/Character Controller/`），為了 Apex 的手感修改了其中幾個檔案，改動處都標有 `[Mouse Trail Collector 修改]`：

- `Actions/IdleState.cs`：落地時不再減速一步，修正落地卡頓。
- `PlayerController.Stance.cs`：站起前的頭頂檢查不再碰到腳下的地板，修正偶爾卡在蹲姿。
- `Actions/PlayerSlideState.cs`：滑鏟中可以跳，並保留滑鏟速度。
- `Input/Controls.inputactions`：蹲下鍵從 Ctrl 改成 Left Shift。

更新或重新匯入 MotionCore 時，請搜尋上述標記並補回修改。

---

## 使用的第三方素材

- MotionCore – Physics Character Controller
- Low Poly Weapons VOL.1
- Lite Rifle Pack
- Simple Nature Pack
- Lite FPS Counter（OmniSAR Technologies）
- Prototype Textures

## 相關連結

- GitHub：<https://github.com/Sthkm3/MouseTrailCollector>
- 個人網站：<https://sthkm3.org>
