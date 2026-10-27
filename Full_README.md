# Mouse Trail Collector（完整說明）

這份是完整版說明，簡短版請看 [README.md](README.md)；資料欄位請看 [Docs/Dataset.md](Docs/Dataset.md)。

## 專案宗旨

現在的 AI 視覺外掛不讀取遊戲記憶體，而是擷取畫面、用影像辨識找到敵人，再移動滑鼠瞄準，傳統的反作弊很難抓到。

本專案在 Unity 裡做了一個簡化的射擊靶場，讓貢獻者在「無輔助」與「模擬 AI 輔助」兩種情況下遊玩，記錄滑鼠的原始軌跡，作為分辨兩者的模型訓練資料。研究成果預計用於學術論文與開源的防護機制。

## 目前進度（v1.0.0）

| 項目 | 狀態 |
|---|---|
| StartUI（設定、同意書、地圖 / 武器選擇、回合數顯示、測試入口） | 完成 |
| 玩家移動（類 Apex 手感）與第一人稱視角（Apex 靈敏度與 FOV 換算） | 完成 |
| 四把武器、敵人機器人、方位箭頭與血條 | 完成 |
| 模擬視覺模型、平滑跟槍 | 完成 |
| 原始滑鼠輸入（Windows Raw Input） | 完成 |
| 軌跡記錄器、暫停選單、關遊戲時自動打包、當機後補打包 | 完成 |
| 地圖：沙漠、地下室、森林 | 完成 |
| 資料收集 | 進行中 |
| 資料分析（LSTM 與其他時間序列模型） | 未開始 |

## 操作方式

| 按鍵 | 動作 |
|---|---|
| WASD | 移動（只按 W 時自動奔跑） |
| 滑鼠 | 瞄準 |
| 滑鼠左鍵 | 開槍 |
| R | 換彈（子彈打完時扣板機也會自動換彈） |
| Space | 跳躍 |
| Left Shift | 蹲下 / 滑鏟（奔跑中按下，滑鏟中可以跳） |
| Z | 趴下（再按一次站起） |
| 1 ~ 4 | 切換武器（僅測試模式） |
| Esc | 暫停（繼續 / 回到主畫面）；切出遊戲視窗時也會自動暫停 |

畫面上的箭頭會指向敵人所在的方向，方便在有障礙物的地圖裡找到敵人。

## 武器

四把槍的手感、彈匣與傷害對應 Apex Legends 的武器。敵人血量 500，傷害依 Apex 紫甲（200）換算為 2.5 倍，讓擊倒所需的發數接近 Apex。

| 武器 | 對應 Apex | 模式 | 特色 |
|---|---|---|---|
| M1911 | P2020 | 半自動 | 換彈快，點得越快越要控制上跳 |
| AK74 | VK-47 平行步槍 | 全自動 | 單發傷害高，後座力左右擺動 |
| Uzi | C.A.R. SMG | 全自動 | 射速極快、單發傷害低 |
| Benelli M4 | 和平使者 | 半自動霰彈 | 射速慢，近距離彈丸全中兩發擊倒 |

部位傷害倍率：頭 ×1.5、身體 ×1、腿 ×0.7。後座力的圖案固定並加上少量隨機，停火後視角會自動回正。各槍的數值在 `Assets/Data/Weapons/`。

## 地圖

| 地圖 | 大小 | 特色 |
|---|---|---|
| 測試場景 | 40m × 40m | 地板、邊界牆、方塊障礙物；從 StartUI 按「測試」進入，不記錄資料 |
| 沙漠 | 約 20m × 30m | 建築與箱子之間的狹窄路線，畫面明亮 |
| 地下室 | 約 24m × 24m | 封閉空間，中央有隔間牆，畫面偏暗 |
| 森林 | 約 50m × 50m | 樹木、岩石、草叢作為掩體 |

## 設定說明

- **靈敏度**：與 Apex Legends 相同的換算（滑鼠每移動 1 單位 = 0.022° × 靈敏度），可以直接填你平常在 Apex 用的數值。
- **FOV**：與 Apex 的定義相同，以 4:3 畫面為基準的水平 FOV，支援任意解析度與比例。
- **輔助方式**：
  - **無輔助**：不使用任何輔助，記錄純人手的軌跡。
  - **平滑跟槍**：敵人在準心周圍 15° 以內時，把準心往敵人胸口拉。輔助強度越高，拉得越快；作用範圍固定，不隨強度改變（v1.0.2 起；v1.0.0 為 5° ~ 30° 隨強度變化）。
