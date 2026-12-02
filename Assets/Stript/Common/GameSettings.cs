using System;
using System.IO;
using UnityEngine;

// StartUI 與 InGame 共用的設定資料，存成 JSON
[Serializable]
public class GameSettings
{
    // 貢獻者
    public string contributorID = "Anonymous";

    // 一般設定 (靈敏度用 double : float 的 1.4 會存成 1.399999976，double 才會是 1.4)
    public double sensitivity = 1.0;
    public int fov = 90;

    // 輔助設定 (0 = 無輔助, 1 = 平滑跟槍)
    // 自動配置時這幾個欄位由排程每回合決定，StartUI 存的值不使用 (config 裡的是實際套用的值)
    public int assistMode = 0;
    public int assistStrength = 0; // 1~100 (%)，無輔助時為 0
    public bool disableHorizontalAssist = false;
    public bool disableVerticalAssist = false;
    public int assistDelayMs = 0;          // 模擬視覺模型的辨識延遲，無輔助時為 0
    public int assistDelayJitterMs = 0;    // 延遲抖動範圍 : 每次取樣的延遲在 ±N ms 內隨機 (模擬推論時間不穩)，無輔助時為 0

    // 本局選擇 (存名稱而不是索引，選項順序改了也不會對錯資料)
    public string map = "";    // 場景名稱，例如 "Forest"
    public string weapon = ""; // 武器名稱，例如 "M1911"
    public bool isTest = false; // 測試模式 : 不記錄資料
    public bool autoPlan = false; // 自動配置 (正式錄製) : 由 SessionPlan 安排每回合有無輔助與強度，鎖定地圖 / 武器 / FOV

    // v1.2.0 : 滑鼠 (選填，沒填是空字串 / 0) 與畫質
    public string mouseModel = "";
    public int mouseDpi = 0;        // 100~50000，0 = 沒填
    public bool lowQuality = false; // 低畫質 : 切到最低的畫質等級 (只影響畫面)

    // 系統資訊
    public int screenWidth;
    public int screenHeight;
    public int refreshRate;
    public string savedTime; // ISO 8601

    // 檔案位置 : Windows 為 %USERPROFILE%/AppData/LocalLow/<公司>/<產品>/settings.json
    public static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

    public static bool Exists => File.Exists(FilePath);

    public void Save()
    {
        File.WriteAllText(FilePath, JsonUtility.ToJson(this, true));
    }

    // 讀不到檔案就回傳預設值
    public static GameSettings Load()
    {
        if (File.Exists(FilePath))
        {
            try
            {
                return JsonUtility.FromJson<GameSettings>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"讀取設定失敗，改用預設值 : {e.Message}");
            }
        }
        return new GameSettings();
    }
}
