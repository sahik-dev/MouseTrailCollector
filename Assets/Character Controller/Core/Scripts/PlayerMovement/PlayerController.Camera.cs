using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        [Header("Camera")]
        [SerializeField]
        [Tooltip("Transform movement input is interpreted relative to, so pressing forward moves "
                 + "away from the camera. Leave empty to use the main camera.")]
        private Transform mainCameraTransform;

        [SerializeField]
        [Tooltip("Re-finds the main camera at runtime if it is missing or destroyed, which keeps "
                 + "movement correct when the camera is spawned or swapped at play time.")]
        private bool autoFindMainCamera = true;

        [SerializeField, Min(0f)]
        [Tooltip("How often to re-check for the main camera, in seconds, while none is assigned.")]
        private float mainCameraRefreshInterval = 0.25f;

        [SerializeField]
        [Tooltip("Locks and hides the hardware cursor when the character starts. Turn this off if "
                 + "your game manages the cursor itself or shows menus over gameplay.")]
        private bool lockCursorOnStart = true;

        public void SetMainCameraTransform(Transform cameraTransform)
        {
            if (cameraTransform)
            {
                mainCameraTransform = cameraTransform;
                MainCameraTransform = cameraTransform;
            }
        }

        private void RefreshMainCameraReference(bool force = false)
        {
            if (MainCameraTransform && MainCameraTransform != transform)
                return;

            if (!autoFindMainCamera)
                return;

            if (!force && mainCameraRefreshInterval > 0f && Time.unscaledTime < _nextMainCameraRefreshTime)
                return;

            _nextMainCameraRefreshTime = Time.unscaledTime + mainCameraRefreshInterval;

            Camera mainCamera = SceneReferenceResolver.FindMainCameraInSameScene(this);
            if (mainCamera)
                SetMainCameraTransform(mainCamera.transform);
        }
    }
}
