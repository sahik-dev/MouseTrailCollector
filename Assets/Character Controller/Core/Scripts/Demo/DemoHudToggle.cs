using UnityEngine;

namespace CharacterMovement
{
    /// <summary>
    /// Toggles the demo HUD and the controller's debug overlay. Demo helper; not part of the
    /// character motor.
    /// </summary>
    [AddComponentMenu("Character Controller/Core/Demo HUD Toggle")]
    public sealed class DemoHudToggle : MonoBehaviour
    {
        [Tooltip("Controller the rig follows. Found automatically when Auto Find Player is on.")]
        [SerializeField] private PlayerController playerController;
        [Tooltip("Canvas shown and hidden by the toggle key. Found by name if left empty.")]
        [SerializeField] private Canvas hudCanvas;
        [Tooltip("Key that shows and hides the demo HUD and the controller's debug overlay.")]
        [SerializeField] private KeyCode toggleKey = KeyCode.F1;
        [Tooltip("Whether the HUD starts visible.")]
        [SerializeField] private bool visible = true;

        private GUIStyle _hintStyle;

        private void Awake()
        {
            ResolveReferences();
            ApplyVisibility();
        }

        private void Update()
        {
            if (!InputSystemKeyCodeUtility.WasPressedThisFrame(toggleKey))
                return;

            visible = !visible;
            ApplyVisibility();
        }

        private void OnGUI()
        {
            if (!visible)
                return;

            EnsureHintStyle();
            const float width = 210f;
            const float height = 32f;
            GUI.Box(
                new Rect(Screen.width - width - 16f, Screen.height - height - 16f, width, height),
                "F1 - Hide HUD / debug",
                _hintStyle);
        }

        private void ResolveReferences()
        {
            if (!playerController)
                playerController = GetComponent<PlayerController>() ?? SceneReferenceResolver.FindComponentInSameScene<PlayerController>(this);

            if (!hudCanvas)
                hudCanvas = FindNamedCanvas("HUD_Canvas");
        }

        private Canvas FindNamedCanvas(string canvasName)
        {
            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
                return null;

            GameObject[] roots = gameObject.scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Canvas[] canvases = roots[i].GetComponentsInChildren<Canvas>(true);
                for (int j = 0; j < canvases.Length; j++)
                {
                    if (canvases[j] && canvases[j].name == canvasName)
                        return canvases[j];
                }
            }

            return null;
        }

        private void ApplyVisibility()
        {
            if (!playerController || !hudCanvas)
                ResolveReferences();

            if (playerController)
                playerController.SetDebugOverlayVisible(visible);

            if (hudCanvas)
                hudCanvas.enabled = visible;
        }

        private void EnsureHintStyle()
        {
            if (_hintStyle != null)
                return;

            _hintStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                normal = { textColor = Color.white },
                padding = new RectOffset(8, 8, 6, 6)
            };
        }
    }
}
