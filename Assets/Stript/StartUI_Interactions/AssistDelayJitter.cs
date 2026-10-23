using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 延遲抖動範圍 (ms) : 每次辨識的延遲在 ±N ms 內隨機，模擬視覺模型推論時間不穩
public class AssistDelayJitter : MonoBehaviour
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
            int ms = Mathf.RoundToInt(val);
            valueDisplayText.text = ms == 0 ? "延遲抖動範圍 : 無" : $"延遲抖動範圍 : ±{ms}ms";
        }
    }
}
