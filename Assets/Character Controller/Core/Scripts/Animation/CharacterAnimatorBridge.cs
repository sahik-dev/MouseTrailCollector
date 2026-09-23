using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace CharacterMovement
{
    [AddComponentMenu("Character Controller/Core/Character Animator Bridge")]
    public class CharacterAnimatorBridge : MonoBehaviour
    {
        [System.Serializable]
        public class StanceChangedEvent : UnityEvent<PlayerStance, PlayerStance>
        {
        }

        [Header("References")]
        [Tooltip("Controller to read state from. Found on this GameObject if left empty.")]
        [SerializeField] private PlayerController playerController;
        [Tooltip("Animator to drive. Searched for in children if left empty.")]
        [SerializeField] private Animator animator;
        [Tooltip("Asset mapping controller state to your Animator's parameter names.")]
        [SerializeField] private CharacterAnimatorParameters parameters;

        [Header("Tuning")]
        [Tooltip("Smoothing applied to float parameters, in seconds. 0 writes raw values.")]
        [SerializeField, Min(0f)] private float floatDampTime = 0.08f;
        [Header("Events")]
        [Tooltip("Raised when a jump launches.")]
        [SerializeField] private UnityEvent jumpStarted;
        [Tooltip("Raised on touchdown.")]
        [SerializeField] private UnityEvent landed;
        [Tooltip("Raised when a slide begins.")]
        [SerializeField] private UnityEvent slideStarted;
        [Tooltip("Raised when a slide ends.")]
        [SerializeField] private UnityEvent slideEnded;
        [Tooltip("Raised when a vault begins.")]
        [SerializeField] private UnityEvent vaultStarted;
        [Tooltip("Raised when a vault ends.")]
        [SerializeField] private UnityEvent vaultEnded;
        [Tooltip("Raised when an add-on module reports a mantle starting.")]
        [SerializeField] private UnityEvent mantleStarted;
        [Tooltip("Raised when an add-on module reports a mantle ending.")]
        [SerializeField] private UnityEvent mantleEnded;
        [Tooltip("Raised when the stance changes, with the previous and new stance.")]
        [SerializeField] private StanceChangedEvent stanceChanged;

        private readonly Dictionary<int, AnimatorControllerParameterType> _availableParameters =
            new Dictionary<int, AnimatorControllerParameterType>();

        public PlayerController PlayerController => playerController;
        public Animator Animator => animator;
        public CharacterAnimatorParameters Parameters => parameters;
        public UnityEvent JumpStarted => jumpStarted;
        public UnityEvent Landed => landed;
        public UnityEvent SlideStarted => slideStarted;
        public UnityEvent SlideEnded => slideEnded;
        public UnityEvent VaultStarted => vaultStarted;
        public UnityEvent VaultEnded => vaultEnded;
        public UnityEvent MantleStarted => mantleStarted;
        public UnityEvent MantleEnded => mantleEnded;
        public StanceChangedEvent StanceChanged => stanceChanged;

        private void Reset()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            CacheAnimatorParameters();
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnValidate()
        {
            floatDampTime = Mathf.Max(0f, floatDampTime);
        }

        private void Update()
        {
            if (!playerController || !animator || !parameters)
                return;

            float deltaTime = Time.deltaTime;
            Vector3 velocity = playerController.RigidBody ? playerController.RigidBody.linearVelocity : Vector3.zero;
            Vector3 planarVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            Vector2 moveInput = playerController.InputSource.MoveDirection;
            LocomotionState movementState = playerController.MovementState;

            TrySetFloat(parameters.Speed, velocity.magnitude, deltaTime);
            float planarSpeed = planarVelocity.magnitude;
            TrySetFloat(parameters.PlanarSpeed, planarSpeed, deltaTime);
            TrySetFloat(parameters.NormalizedSpeed, ResolveNormalizedSpeed(planarSpeed), deltaTime);
            TrySetFloat(parameters.Forward, moveInput.y, deltaTime);
            TrySetFloat(parameters.Strafe, moveInput.x, deltaTime);
            TrySetBool(parameters.IsGrounded, playerController.IsGrounded());
            TrySetBool(parameters.IsFalling, movementState == LocomotionState.Falling);
            TrySetBool(parameters.IsJumping, movementState == LocomotionState.Jumping);
            TrySetBool(parameters.IsSprinting, playerController.IsSprintRequested);
            TrySetBool(parameters.IsCrouching, playerController.CurrentStance == PlayerStance.Crouching);
            TrySetBool(parameters.IsProne, playerController.CurrentStance == PlayerStance.Prone);
            TrySetBool(parameters.IsSliding, movementState == LocomotionState.Sliding);
            TrySetInt(parameters.Stance, (int)playerController.CurrentStance);
            TrySetInt(parameters.MovementState, (int)PlayerController.ToAnimationState(movementState));
        }

        /// <summary>
        /// Planar speed as a 0-1 fraction of the character's top speed, for blend trees.
        /// </summary>
        private float ResolveNormalizedSpeed(float planarSpeed)
        {
            float topSpeed = Mathf.Max(playerController.SprintSpeed, playerController.Speed);
            return topSpeed > 0.0001f ? Mathf.Clamp01(planarSpeed / topSpeed) : 0f;
        }

        public void RefreshAnimatorParameterCache()
        {
            CacheAnimatorParameters();
        }

        private void ResolveReferences()
        {
            if (!playerController)
                playerController = GetComponent<PlayerController>();

            if (!animator)
            {
                if (playerController && playerController.PlayerAnimator)
                    animator = playerController.PlayerAnimator;
                else
                    animator = GetComponentInChildren<Animator>();
            }
        }

        private void Subscribe()
        {
            if (!playerController)
                return;

            playerController.JumpStarted += OnJumpStarted;
            playerController.Landed += OnLanded;
            playerController.SlideStarted += OnSlideStarted;
            playerController.SlideEnded += OnSlideEnded;
            playerController.VaultStarted += OnVaultStarted;
            playerController.VaultEnded += OnVaultEnded;
            playerController.MantleStarted += OnMantleStarted;
            playerController.MantleEnded += OnMantleEnded;
            playerController.StanceChanged += OnStanceChanged;
        }

        private void Unsubscribe()
        {
            if (!playerController)
                return;

            playerController.JumpStarted -= OnJumpStarted;
            playerController.Landed -= OnLanded;
            playerController.SlideStarted -= OnSlideStarted;
            playerController.SlideEnded -= OnSlideEnded;
            playerController.VaultStarted -= OnVaultStarted;
            playerController.VaultEnded -= OnVaultEnded;
            playerController.MantleStarted -= OnMantleStarted;
            playerController.MantleEnded -= OnMantleEnded;
            playerController.StanceChanged -= OnStanceChanged;
        }

        private void CacheAnimatorParameters()
        {
            _availableParameters.Clear();
            if (!animator)
                return;

            AnimatorControllerParameter[] animatorParameters = animator.parameters;
            for (int i = 0; i < animatorParameters.Length; i++)
            {
                AnimatorControllerParameter parameter = animatorParameters[i];
                _availableParameters[parameter.nameHash] = parameter.type;
            }
        }

        private void TrySetFloat(string parameterName, float value, float deltaTime)
        {
            if (!TryGetParameter(parameterName, AnimatorControllerParameterType.Float, out int hash))
                return;

            if (floatDampTime > 0f)
                animator.SetFloat(hash, value, floatDampTime, deltaTime);
            else
                animator.SetFloat(hash, value);
        }

        private void TrySetBool(string parameterName, bool value)
        {
            if (TryGetParameter(parameterName, AnimatorControllerParameterType.Bool, out int hash))
                animator.SetBool(hash, value);
        }

        private void TrySetInt(string parameterName, int value)
        {
            if (TryGetParameter(parameterName, AnimatorControllerParameterType.Int, out int hash))
                animator.SetInteger(hash, value);
        }

        private void TrySetTrigger(string parameterName)
        {
            if (TryGetParameter(parameterName, AnimatorControllerParameterType.Trigger, out int hash))
                animator.SetTrigger(hash);
        }

        private bool TryGetParameter(string parameterName, AnimatorControllerParameterType expectedType, out int hash)
        {
            hash = 0;
            if (string.IsNullOrWhiteSpace(parameterName) || !animator)
                return false;

            hash = Animator.StringToHash(parameterName);
            return _availableParameters.TryGetValue(hash, out AnimatorControllerParameterType actualType)
                && actualType == expectedType;
        }

        private void OnJumpStarted()
        {
            TrySetTrigger(parameters ? parameters.JumpStarted : null);
            jumpStarted?.Invoke();
        }

        private void OnLanded()
        {
            TrySetTrigger(parameters ? parameters.Landed : null);
            landed?.Invoke();
        }

        private void OnSlideStarted()
        {
            TrySetTrigger(parameters ? parameters.SlideStarted : null);
            slideStarted?.Invoke();
        }

        private void OnSlideEnded()
        {
            TrySetTrigger(parameters ? parameters.SlideEnded : null);
            slideEnded?.Invoke();
        }

        private void OnVaultStarted()
        {
            TrySetTrigger(parameters ? parameters.VaultStarted : null);
            vaultStarted?.Invoke();
        }

        private void OnVaultEnded()
        {
            TrySetTrigger(parameters ? parameters.VaultEnded : null);
            vaultEnded?.Invoke();
        }

        private void OnMantleStarted()
        {
            TrySetTrigger(parameters ? parameters.MantleStarted : null);
            mantleStarted?.Invoke();
        }

        private void OnMantleEnded()
        {
            TrySetTrigger(parameters ? parameters.MantleEnded : null);
            mantleEnded?.Invoke();
        }

        private void OnStanceChanged(PlayerStance previousStance, PlayerStance nextStance)
        {
            stanceChanged?.Invoke(previousStance, nextStance);
        }

    }
}
