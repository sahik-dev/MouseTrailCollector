# Mouse Trail Collector

收集 FPS 瞄準軌跡的資料蒐集器。記錄「人手瞄準」與「模擬 AI 視覺外掛輔助瞄準」的原始滑鼠軌跡，用來訓練能辨識 AI 視覺型外掛的模型。

![StartUI 畫面](png/001.png)

> 目前版本 **v1.2.1**（Windows），正在收集資料中。武器、地圖、各項設定與專案結構的詳細說明請看 **[完整說明（Full_README.md）](Full_README.md)**。

## 給貢獻者

1. 下載並解壓縮後執行 `MouseTrailCollector.exe`。若跳出「Windows 已保護您的電腦」，按「**其他資訊 → 仍要執行**」（程式沒有數位簽章，原始碼都在這個 repo）。
2. 閱讀右側資訊並勾選同意書，填好 ID 與靈敏度（滑鼠型號與 DPI 選填，不知道可以留白），確認「**自動配置**」有勾選，按「**開始**」直接進入遊戲。電腦比較吃力的話可以勾「**低畫質**」。
3. 每打倒一隻敵人會自動存一回合，畫面會顯示進度，全部共 53 回合（預估 6–12 分鐘）。有無輔助由程式隨機安排，**準心是綠色**代表這一回合有輔助。請一次打完，關閉遊戲後再開會重新開始。
4. 畫面顯示完成後**直接關閉遊戲**，把桌面上的 `MouseTrail_<ID>_<日期時間>.zip` 傳到 Discord 就完成了。

| 按鍵 | 動作 |
|---|---|
| WASD / 滑鼠 | 移動（前進時自動奔跑）/ 瞄準 |
| 左鍵 / R | 開槍 / 換彈 |
| Space / Left Shift / Z | 跳躍 / 蹲下、滑鏟 / 趴下 |
| Esc | 暫停（切出遊戲視窗也會自動暫停） |

**隱私**：只在遊戲回合中記錄滑鼠移動、開槍命中、雙方的位置與 StartUI 上的設定（包含選填的滑鼠型號與 DPI），不記錄鍵盤按鍵與遊戲外的任何操作。資料只存在你的電腦，不會自動上傳；zip 可以先打開確認內容。想撤回資料請在 Discord 聯絡我們。

## 資料

每打倒一隻敵人算一回合，每回合產生 `config_N.json`（設定與摘要）、`mouse_N.csv`（每一筆原始滑鼠回報，各自帶有到達時間）、`frames_N.csv`（每一幀的視角、輔助量、雙方位置、模擬視覺模型的結果）、`events_N.csv`（開槍、命中、換彈、暫停等事件）。

欄位、單位與時間精度見 **[資料集說明（Docs/Dataset.md）](Docs/Dataset.md)**。

**第一階段初步結果**：用同樣的方法，保留每一筆原始回報比只看每幀加總更容易抓到輔助（誤判率 1% 時偵測率 0.91 對 0.57）。詳見[完整說明](Full_README.md#第一階段初步結果)。

**模擬視覺模型**：直接讀取敵人位置（完美感知器），只加上真實外掛本來就有的三個限制，不做插值或預測：取樣率有上限（自動配置為每一幀、自由模式為螢幕刷新率）、辨識延遲（可加抖動）、敵人被擋住 25% 以上就偵測不到。輔助方式為平滑跟槍（敵人在準心周圍 15° 內時，依強度把準心往敵人胸口拉）。

**遊戲內容**：三張地圖（沙漠、地下室、森林）與四把對應 Apex Legends 手感與數值的槍（M1911 / AK74 / Uzi / Benelli M4 ↔ P2020 / 平行步槍 / C.A.R. / 和平使者），靈敏度與 FOV 的換算也與 Apex 相同。

## 給開發者

- Unity **6000.5.8f1**、URP、Input System；目前只支援 Windows（滑鼠使用 Win32 Raw Input）。
- 開啟 `Assets/Scenes/StartUI.unity` 按 Play；按「測試」進入測試場景（可用 1 ~ 4 切槍，不記錄資料）。
- 主要程式在 `Assets/Stript/`：`Common/`（設定、Raw Input）、`StartUI_Interactions/`、`InGame/`（視角、武器 `Weapon/`、機器人 `Bot/`、模擬視覺模型與輔助 `Assist/`、記錄器 `Record/`）。一個功能一支小 MonoBehaviour，註解使用中文。
- 修改記錄的欄位時，請同步更新 `Docs/Dataset.md` 與 `Record/DatasetReadme.cs`（打包進 zip 的那一份）。
- 出包前先 commit 所有改動，`Editor/BuildIdWriter.cs` 會把 commit 短碼寫進 config 的 `buildId`（工作區不乾淨會加 `-dirty`）；tag 要打在實際出包的那個 commit。
- 正式錄製的協定常數都在 `Common/SessionPlan.cs`。
- 資料位置：`%USERPROFILE%/AppData/LocalLow/Sahik/MouseTrailCollector/`。
- 角色移動使用 MotionCore，其中幾個檔案為了 Apex 手感做了修改，改動處都標有 `[Mouse Trail Collector 修改]`（`IdleState.cs`、`PlayerController.Stance.cs`、`PlayerSlideState.cs`、`Controls.inputactions`），更新 MotionCore 時請補回。

## 第三方素材

MotionCore – Physics Character Controller、Low Poly Weapons VOL.1、Lite Rifle Pack、Mixamo（Running Slide）、Low Poly FPS Lite、Low Poly Dungeons Lite、Low Poly Medieval Props Lite、Simple Nature Pack、Lite FPS Counter（OmniSAR Technologies）、Prototype Textures

## 連結

GitHub：<https://github.com/sahik-dev/MouseTrailCollector> ・ 個人網站：<https://sahik.dev>
