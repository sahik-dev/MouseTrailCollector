using UnityEngine;
using TMPro;

// 遊戲中顯示目前回合進度 (自動配置 : 第 n / 85 回合，不顯示有無輔助 ; 自由模式 : 已記錄幾回合 ; 測試模式不顯示)
// 掛在 PlayerRig，Text 放在 HUD 上
public class RoundProgressHUD : MonoBehaviour
{
    [Header("UI 參照")]
    [Tooltip("Text (TMP)")]
    public TextMeshProUGUI progressText;

    private GameSettings settings;

    void Start()
    {
        settings = GameSettings.Load();
    }

    void Update()
    {
        if (progressText != null) progressText.text = SessionPlan.GetProgressText(settings);
    }
}