- **輔助強度**：1% ~ 100%。選「無輔助」時，輔助相關的設定會變暗、不能調整。
- **進階輔助設定（可選）**：
  - **模型辨識延遲**：模擬 AI 從擷取畫面到輸出的延遲。
  - **延遲抖動範圍**：模擬視覺模型推論時間不穩定，每次辨識的延遲在 ±N ms 內隨機。
  - **取消垂直 / 水平輔助**：只修正其中一個方向（兩個都勾等於沒有輔助，會以「無輔助」記錄）。
- 建議無輔助與有輔助的回合數盡量 1 : 1，StartUI 會顯示這次已記錄的回合數。

輔助只在本程式內作用，不會影響其他遊戲，也不會修改電腦上的其他程式。

## 模擬視覺模型

輔助使用的敵人位置來自一個「模擬 AI 視覺模型」。它直接讀取敵人的骨架位置（完美感知器），只加上三個真實外掛本來就有的限制，不做任何插值或預測：

| 限制 | 理由 |
|---|---|
| 依螢幕刷新率取樣 | 外掛是擷取畫面，畫面一秒只更新刷新率那麼多次 |
| 辨識延遲（可加抖動） | 擷取畫面 → 辨識 → 輸出的鏈路需要時間，推論時間也不固定 |
| 被擋住 25% 以上就偵測不到（依頭 15%、身體 45%、腿 40% 加權） | 視覺辨識模型看不到被遮住的目標 |

