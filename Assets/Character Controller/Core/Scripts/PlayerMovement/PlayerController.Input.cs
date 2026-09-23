using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        [SerializeField]
        [Tooltip("Optional. A component implementing ICharacterInputSource that replaces the default "
                 + "InputHandler. Leave empty to use the InputHandler on this character.")]
        private MonoBehaviour inputSourceBehaviour;

        private ICharacterInputSource _inputSource;
        private bool _sprintToggleActive;
        private bool _sprintInputWasDown;

        /// <summary>
        /// Where the controller reads player intent from. Never null once the controller has started;
        /// falls back to an empty source so locomotion cannot throw when input is missing.
        /// </summary>
        public ICharacterInputSource InputSource => _inputSource ?? EmptyCharacterInputSource.Instance;

        /// <summary>
        /// Swaps the input source at runtime — for AI possession, cutscenes, replays or a network
        /// stream. Pass null to fall back to the serialized source or the local
        /// <see cref="InputHandler"/>.
        /// </summary>
        public void SetInputSource(ICharacterInputSource source)
        {
            if (ReferenceEquals(_inputSource, source))
                return;

            UnsubscribeFromInputSource();
            _inputSource = source ?? ResolveSerializedInputSource();
            SubscribeToInputSource();
        }

        /// <summary>
        /// The sprint input after the configured activation mode is applied, before permissions.
        /// </summary>
        public bool IsSprintInputActive =>
            SprintActivation == SprintActivationMode.Toggle ? _sprintToggleActive : InputSource.IsSprinting;

        /// <summary>
        /// Turns the raw sprint input into a held state. In toggle mode a press flips sprinting on
        /// or off, and releasing the movement stick ends it, which is what players expect from a
        /// toggle rather than sprinting again the next time they move.
        /// </summary>
        private void UpdateSprintActivation()
        {
            bool sprintInputDown = InputSource.IsSprinting;

            if (SprintActivation == SprintActivationMode.Toggle)
            {
                if (sprintInputDown && !_sprintInputWasDown)
                    _sprintToggleActive = !_sprintToggleActive;

                if (!InputSource.IsMoving || !CanSprint)
                    _sprintToggleActive = false;
            }
            else
            {
                _sprintToggleActive = false;
            }

            _sprintInputWasDown = sprintInputDown;
        }

        private void InitializeInputSource()
        {
            _inputSource = ResolveSerializedInputSource();
            SubscribeToInputSource();
        }

        private ICharacterInputSource ResolveSerializedInputSource()
        {
            if (inputSourceBehaviour is ICharacterInputSource explicitSource)
                return explicitSource;

            if (inputSourceBehaviour)
            {
                Debug.LogWarning(
                    $"[PlayerController] '{inputSourceBehaviour.GetType().Name}' on '{name}' does not implement "
                    + $"{nameof(ICharacterInputSource)} and will be ignored.",
                    this);
            }

            if (!InputHandler)
                InputHandler = GetComponent<InputHandler>() ?? gameObject.AddComponent<InputHandler>();

            return InputHandler;
        }

        private void SubscribeToInputSource()
        {
            if (_inputSource == null)
                return;

            _inputSource.JumpPerformed += OnJumpBuffered;
            _inputSource.CrouchPerformed += OnCrouch;
            _inputSource.PronePerformed += OnProne;
        }

        private void UnsubscribeFromInputSource()
        {
            if (_inputSource == null)
                return;

            _inputSource.JumpPerformed -= OnJumpBuffered;
            _inputSource.CrouchPerformed -= OnCrouch;
            _inputSource.PronePerformed -= OnProne;
        }
    }

    /// <summary>
    /// A neutral input source used when none is configured, so states can read input without
    /// null checks and a misconfigured character simply stands still instead of throwing.
    /// </summary>
    internal sealed class EmptyCharacterInputSource : ICharacterInputSource
    {
        public static readonly EmptyCharacterInputSource Instance = new EmptyCharacterInputSource();

        private EmptyCharacterInputSource()
        {
        }

        public Vector2 MoveDirection => Vector2.zero;
        public bool IsMoving => false;
        public bool IsSprinting => false;
        public bool IsWalking => false;
        public bool IsCrouching => false;
        public bool IsProne => false;
        public bool IsJumpHeld => false;

#pragma warning disable 67 // Never raised by design: this source produces no input.
        public event System.Action JumpPerformed;
        public event System.Action DashPerformed;
        public event System.Action CrouchPerformed;
        public event System.Action PronePerformed;
#pragma warning restore 67
    }
}
