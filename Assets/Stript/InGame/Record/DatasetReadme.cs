// 自動產生 : 內容與 Docs/Dataset.md 相同，修改時請兩邊一起改 (打包資料時寫成 zip 裡的 README.md)
public static class DatasetReadme
{
    public const string Text = @"# Mouse Trail Collector 資料集說明

本資料集記錄玩家在簡化的 FPS 靶場中，追蹤並射擊移動目標時的**原始滑鼠輸入**與遊戲狀態。每一回合可能是「無輔助」（純人手），也可能是「模擬 AI 視覺外掛輔助」，用途是訓練分辨兩者的模型。

## 資料夾結構

每次執行遊戲會產生一個 zip：

```
MouseTrail_<ID>_<yyyyMMdd_HHmmss>.zip
├─ README.md          本文件
├─ config_0.json      第 0 回合的設定與摘要
├─ mouse_0.csv        第 0 回合的原始滑鼠事件
├─ frames_0.csv       第 0 回合每一幀的狀態
├─ events_0.csv       第 0 回合的離散事件
├─ config_1.json
└─ ...
```

- **一回合 = 一隻敵人**：從敵人出現開始，到敵人被擊倒為止。
- 只收錄完整打完的回合；打到一半就離開的回合不會出現。
- 同一個 zip 裡的回合，設定可能不同，因為玩家可以中途回主畫面調整，所以每一回合都有自己的 `config_N.json`。
- 測試模式不會產生資料。

## 慣例

| 項目 | 慣例 |
|---|---|
| 時間 | 秒，`Time.realtimeSinceStartupAsDouble` 時間軸（遊戲啟動後的秒數）。同一個 zip 裡的所有檔案共用這條時間軸 |
| 角度 | 度。水平往右、垂直往上為正 |
| 滑鼠位移 | 滑鼠回報的原始單位（counts），往右、往上為正 |
| 位置 / 速度 | 公尺、公尺/秒，Unity 世界座標（Y 軸朝上） |
| 螢幕座標 | 像素，相對畫面中心，往右、往上為正 |
| 布林值 | 0 / 1 |
| 小數點 | `.`（不受系統語言影響） |

**靈敏度換算**：視角角度 = 滑鼠位移 × 0.022 × 靈敏度（跟 Apex Legends / Source 引擎相同），靈敏度記錄在 config。

## `mouse_N.csv`：原始滑鼠事件

每一筆滑鼠回報一列，**不重新取樣、不等間隔**，筆數隨滑鼠回報率而定（約 1000–8000 筆/秒）。只包含玩家的手，**不含**輔助與後座力。

| 欄位 | 說明 |
|---|---|
| `t` | 事件時間戳 |
| `dx` | 水平位移（往右為正） |
| `dy` | 垂直位移（往上為正） |
| `left` | 左鍵是否按著 |

## `frames_N.csv`：每一幀的狀態

每一個渲染幀一列（約等於遊戲 FPS）。

| 分類 | 欄位 | 說明 |
|---|---|---|
| 時間 | `t` | 這一幀的時間 |
| | `dt` | 與上一幀的間隔 |
| 視角 | `yaw`、`pitch` | 滑鼠＋輔助累積的角度，不含後座力 |
| | `recoil_x`、`recoil_y` | 後座力造成的視角偏移，停火後會自動回正 |
| | `view_yaw`、`view_pitch` | 畫面實際的視角 = 前兩組相加 |
| 輸入 | `mouse_dx`、`mouse_dy` | 這一幀所有滑鼠事件的總和 |
| | `assist_dx`、`assist_dy` | 平滑跟槍這一幀加上的量（滑鼠單位） |
| | `sens_scale` | 動態靈敏度的倍率，1 = 沒有作用 |
| 玩家 | `px`、`py`、`pz` | 位置 |
| | `vx`、`vy`、`vz` | 速度 |
| | `state` | 移動狀態（MotionCore 的狀態名稱）：Idle / Moving / Jumping / Falling / Crouching / PlayerSlide（滑鏟）/ Sliding（斜坡下滑）/ Vaulting（翻越） |
| 敵人 | `bx`、`by`、`bz` | 位置 |
| | `bvx`、`bvy`、`bvz` | 速度 |
| | `bot_hp` | 剩餘血量（滿血 500） |
| 感知器真值 | `truth_detected` | 這一幀實際上能不能偵測到敵人 |
| | `truth_visible` | 敵人沒被擋住的比例（0–1） |
| | `truth_err_x`、`truth_err_y` | 準心到敵人胸口的角度誤差 |
| | `truth_screen_x`、`truth_screen_y` | 敵人胸口的螢幕座標 |
| 外掛拿到的結果 | `out_detected` | 經過取樣與延遲後，外掛手上的結果有沒有偵測到 |
| | `out_err_x`、`out_err_y` | 外掛手上的角度誤差（是擷取當時的舊畫面） |
| | `out_age_ms` | 這份結果是多久以前擷取的（毫秒），也就是外掛手上的資訊有多舊 |
| | `out_delay_ms` | 這份結果的延遲 |
| 輔助 | `assist_engaged` | 這一幀輔助有沒有作用 |
| | `assist_fov` | 輔助作用範圍半徑（度） |
| 武器 | `ammo` | 彈匣剩餘 |
| | `reloading` | 是否換彈中 |

## `events_N.csv`：離散事件

| 欄位 | 說明 |
|---|---|
| `t` | 事件時間 |
| `type` | 事件種類（見下表） |
| `key` | 按鍵名稱（只有 `key_down` / `key_up` 有） |
| `weapon` | 當下的武器 |
| `part` | 命中部位：Head / Body / Leg（只有 `hit` 有） |
| `damage` | 實際傷害（只有 `hit` 有） |
| `bot_hp` | 事件後敵人剩餘的血量 |
| `ammo` | 事件後彈匣剩餘 |

| `type` | 說明 |
|---|---|
| `round_start` | 敵人出現，回合開始 |
| `shot` | 開一槍（霰彈槍一發只記一次） |
| `hit` | 命中一次（霰彈的每顆彈丸各記一次） |
| `kill` | 敵人倒下，回合結束 |
| `reload_start` | 開始換彈 |
| `pause` / `resume` | 暫停 / 繼續。暫停期間 mouse 和 frames 不會有資料 |
| `key_down` / `key_up` | 按下 / 放開按鍵：W A S D、Space（跳）、LeftShift（蹲 / 滑鏟）、R（換彈） |

## `config_N.json`：回合設定與摘要

| 欄位 | 說明 |
|---|---|
| `contributorID` | 貢獻者 ID，匿名時為 `Anonymous` |
| `sensitivity`、`fov` | 靈敏度、FOV（以 4:3 畫面為基準的水平 FOV，跟 Apex 相同） |
| `assistMode` | 0 = 無輔助、1 = 平滑跟槍、2 = 動態靈敏度 |
| `assistStrength` | 輔助強度 1–100（無輔助時為 0） |
| `assistDelayMs`、`assistDelayJitter` | 模擬辨識延遲（ms）、是否加上 ±5ms 抖動 |
| `disableHorizontalAssist`、`disableVerticalAssist` | 是否停用水平 / 垂直方向的輔助 |
| `map`、`weapon` | 地圖、武器 |
| `screenWidth`、`screenHeight`、`refreshRate` | 解析度與螢幕刷新率 |
| `roundIndex` | 回合編號（同一次執行中由 0 往上加） |
| `startTimeLocal` | 回合開始的實際時間（ISO 8601） |
| `startTime`、`endTime`、`duration`、`pausedSeconds` | 開始與結束時間（同 CSV 的時間軸）、時長、暫停總秒數 |
| `shots`、`hits`、`mouseEvents`、`frames` | 開槍數、命中數、滑鼠事件數、幀數 |
| `recoilSeed` | 後座力隨機部分的種子 |
| `cameraVerticalFov`、`fixedDeltaTime` | 相機實際的垂直 FOV、物理更新間隔 |
| `appVersion`、`unityVersion` | 程式與 Unity 版本 |
| `savedTime`、`isTest` | StartUI 存檔的時間、是否為測試模式（資料集中一律為 false） |

## 模擬視覺模型

有輔助的回合中，輔助使用的敵人位置來自「模擬 AI 視覺模型」。它直接讀取敵人的骨架位置（完美感知器），只加上三個真實外掛本來就有的限制，**不做插值或預測**：

1. **依螢幕刷新率取樣**：外掛是擷取畫面，畫面一秒只更新刷新率那麼多次。
2. **辨識延遲**：擷取 → 辨識 → 輸出需要時間，延遲值記錄在 `assistDelayMs`。
3. **被擋住 25% 以上就偵測不到**：視覺辨識看不到被遮住的目標。

`truth_*` 是每一幀的真實狀態，`out_*` 是外掛實際拿到、拿來輔助的結果。兩者的差距就是上面三個限制造成的。

## 分析時要注意

- **後座力與玩家輸入是分開的**：`mouse_*` 只有手的動作。玩家往下拉，可能是在壓槍，也可能是在追蹤目標，要對照 `recoil_*` 來判斷。
- **輔助後的軌跡** = 玩家輸入 ＋ `assist_*`（平滑跟槍），或是玩家輸入 × `sens_scale`（動態靈敏度）。
- 每一回合的開頭通常包含「找敵人」的轉身，可以用 `truth_detected` 或螢幕座標，把「找人」和「追蹤瞄準」兩段切開。
- 移動方式接近 Apex Legends：按住 W 自動衝刺、可以滑鏟、空中可以轉向。

## 隱私

資料不含姓名或帳號等個人資訊，只有貢獻者自己填的 ID（可匿名）。只在遊戲回合中記錄，不記錄遊戲以外的任何操作。
";
}
