using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace CharacterMovement
{
    /// <summary>
    /// Binds Unity Input System actions to the character motor's <see cref="ICharacterInputSource"/>
    /// contract. Replaceable: see <see cref="PlayerController.SetInputSource"/>.
    /// </summary>
    public class InputHandler : MonoBehaviour, ICharacterInputSource
    {
        [FormerlySerializedAs("_coreAsset")]
        [Tooltip("Input Action asset holding the movement action map.")]
        [SerializeField] private InputActionAsset movementActionsAsset;

        [FormerlySerializedAs("_coreMapName")]
        [Tooltip("Name of the action map inside the asset that holds the movement actions. Must match "
                 + "exactly.")]
        [SerializeField] private string movementActionMapName = "Control";

        [FormerlySerializedAs("_extraAssets")]
        [SerializeField]
        [Tooltip("Extra action assets made available to InputExtensionModule components, such as the "
                 + "FPS add-on's weapon actions.")]
        private InputActionAsset[] extensionActionAssets = Array.Empty<InputActionAsset>();

        [Header("Action Names")]
        [SerializeField]
        [Tooltip("Name of the 2D movement action in the map above. Required.")]
        private string moveActionName = "Move";

        [SerializeField]
        [Tooltip("Name of the jump button action. Clear the field to disable jumping input.")]
        private string jumpActionName = "Jump";

        [SerializeField]
        [Tooltip("Name of the sprint modifier action. Clear the field to disable sprinting input.")]
        private string sprintActionName = "Sprint";

        [SerializeField]
        [Tooltip("Name of the walk modifier action. Clear the field to disable walking input.")]
        private string walkActionName = "Walk";

        [SerializeField]
        [Tooltip("Name of the crouch action. Clear the field to disable crouching input.")]
        private string crouchActionName = "Crouch";

        [SerializeField]
        [Tooltip("Name of the prone toggle action. Clear the field to disable prone input.")]
        private string proneActionName = "Prone";

        [SerializeField]
        [Tooltip("Name of the dash action. Clear the field to disable dashing input.")]
        private string dashActionName = "Dash";

        [SerializeField]
        [Tooltip("Logs a warning when a named action is missing from the map. Turn off if you "
                 + "deliberately ship maps without some of these actions.")]
        private bool warnOnMissingActions = true;

        public InputActionAsset CoreAsset => movementActionsAsset;
        public InputActionAsset[] AllAssets { get; private set; }

        public Vector2 MoveDirection { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsProne { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsWalking { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsJumpHeld { get; private set; }

        public event Action JumpEvent;
        public event Action DashEvent;
        public event Action CrouchEvent;
        public event Action ProneEvent;

        // The interface names are the stable contract; the *Event names above are kept so existing
        // projects that subscribe to them keep compiling.
        event Action ICharacterInputSource.JumpPerformed
        {
            add => JumpEvent += value;
            remove => JumpEvent -= value;
        }

        event Action ICharacterInputSource.DashPerformed
        {
            add => DashEvent += value;
            remove => DashEvent -= value;
        }

        event Action ICharacterInputSource.CrouchPerformed
        {
            add => CrouchEvent += value;
            remove => CrouchEvent -= value;
        }

        event Action ICharacterInputSource.PronePerformed
        {
            add => ProneEvent += value;
            remove => ProneEvent -= value;
        }

        private InputActionMap _movementActionMap;
        private InputExtensionModule[] _extensionModules;

        private readonly Dictionary<InputAction, List<Action<InputAction.CallbackContext>>> _callbackRegistry =
            new Dictionary<InputAction, List<Action<InputAction.CallbackContext>>>();

        private readonly Stack<InputMode> _inputModeStack = new Stack<InputMode>();

        private void Start()
        {
            if (!movementActionsAsset)
            {
                Debug.LogError("[InputHandler] Movement action asset is not assigned.");
                return;
            }

            List<InputActionAsset> allAssets = new List<InputActionAsset> { movementActionsAsset };
            if (extensionActionAssets != null)
            {
                foreach (InputActionAsset asset in extensionActionAssets)
                {
                    if (asset != null)
                        allAssets.Add(asset);
                }
            }

            AllAssets = allAssets.ToArray();

            _movementActionMap = movementActionsAsset.FindActionMap(movementActionMapName, throwIfNotFound: false);
            if (_movementActionMap == null)
            {
                Debug.LogError($"[InputHandler] Action map '{movementActionMapName}' not found in '{movementActionsAsset.name}'.");
                return;
            }

            RegisterActionCallbacks();
            _movementActionMap.Enable();

            _extensionModules = GetComponents<InputExtensionModule>();
            foreach (InputExtensionModule module in _extensionModules)
                module.EnableActions(AllAssets);
        }

        private void OnDestroy()
        {
            foreach (KeyValuePair<InputAction, List<Action<InputAction.CallbackContext>>> entry in _callbackRegistry)
            {
                InputAction action = entry.Key;
                foreach (Action<InputAction.CallbackContext> callback in entry.Value)
                {
                    action.started -= callback;
                    action.performed -= callback;
                    action.canceled -= callback;
                }
            }

            _movementActionMap?.Disable();
            ResetMovementState();

            if (_extensionModules == null)
                return;

            foreach (InputExtensionModule module in _extensionModules)
                module.DisableActions();
        }

        public void PushInputMode(InputMode mode)
        {
            if (mode == null)
                return;

            if (_inputModeStack.Count == 0)
                SuspendExtensions();

            _inputModeStack.Push(mode);
            mode.Activate(AllAssets ?? Array.Empty<InputActionAsset>());
            SyncCoreMovementSuspension();
        }

        public void PopInputMode(InputMode mode)
        {
            if (mode == null)
            {
                Debug.LogWarning("[InputHandler] PopInputMode called with null mode.");
                return;
            }

            if (_inputModeStack.Count == 0)
            {
                Debug.LogWarning($"[InputHandler] PopInputMode '{mode.ModeName}' but stack is empty.");
                return;
            }

            if (_inputModeStack.Peek() != mode)
            {
                Debug.LogWarning($"[InputHandler] PopInputMode '{mode.ModeName}' but top is '{_inputModeStack.Peek().ModeName}'.");
                return;
            }

            _inputModeStack.Pop();
            mode.Deactivate();
            SyncCoreMovementSuspension();

            if (_inputModeStack.Count == 0)
                ResumeExtensions();
        }

        private void SyncCoreMovementSuspension()
        {
            if (_movementActionMap == null)
                return;

            bool shouldSuspend = false;
            foreach (InputMode mode in _inputModeStack)
            {
                if (mode.SuspendsCoreMovement)
                {
                    shouldSuspend = true;
                    break;
                }
            }

            if (shouldSuspend && _movementActionMap.enabled)
            {
                _movementActionMap.Disable();
                ResetMovementState();
            }
            else if (!shouldSuspend && !_movementActionMap.enabled)
                _movementActionMap.Enable();
        }

        private void RegisterActionCallbacks()
        {
            BindAll(moveActionName, context =>
            {
                MoveDirection = context.ReadValue<Vector2>();
                IsMoving = MoveDirection.sqrMagnitude > 0.0001f;
            });

            BindAll(jumpActionName, context =>
            {
                if (context.started)
                    IsJumpHeld = true;
                else if (context.canceled)
                    IsJumpHeld = false;

                if (context.performed)
                    JumpEvent?.Invoke();
            });

            BindAll(crouchActionName, context =>
            {
                if (context.started)
                {
                    IsCrouching = true;
                    CrouchEvent?.Invoke();
                }
                else if (context.canceled)
                {
                    IsCrouching = false;
                }
            });

            BindAll(proneActionName, context =>
            {
                if (!context.performed)
                    return;

                IsProne = !IsProne;
                ProneEvent?.Invoke();
            });

            BindAll(dashActionName, context =>
            {
                if (context.performed)
                    DashEvent?.Invoke();
            });

            BindAll(walkActionName, context =>
            {
                if (context.started)
                    IsWalking = true;
                else if (context.canceled)
                    IsWalking = false;
            });

            BindAll(sprintActionName, context =>
            {
                if (context.started)
                    IsSprinting = true;
                else if (context.canceled)
                    IsSprinting = false;
            });
        }

        private void SuspendExtensions()
        {
            if (_extensionModules == null)
                return;

            foreach (InputExtensionModule module in _extensionModules)
                module.Suspend();
        }

        private void ResumeExtensions()
        {
            if (_extensionModules == null)
                return;

            foreach (InputExtensionModule module in _extensionModules)
                module.Resume();
        }

        private void BindAll(string actionName, Action<InputAction.CallbackContext> callback)
        {
            // An empty name means the project deliberately does not use that action.
            if (string.IsNullOrWhiteSpace(actionName))
                return;

            InputAction action = _movementActionMap.FindAction(actionName, throwIfNotFound: false);
            if (action == null)
            {
                if (warnOnMissingActions)
                {
                    Debug.LogWarning(
                        $"[InputHandler] Action '{actionName}' was not found in map "
                        + $"'{movementActionMapName}'. That input will do nothing. Rename it under "
                        + "Action Names, clear the field to disable it, or turn off "
                        + "Warn On Missing Actions.",
                        this);
                }

                return;
            }

            action.started += callback;
            action.performed += callback;
            action.canceled += callback;

            if (!_callbackRegistry.TryGetValue(action, out List<Action<InputAction.CallbackContext>> callbacks))
            {
                callbacks = new List<Action<InputAction.CallbackContext>>();
                _callbackRegistry[action] = callbacks;
            }

            callbacks.Add(callback);
        }

        private void ResetMovementState()
        {
            MoveDirection = Vector2.zero;
            IsMoving = false;
            IsJumpHeld = false;
            IsCrouching = false;
            IsSprinting = false;
            IsWalking = false;
        }
    }
}
