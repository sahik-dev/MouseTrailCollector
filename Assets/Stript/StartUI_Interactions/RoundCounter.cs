using UnityEngine;
using TMPro;

// 顯示這次已記錄的回合數
// 自動配置 : 只顯示總進度 (不透露有無輔助) ; 自由模式 : 顯示無輔助 / 有輔助各幾回，方便貢獻者自己平衡
// 上次當機沒打包的回合會在這次關遊戲時一起打包，也一併提示
public class RoundCounter : MonoBehaviour
{
    [Header("UI 參照")]
    [Tooltip("Text (TMP)")]
    public TextMeshProUGUI counterText;

    void Start()
    {
        if (counterText == null) return;

        string text = SessionPlan.Started
            ? $"自動配置進度 : {SessionPlan.Progress} / {SessionPlan.Total} 回合"
            : $"回合數 : 無輔助 {SessionStorage.NoAssistRounds} 回, 有輔助 {SessionStorage.AssistRounds} 回";
        if (SessionPlan.Started && SessionPlan.IsComplete)
        {
            text += "\n(已完成，請直接關閉遊戲)";
        }
        if (SessionStorage.RecoveredRounds > 0)
        {
            text += $"\n(上次未打包的 {SessionStorage.RecoveredRounds} 回合會在關閉遊戲時一起打包)";
        }
        counterText.text = text;
    }
}
