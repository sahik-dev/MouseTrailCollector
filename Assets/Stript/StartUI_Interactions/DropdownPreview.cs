using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 通用 : Dropdown 換選項時，同步更換示意圖與介紹文字
// 地圖、武器各掛一份，圖片與文字直接在 Inspector 填 (順序要跟 Dropdown 的選項一致)
public class DropdownPreview : MonoBehaviour
{
    [Header("UI 參照")]
    [Tooltip("Dropdown")]
    public TMP_Dropdown targetDropdown;

    [Tooltip("示意圖 Image")]
    public Image previewImage;

    [Tooltip("介紹 Text (TMP)")]
    public TextMeshProUGUI introText;

    [Header("內容 (順序對應 Dropdown 選項)")]
    public Sprite[] previews;

    [TextArea(2, 5)]
    public string[] intros;

    void Start()
    {
        if (targetDropdown != null)
        {
            UpdatePreview(targetDropdown.value);

            targetDropdown.onValueChanged.AddListener(UpdatePreview);
        }
    }

    void UpdatePreview(int index)
    {
        if (previewImage != null && previews != null && index >= 0 && index < previews.Length)
        {
            previewImage.sprite = previews[index];
        }

        if (introText != null && intros != null && index >= 0 && index < intros.Length)
        {
            introText.text = intros[index];
        }
    }
}
