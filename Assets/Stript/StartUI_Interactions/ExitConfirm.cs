using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// 按 Esc 跳出「確認退出」視窗，再按一次 Esc 或按取消就關閉
public class ExitConfirm : MonoBehaviour
{
    [Header("UI 參照")]
    [Tooltip("確認退出的視窗 (Panel)")]
    public GameObject exitPanel;

    [Tooltip("確定退出 Button")]
    public Button confirmButton;

    [Tooltip("取消 Button")]
    public Button cancelButton;

    void Start()
    {
        if (exitPanel != null)
        {
            exitPanel.SetActive(false);
        }

        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(QuitGame);
        }

        if (cancelButton != null)
        {
            cancelButton.onClick.AddListener(ClosePanel);
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && exitPanel != null)
        {
            exitPanel.SetActive(!exitPanel.activeSelf);
        }
    }

    void ClosePanel()
    {
        if (exitPanel != null)
        {
            exitPanel.SetActive(false);
        }
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        // 在編輯器裡 Application.Quit 沒有作用，改成停止播放
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
