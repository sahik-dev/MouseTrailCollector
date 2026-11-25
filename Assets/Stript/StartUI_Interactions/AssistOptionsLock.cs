using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 選「無輔助」時，把輔助相關的設定變暗、不能操作 (這些設定在無輔助時本來就不會存)
// 勾「自動配置」時，把排程會接管的選項 (輔助方式、強度、延遲、FOV 等) 也變暗
public class AssistOptionsLock : MonoBehaviour
{
    [Header("UI 參照")]
    [Tooltip("輔助方式 Dropdown")]
    public TMP_Dropdown assistDropdown;

    [Tooltip("無輔助時要變暗的物件 (Slider、Toggle、說明文字都可以拖進來)")]
    public GameObject[] targets;

    [Header("自動配置")]
    [Tooltip("自動配置 Toggle (沒接就只看輔助方式)")]
    public Toggle autoPlanToggle;

    [Tooltip("勾自動配置時要變暗的物件 (輔助方式 Dropdown、FOV Slider 等 ; 跟上面重複也沒關係)")]
    public GameObject[] autoPlanTargets;

    [Header("外觀")]
    [Tooltip("變暗時的透明度")]
    [Range(0f, 1f)] public float dimAlpha = 0.35f;

    void Start()
    {
        if (assistDropdown != null) assistDropdown.onValueChanged.AddListener(_ => Refresh());
        if (autoPlanToggle != null) autoPlanToggle.onValueChanged.AddListener(_ => Refresh());
        Refresh();
    }

    void Refresh()
    {
        bool auto = autoPlanToggle != null && autoPlanToggle.isOn;
        bool assistUsable = !auto && assistDropdown != null && assistDropdown.value != 0; // 0 = 無輔助

        SetUsable(autoPlanTargets, !auto);
        SetUsable(targets, assistUsable);
    }

    void SetUsable(GameObject[] list, bool usable)
    {
        if (list == null) return;
        foreach (GameObject target in list)
        {
            if (target == null) continue;

            // 用 CanvasGroup 一次處理整個物件 (包含子物件) : 變暗、不能操作、滑鼠事件穿過去 (拖曳時面板還是能捲動)
            CanvasGroup group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.AddComponent<CanvasGroup>();

            group.alpha = usable ? 1f : dimAlpha;
            group.interactable = usable;
            group.blocksRaycasts = usable;
        }
    }
}
