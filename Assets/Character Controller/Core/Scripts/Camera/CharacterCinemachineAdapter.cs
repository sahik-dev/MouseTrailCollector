using System;
using System.Reflection;
using UnityEngine;

namespace CharacterMovement
{
    [AddComponentMenu("Character Controller/Camera/Cinemachine Adapter")]
    public sealed class CharacterCinemachineAdapter : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Controller the rig follows. Found automatically when Auto Find Player is on.")]
        [SerializeField] private PlayerController playerController;
        [Tooltip("Your Cinemachine camera component. Stored as a plain Component so Core compiles without "
                 + "Cinemachine installed.")]
        [SerializeField] private Component cinemachineCamera;
        [Tooltip("Transform the Cinemachine camera follows.")]
        [SerializeField] private Transform followTarget;
        [Tooltip("Transform the Cinemachine camera looks at.")]
        [SerializeField] private Transform lookAtTarget;

        [Header("Setup")]
        [Tooltip("Searches this scene for a PlayerController when none is assigned.")]
        [SerializeField] private bool autoFindPlayer = true;
        [Tooltip("Searches this GameObject and its children for a Cinemachine camera.")]
        [SerializeField] private bool autoFindCinemachineCamera = true;
        [Tooltip("Writes the follow target onto the Cinemachine camera at startup.")]
        [SerializeField] private bool assignFollowTarget = true;
        [Tooltip("Writes the look-at target onto the Cinemachine camera at startup.")]
        [SerializeField] private bool assignLookAtTarget = true;
        [Tooltip("Tells the controller to treat this camera as the movement reference, so input stays "
                 + "camera-relative. Keep this on.")]
        [SerializeField] private bool assignPlayerCameraReference = true;
        [Tooltip("How often to re-assign the camera reference, in seconds, in case the Cinemachine brain "
                 + "swaps cameras.")]
        [SerializeField, Min(0f)] private float cameraReferenceRefreshInterval = 0.25f;

        private Camera _cachedMainCamera;
        private Transform _lastAssignedCameraTransform;
        private float _nextCameraReferenceRefreshTime;

        public PlayerController PlayerController => playerController;
        public Component CinemachineCamera => cinemachineCamera;

        public bool ValidateTargetBindings(out string message)
        {
            Component resolvedCamera = cinemachineCamera ? cinemachineCamera : autoFindCinemachineCamera ? FindCinemachineComponent() : null;
            if (!resolvedCamera)
            {
                message = "No Cinemachine camera component is assigned or discoverable on this adapter GameObject.";
                return false;
            }

            if (assignFollowTarget && !CanSetTransformMember(resolvedCamera, "Follow", "m_Follow"))
            {
                message = $"'{resolvedCamera.GetType().Name}' does not expose a writable Follow target member supported by the adapter.";
                return false;
            }

            if (assignLookAtTarget && !CanSetTransformMember(resolvedCamera, "LookAt", "m_LookAt"))
            {
                message = $"'{resolvedCamera.GetType().Name}' does not expose a writable LookAt target member supported by the adapter.";
                return false;
            }

            message = "Cinemachine target bindings are supported.";
            return true;
        }

        private void Reset()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            ApplyTargets();
            ApplyPlayerCameraReference();
        }

        private void LateUpdate()
        {
            if (cameraReferenceRefreshInterval > 0f
                && Time.unscaledTime < _nextCameraReferenceRefreshTime
                && _lastAssignedCameraTransform)
            {
                return;
            }

            ApplyPlayerCameraReference();
        }

        public bool ApplyTargets()
        {
            if (!cinemachineCamera)
                return false;

            Transform resolvedFollow = followTarget ? followTarget : playerController ? playerController.transform : null;
            Transform resolvedLookAt = lookAtTarget ? lookAtTarget : resolvedFollow;
            bool changed = false;

            if (assignFollowTarget && resolvedFollow)
                changed |= TrySetTransformMember(cinemachineCamera, "Follow", "m_Follow", resolvedFollow);

            if (assignLookAtTarget && resolvedLookAt)
                changed |= TrySetTransformMember(cinemachineCamera, "LookAt", "m_LookAt", resolvedLookAt);

            return changed;
        }

        private void ResolveReferences()
        {
            if (!playerController && autoFindPlayer)
                playerController = GetComponentInParent<PlayerController>() ?? SceneReferenceResolver.FindComponentInSameScene<PlayerController>(this);

            if (!followTarget && playerController)
                followTarget = playerController.transform;

            if (!lookAtTarget)
                lookAtTarget = followTarget;

            if (!cinemachineCamera && autoFindCinemachineCamera)
                cinemachineCamera = FindCinemachineComponent();
        }

        private void ApplyPlayerCameraReference()
        {
            if (!assignPlayerCameraReference || !playerController)
                return;

            _nextCameraReferenceRefreshTime = Time.unscaledTime + cameraReferenceRefreshInterval;
            Camera mainCamera = ResolveMainCamera();
            if (!mainCamera)
                return;

            Transform cameraTransform = mainCamera.transform;
            if (_lastAssignedCameraTransform == cameraTransform)
                return;

            playerController.SetMainCameraTransform(cameraTransform);
            _lastAssignedCameraTransform = cameraTransform;
        }

        private Camera ResolveMainCamera()
        {
            if (_cachedMainCamera)
                return _cachedMainCamera;

            _cachedMainCamera = SceneReferenceResolver.FindMainCameraInSameScene(this);
            return _cachedMainCamera;
        }

        private Component FindCinemachineComponent()
        {
            Component[] components = GetComponents<Component>();
            foreach (Component component in components)
            {
                if (component != this && IsCinemachineComponent(component))
                    return component;
            }

            Component[] children = GetComponentsInChildren<Component>(true);
            foreach (Component component in children)
            {
                if (component != this && IsCinemachineComponent(component))
                    return component;
            }

            return null;
        }

        private static bool IsCinemachineComponent(Component component)
        {
            if (!component)
                return false;

            Type type = component.GetType();
            string fullName = type.FullName ?? string.Empty;
            return fullName.StartsWith("Cinemachine.", StringComparison.Ordinal)
                || type.Name.IndexOf("Cinemachine", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool TrySetTransformMember(Component component, string propertyName, string fieldName, Transform value)
        {
            if (TryGetWritableTransformProperty(component, propertyName, out PropertyInfo property))
            {
                if (property.GetValue(component) as Transform == value)
                    return false;

                property.SetValue(component, value);
                return true;
            }

            if (TryGetWritableTransformField(component, fieldName, propertyName, out FieldInfo field))
            {
                if (field.GetValue(component) as Transform == value)
                    return false;

                field.SetValue(component, value);
                return true;
            }

            return false;
        }

        private static bool CanSetTransformMember(Component component, string propertyName, string fieldName)
        {
            return TryGetWritableTransformProperty(component, propertyName, out _)
                || TryGetWritableTransformField(component, fieldName, propertyName, out _);
        }

        private static bool TryGetWritableTransformProperty(Component component, string propertyName, out PropertyInfo property)
        {
            property = null;
            if (!component)
                return false;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            property = component.GetType().GetProperty(propertyName, flags);
            return property != null
                && property.CanWrite
                && property.PropertyType.IsAssignableFrom(typeof(Transform));
        }

        private static bool TryGetWritableTransformField(Component component, string fieldName, string fallbackFieldName, out FieldInfo field)
        {
            field = null;
            if (!component)
                return false;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = component.GetType();
            field = type.GetField(fieldName, flags) ?? type.GetField(fallbackFieldName, flags);
            return field != null
                && field.FieldType.IsAssignableFrom(typeof(Transform));
        }
    }
}
