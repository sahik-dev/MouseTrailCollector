using UnityEngine;
using UnityEngine.UI;

// 這一回合有開輔助時，準心變色 (只表示有沒有開，不透露強度) ; 機器人倒下到下一隻出現之間恢復原色
// 掛在 HUD 的 Crosshair 上，底下的 Image 會自動找到
public class CrosshairAssistColor : MonoBehaviour
{
    [Header("顏色")]
    [Tooltip("有輔助的回合")]
    public Color assistColor = Color.green;

    [Tooltip("無輔助的回合")]
    public Color normalColor = Color.white;

    private BotSpawner spawner;
    private Graphic[] graphics;

    void Start()
    {
        spawner = BotSpawner.FindInScene(null);
        graphics = GetComponentsInChildren<Graphic>(true);
    }

    void LateUpdate()
    {
        bool assisted = spawner != null && spawner.CurrentBot != null && spawner.CurrentCondition.assistMode != 0;
        Color color = assisted ? assistColor : normalColor;
        foreach (Graphic g in graphics)
        {
            if (g.color != color) g.color = color;
        }
    }
}
