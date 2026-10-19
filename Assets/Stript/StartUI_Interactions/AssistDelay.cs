using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 模擬視覺模型從擷取畫面到輸出的延遲 (ms)
public class AssistDelay : MonoBehaviour
{
    [Header("UI 參照")]
    [Tooltip("Slider")]
    public Slider targetSlider;

    [Tooltip("Text (TMP)")]
    public TextMeshProUGUI valueDisplayText;

    void Start()
    {
        if (targetSlider != null)
        {
            targetSlider.wholeNumbers = true; // 每 1ms 一個階梯

            UpdateDisplayText(targetSlider.value);

            targetSlider.onValueChanged.AddListener(UpdateDisplayText);
        }
    }

    void UpdateDisplayText(float val)
    {
        if (valueDisplayText != null)
        {
            valueDisplayText.text = $"模型辨識延遲 : {Mathf.RoundToInt(val)}ms";
        }
    }
}
