# Mouse Trail Collector

一個收集 FPS 瞄準軌跡的資料蒐集器。主要記錄「人手瞄準」與「模擬 AI 視覺輔助瞄準」的滑鼠軌跡，用來訓練能辨識 AI 視覺型外掛的機器學習模型。

![StartUI 畫面](png/001.png)

> 專案仍在開發中，尚未發布可遊玩的版本。

---

## 專案宗旨

現在的 AI 視覺外掛不讀取遊戲記憶體，而是擷取畫面、用影像辨識找到敵人，再移動滑鼠瞄準，傳統的反作弊很難抓到。

本專案在 Unity 裡做了一個簡化的射擊靶場，讓貢獻者在「無輔助」與「模擬 AI 輔助」兩種情況下遊玩，記錄滑鼠的原始軌跡，作為分辨兩者的模型訓練資料。研究成果預計用於學術論文與開源的防護機制。

## 目前進度

| 項目 | 狀態 |
|---|---|
| StartUI（設定、同意書、地圖/武器選擇、測試入口） | 完成 |
| 測試場景與玩家移動（類 Apex 手感） | 完成 |
| 第一人稱視角（Apex 靈敏度與 FOV 換算） | 完成 |
| 武器與射擊（四把槍，對應 Apex 的手感與數值） | 完成 |
| 敵人機器人（隨機橫移、跳躍、滑鏟，倒下後重生） | 完成 |
| 敵人方位箭頭與血條 | 完成 |
| 模擬視覺模型（遮擋判定、刷新率取樣、延遲） | 完成 |
| 輔助瞄準：平滑跟槍 | 完成 |
| 原始滑鼠輸入（Windows Raw Input，每一筆回報各自的時間戳） | 完成 |
| 軌跡記錄器、暫停選單、關遊戲時自動打包到桌面 | 完成 |
| 正式地圖：沙漠 | 完成 |
| 正式地圖：地下室 | 大致完成 |
| 正式地圖：森林 | 大致完成 |
| 打包版（exe）實測、發布前整理 | 未開始 |

---

## 給貢獻者

### 操作方式

| 按鍵 | 動作 |
|---|---|
| WASD | 移動（前進時自動奔跑） |
| 滑鼠 | 瞄準 |
| Space | 跳躍 |
| Left Shift | 蹲下 / 滑鏟（奔跑中按下，滑鏟中可以跳） |
| Z | 趴下（再按一次站起） |
| 滑鼠左鍵 | 開槍 |
| R | 換彈（子彈打完時扣板機也會自動換彈） |
| 1 ~ 4 | 切換武器（僅測試模式） |
| Esc | 暫停（繼續 / 回到主畫面） |

畫面上的箭頭會指向敵人所在的方向，方便在有障礙物的地圖裡找到敵人。

### 武器

四把槍的手感、彈匣與傷害對應 Apex Legends 的武器。敵人血量 500，傷害依 Apex 紫甲（200）換算為 2.5 倍，讓擊倒所需的發數接近 Apex。

| 武器 | 對應 Apex | 模式 | 特色 |
|---|---|---|---|
| M1911 | P2020 | 半自動 | 換彈快，點得越快越要控制上跳 |
| AK74 | VK-47 平行步槍 | 全自動 | 單發傷害高，後座力左右擺動 |
| Uzi | C.A.R. SMG | 全自動 | 射速極快、單發傷害低 |
| Benelli M4 | 和平使者 | 半自動霰彈 | 射速慢，近距離兩發可擊倒 |

部位傷害倍率：頭 ×1.5、身體 ×1、腿 ×0.7。後座力的圖案固定並加上少量隨機，停火後視角會自動回正。

### 地圖

| 地圖 | 大小 | 狀態 |
|---|---|---|
| 測試場景 | 40m × 40m，地板＋邊界牆＋方塊障礙物 | 從 StartUI 按「測試」進入，不記錄資料 |
| 沙漠 | 約 20m × 30m | 可遊玩 |
| 地下室 | 約 24m × 24m，中央有隔間牆，掩體多 | 大致完成 |
| 森林 | 約 50m × 50m，樹木、岩石、草叢作為掩體 | 大致完成 |

### 設定說明

- **靈敏度**：與 Apex Legends 相同的換算（滑鼠每移動 1 單位 = 0.022° × 靈敏度），可以直接填你平常在 Apex 用的數值。
- **FOV**：與 Apex 的定義相同，以 4:3 畫面為基準的水平 FOV。支援任意解析度與比例。
- **輔助設定**：
  - **無輔助**：不使用任何輔助，記錄純人手的軌跡。
  - **平滑跟槍**：敵人在準心周圍一圈內時，把準心往敵人胸口拉。輔助強度越高，拉得越快，作用範圍也越大（3° ~ 15°）。
  - **輔助強度**：1% ~ 100%，數值越高輔助越明顯。
  - **模型辨識延遲**：模擬 AI 從擷取畫面到輸出的延遲。
  - **延遲抖動範圍**：模擬視覺模型推論時間不穩定，每次辨識的延遲在 ±N ms 內隨機。
  - **進階輔助設定（可選）**：可單獨取消垂直或水平方向的輔助（兩個都勾等於沒有輔助，會以「無輔助」記錄）。