真值與外掛實際拿到的結果會分開記錄（`truth_*` 與 `out_*`），詳見[資料集說明](Docs/Dataset.md#模擬視覺模型)。

## 資料與隱私

本程式只在遊戲回合進行中記錄，不會記錄遊戲以外的任何操作：

- 螢幕解析度與更新率
- StartUI 上的設定（ID、靈敏度、FOV、輔助設定、地圖與武器）
- 回合中的滑鼠移動、開槍與命中，以及你和敵人的位置與移動（不記錄鍵盤按鍵）

每打倒一隻敵人算一回合，打到一半就離開的回合不會保存，暫停期間不記錄。每一回合會產生四個檔案：

| 檔案 | 內容 |
|---|---|
| `config_N.json` | 這一回合的設定與摘要 |
| `mouse_N.csv` | 每一筆原始滑鼠回報，各自帶有到達時間（不重新取樣、不等間隔） |
| `frames_N.csv` | 每一幀的視角、後座力、輔助量、玩家與敵人的位置速度、模擬視覺模型的結果 |
| `events_N.csv` | 開槍、命中、擊倒、換彈、暫停、趴下等事件 |

所有資料只存在你的電腦裡，**不會自動上傳**。關掉遊戲時，所有回合會自動打包成桌面上的 `MouseTrail_<ID>_<日期時間>.zip`，裡面附有資料說明。如果遊戲當機或被強制關閉，已完成的回合不會遺失，會在下次關閉遊戲時一起打包。若想撤回資料，請在 Discord 聯絡我們。匿名貢獻者不需要填 ID；若希望列入研究的致謝名單，可以在 StartUI 填寫自定義 ID，ID 只用於致謝，不會跟資料一起公開。

本程式透過 Windows 的 Raw Input 讀取滑鼠的原始回報（遊戲視角也是用這份資料），以取得每一筆回報的精確時間。**只有遊戲視窗在前景時才會讀取**；切到其他視窗時，滑鼠的任何操作都不會被記錄，關閉遊戲後就會解除。StartUI 顯示的滑鼠回報率也是用這份資料算出來的，只顯示、不儲存。

## 給開發者

### 環境與打包

- Unity **6000.5.8f1**、Universal Render Pipeline（URP）、Input System
- 目前只支援 Windows（滑鼠輸入使用 Win32 Raw Input；其他平台會退回 Unity 的輸入，但無法開始收集資料）
- 開啟 `Assets/Scenes/StartUI.unity` 並按 Play，按「測試」可直接進入測試場景
- 打包：`File → Build Profiles`，平台選 Windows，場景清單依序為 `StartUI`、`Test`、`Desert`、`Basement`、`Forest`（StartUI 要排第一個）
- 版本號：`Project Settings → Player → Version`。正式版為 1.0.0，修正 bug 時升第三碼（1.0.1）。config 會記錄版本號，之後才分得出資料是哪一版收的

### 專案結構

```
Assets/
├─ Scenes/
│  ├─ StartUI.unity              開始畫面
│  ├─ Test.unity                 測試場景
│  ├─ Desert.unity               沙漠
│  ├─ Basement.unity             地下室
│  └─ Forest.unity               森林
├─ Prefabs/
│  ├─ PlayerRig.prefab           玩家 (視角、四把槍、HUD、記錄器、模擬視覺模型、輔助)，所有地圖共用
│  ├─ Bot.prefab                 敵人機器人
│  └─ BotSpawner.prefab          敵人生成器
├─ Data/Weapons/                 四把槍的數值 (WeaponData 資產)
├─ Images/                       地圖與武器選擇視窗的示意圖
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
      ├─ PauseMenu.cs            暫停選單 (Esc、切出視窗)
      ├─ Weapon/                 武器數值、開火與命中判定、HUD、彈道線
      ├─ Bot/                    機器人 AI、血量、命中框、生成器
      ├─ Assist/                 模擬視覺模型 (EnemyPerceptor)、平滑跟槍 (AimAssist)
      ├─ Record/                 記錄器、CSV、這次執行的資料夾與打包、zip 裡的資料說明
      └─ Test/                   測試場景專用腳本
Docs/
└─ Dataset.md                    資料集說明
```

- 程式風格：一個功能一支小 MonoBehaviour，UI 參照在 Inspector 拖入，註解使用中文。
- 滑鼠輸入的資料路徑：`RawMouseInput` 在背景執行緒收到每一筆回報就蓋上時間戳 → 每一幀開頭由 `RawMouseInputRunner` 取出 → `PlayerLook`（視角）、`HitscanWeapon`（左鍵）、`RoundRecorder`（寫入 `mouse_N.csv`）讀同一份，因此遊戲實際使用的輸入就是記錄下來的輸入。
- 機器人使用和玩家相同的 MotionCore 角色控制器，只是把輸入來源換成 AI（`BotBrain`），兩者的移動物理完全一樣。
- 各地圖裡的記錄器、模擬視覺模型、方位箭頭、血條會自動找場景裡的 `BotSpawner`，新地圖只要放入 `PlayerRig` 和 `BotSpawner` 兩個 prefab 即可。
- 修改記錄的欄位時，請同步更新 `Docs/Dataset.md` 與 `Record/DatasetReadme.cs`（打包時放進 zip 的那一份）。

### 資料位置

```
%USERPROFILE%/AppData/LocalLow/Sthkm3/MouseTrailCollector/
├─ settings.json                 StartUI 最後一次存的設定
└─ Sessions/<開始時間>/           每次執行的原始資料，打包過的資料夾裡會有 packed.txt
```

### 對第三方套件的修改

角色移動使用 MotionCore（`Assets/Character Controller/`），為了 Apex 的手感修改了其中幾個檔案，改動處都標有 `[Mouse Trail Collector 修改]`：

- `Actions/IdleState.cs`：落地時不再減速一步，修正落地卡頓。
- `PlayerController.Stance.cs`：站起前的頭頂檢查不再碰到腳下的地板，修正偶爾卡在蹲姿。
- `Actions/PlayerSlideState.cs`：滑鏟中可以跳，並保留滑鏟速度。
- `Input/Controls.inputactions`：蹲下鍵從 Ctrl 改成 Left Shift。

更新或重新匯入 MotionCore 時，請搜尋上述標記並補回修改。

## 使用的第三方素材

- MotionCore – Physics Character Controller
- Low Poly Weapons VOL.1
- Lite Rifle Pack（敵人模型與動畫）
- Mixamo（敵人的滑鏟動畫 Running Slide）
- Low Poly FPS Lite（沙漠）
- Low Poly Dungeons Lite、Low Poly Medieval Props Lite（地下室）
- Simple Nature Pack（森林）
- Lite FPS Counter（OmniSAR Technologies）
- Prototype Textures

## 相關連結

- GitHub：<https://github.com/Sthkm3/MouseTrailCollector>
- 個人網站：<https://sthkm3.org>