- 建議無輔助與有輔助的遊玩次數盡量維持 1 : 1。

輔助只在本程式內作用，不會影響其他遊戲，也不會修改電腦上的其他程式。

### 模擬視覺模型

輔助使用的敵人位置來自一個「模擬 AI 視覺模型」。它直接讀取敵人的骨架位置（完美感知器），只加上三個真實外掛本來就有的限制，不做任何插值或預測：

| 限制 | 理由 |
|---|---|
| 依螢幕刷新率取樣 | 外掛是擷取畫面，畫面一秒只更新刷新率那麼多次 |
| 辨識延遲 | 擷取畫面 → 辨識 → 輸出的鏈路需要時間 |
| 被擋住 25% 以上就偵測不到（依頭 15%、身體 45%、腿 40% 加權） | 視覺辨識模型看不到被遮住的目標 |

真值與外掛實際拿到的結果會分開記錄（`truth_*` 與 `out_*`），詳見[資料集說明](Docs/Dataset.md#模擬視覺模型)。

### 收集哪些資料

本程式只在遊戲回合進行中記錄，不會記錄遊戲以外的任何操作：

- 螢幕解析度與更新率
- StartUI 上的設定（ID、靈敏度、FOV、輔助設定、地圖與武器）
- 回合中的滑鼠移動、開槍與命中，以及你和敵人的位置與移動（不記錄鍵盤按鍵）

每打倒一隻敵人算一回合，每回合存一份當下的設定和軌跡；打到一半就離開的回合不會保存。暫停期間不記錄，切出遊戲視窗時會自動暫停。StartUI 會顯示這次已記錄的回合數（無輔助 / 有輔助），方便你自己平衡。

每一回合會產生四個檔案，每個欄位的意義、單位與時間精度都寫在 **[資料集說明（Docs/Dataset.md）](Docs/Dataset.md)**：

| 檔案 | 內容 |
|---|---|
| `config_N.json` | 這一回合的設定（靈敏度、FOV、輔助、地圖、武器…）與摘要 |
| `mouse_N.csv` | 每一筆原始滑鼠回報，各自帶有精確的到達時間（不重新取樣、不等間隔） |
| `frames_N.csv` | 每一幀的視角、後座力、輔助量、玩家與敵人的位置速度、模擬視覺模型的結果 |
| `events_N.csv` | 開槍、命中、擊倒、換彈、暫停等事件 |

所有資料只存在你的電腦裡，**不會自動上傳**。關掉遊戲時，所有回合會自動打包成**桌面上的 `MouseTrail_<ID>_<日期時間>.zip`**，把它傳到 Discord 就完成了。zip 是一般的壓縮檔，你可以先打開確認內容，裡面附有資料說明（[資料集說明](Docs/Dataset.md)）。如果遊戲當機或被強制關閉，已完成的回合不會遺失，會在下次關閉遊戲時一起打包。若想撤回資料，請在 Discord 聯絡我們。

匿名貢獻者不需要填 ID；若希望出現在貢獻者名單中，可以在 StartUI 填寫自定義 ID。

本程式透過 Windows 的 Raw Input 讀取滑鼠的原始回報（遊戲視角也是用這份資料），以取得每一筆回報的精確時間。**只有遊戲視窗在前景時才會讀取**；切到其他視窗時，滑鼠的任何操作都不會被記錄，關閉遊戲後就會解除。StartUI 顯示的滑鼠回報率也是用這份資料算出來的，在 StartUI 時只顯示、不儲存。

---

## 給開發者

### 環境

- Unity **6000.5.8f1**
- Universal Render Pipeline（URP）
- Input System（新版輸入系統）
- 目前只支援 Windows（滑鼠輸入使用 Win32 Raw Input；其他平台會退回 Unity 的輸入，但無法開始收集資料）

### 開啟方式

1. Clone 本專案。
2. 用 Unity Hub 以 6000.5.8f1 開啟專案資料夾。
3. 開啟 `Assets/Scenes/StartUI.unity` 並按 Play。按「測試」可直接進入測試場景。

### 專案結構

```
Assets/
├─ Scenes/
│  ├─ StartUI.unity              開始畫面
│  ├─ Test.unity                 測試場景 (40m × 40m 箱庭)
│  ├─ Desert.unity               沙漠地圖
│  ├─ Basement.unity             地下室地圖
│  └─ Forest.unity               森林地圖
├─ Prefabs/
│  ├─ PlayerRig.prefab           玩家 (視角、四把槍、HUD)，所有地圖共用
│  ├─ Bot.prefab                 敵人機器人
│  └─ BotSpawner.prefab          敵人生成器
├─ Data/Weapons/                 四把槍的數值 (WeaponData 資產)
└─ Stript/
   ├─ Common/
   │  ├─ GameSettings.cs         StartUI 與遊戲場景共用的設定 (存成 JSON)
   │  ├─ RawMouseInput.cs        Raw Input : 背景執行緒接收每一筆滑鼠回報並蓋時間戳，視角與記錄器共用
   │  └─ RawInputProbe.cs        Raw Input 除錯工具 (開發用，F9 存原始資料)
   ├─ StartUI_Interactions/      StartUI 上每個 UI 功能各一支小腳本
   └─ InGame/
      ├─ PlayerLook.cs           第一人稱視角、靈敏度與 FOV 換算、後座力與輔助接口
      ├─ ApexMovementRules.cs    把 MotionCore 的移動調成 Apex 手感 (只有 W 自動奔跑、落地接滑鏟)
      ├─ EnemyIndicator.cs       敵人方位箭頭
      ├─ EnemyHealthBar.cs       敵人血條
      ├─ PauseMenu.cs            Esc 暫停選單
      ├─ Weapon/
      │  ├─ WeaponData.cs        一把槍的數值 (ScriptableObject)
      │  ├─ HitscanWeapon.cs     開火、命中判定、彈匣、換彈、後座力
      │  ├─ WeaponLoadout.cs     依 StartUI 的選擇啟用對應的槍
      │  ├─ WeaponHUD.cs         命中提示、彈藥、換彈時間
      │  └─ BulletTracer.cs      彈道線
      ├─ Bot/
      │  ├─ BotBrain.cs          機器人 AI (代替鍵盤餵輸入給 MotionCore)
      │  ├─ BotHealth.cs         血量與死亡
      │  ├─ Hitbox.cs            命中框 (頭 / 身體 / 腿)
      │  └─ BotSpawner.cs        一次一隻，倒下後重生，避開障礙物
      ├─ Assist/
      │  ├─ EnemyPerceptor.cs    模擬視覺模型 (遮擋、刷新率取樣、延遲)
      │  └─ AimAssist.cs         平滑跟槍
      ├─ Record/
      │  ├─ RoundRecorder.cs     一隻敵人一回合，寫出 config / mouse / frames / events
      │  ├─ RoundConfig.cs       config_N.json 的內容
      │  ├─ CsvWriter.cs         寫 CSV (完成才存，沒打完就刪掉)
      │  ├─ SessionStorage.cs    這次執行的資料夾，關遊戲時打包到桌面
      │  └─ DatasetReadme.cs     打包進 zip 的資料說明 (同 Docs/Dataset.md)
      └─ Test/                   測試場景專用腳本
Docs/
└─ Dataset.md                    資料集說明 (每個檔案的欄位、單位、時間精度、模擬視覺模型)
```

資料的欄位與格式說明見 [Docs/Dataset.md](Docs/Dataset.md)。修改記錄的欄位時，請同步更新 `Docs/Dataset.md` 與 `DatasetReadme.cs`（打包時放進 zip 的那一份）。

滑鼠輸入的資料路徑：`RawMouseInput` 在背景執行緒收到每一筆回報就蓋上時間戳 → 每一幀開頭由 `RawMouseInputRunner` 取出 → `PlayerLook`（視角）、`HitscanWeapon`（左鍵）、`RoundRecorder`（寫入 `mouse_N.csv`）讀同一份，因此遊戲實際使用的輸入就是記錄下來的輸入。

機器人使用和玩家相同的 MotionCore 角色控制器，只是把輸入來源換成 AI，因此兩者的移動物理完全一樣。

程式風格：一個功能一支小 MonoBehaviour，UI 參照在 Inspector 拖入，註解使用中文。歡迎照同樣的方式延伸。

### 設定檔位置

StartUI 按下開始或測試後，設定會存到：

```
%USERPROFILE%/AppData/LocalLow/Sthkm3/MouseTrailCollector/settings.json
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
- Lite Rifle Pack（敵人模型與動畫）
- Low Poly FPS Lite（沙漠地圖）
- Low Poly Dungeons Lite、Low Poly Medieval Props Lite（地下室地圖）
- Simple Nature Pack（森林地圖）
- Lite FPS Counter（OmniSAR Technologies）
- Prototype Textures

## 相關連結

- GitHub：<https://github.com/Sthkm3/MouseTrailCollector>
- 個人網站：<https://sthkm3.org>
