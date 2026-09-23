using System;
using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        [SerializeField, Min(0f)]
        [Tooltip("Planar speed above which the character counts as moving, for StartedMoving / "
                 + "StoppedMoving. Raise it if idle physics jitter triggers footsteps.")]
        private float movementEventSpeedThreshold = 0.15f;

        /// <summary>
        /// Planar speed above which the character counts as moving for
        /// <see cref="StartedMoving"/> and <see cref="StoppedMoving"/>.
        /// </summary>
        public float MovementEventSpeedThreshold
        {
            get => movementEventSpeedThreshold;
            private set => movementEventSpeedThreshold = value;
        }

        private LocomotionState _movementState = LocomotionState.None;
        private bool _wasGrounded;
        private bool _wasMoving;
        private bool _wasSprinting;
        private bool _wasCrouching;
        private bool _hasObservedFirstFrame;

        /// <summary>
        /// The current locomotion state as a stable enum. Prefer this over inspecting
        /// <see cref="StateController.CurrentState"/>, whose concrete types are internal detail.
        /// </summary>
        public LocomotionState MovementState => _movementState;

        /// <summary>Full rigidbody velocity in world space.</summary>
        public Vector3 CurrentVelocity => RigidBody ? RigidBody.linearVelocity : Vector3.zero;

        /// <summary>Horizontal velocity with the vertical component removed.</summary>
        public Vector3 PlanarVelocity => Vector3.ProjectOnPlane(CurrentVelocity, Vector3.up);

        /// <summary>Vertical velocity. Negative while falling.</summary>
        public float VerticalVelocity => RigidBody ? RigidBody.linearVelocity.y : 0f;

        /// <summary>
        /// Normal of the surface under the character, or <see cref="Vector3.up"/> when airborne.
        /// </summary>
        public Vector3 GroundNormal =>
            TryGetCurrentSurfaceHit(out RaycastHit hit) ? hit.normal : Vector3.up;

        /// <summary>Angle in degrees between the supporting surface and world up. Zero when airborne.</summary>
        public float GroundAngle =>
            TryGetCurrentSurfaceHit(out RaycastHit hit) ? Vector3.Angle(hit.normal, Vector3.up) : 0f;

        /// <summary>True when the supporting surface is within the configured slope limits.</summary>
        public bool IsOnWalkableGround =>
            TryGetCurrentSurfaceHit(out RaycastHit hit) && IsSurfaceWalkable(hit);

        /// <summary>True while the character is in an airborne locomotion state.</summary>
        public bool IsAirborne =>
            _movementState == LocomotionState.Jumping || _movementState == LocomotionState.Falling;

        /// <summary>Raised when the locomotion state changes, with the previous and new state.</summary>
        public event Action<LocomotionState, LocomotionState> MovementStateChanged;

        /// <summary>Raised when the character regains ground contact.</summary>
        public event Action Grounded;

        /// <summary>Raised when the character loses ground contact, by jumping or walking off an edge.</summary>
        public event Action LeftGround;

        /// <summary>Raised when planar speed rises above the movement threshold.</summary>
        public event Action StartedMoving;

        /// <summary>Raised when planar speed drops below the movement threshold.</summary>
        public event Action StoppedMoving;

        /// <summary>Raised when sprinting begins. Does not fire while sprint is blocked by a modifier.</summary>
        public event Action SprintStarted;

        /// <summary>Raised when sprinting ends.</summary>
        public event Action SprintEnded;

        /// <summary>Raised when the character enters the crouch stance.</summary>
        public event Action CrouchStarted;

        /// <summary>Raised when the character leaves the crouch stance.</summary>
        public event Action CrouchEnded;

        /// <summary>
        /// Recomputes the observable state and raises any edge events. Runs once per frame from the
        /// controller's update; exposed so tests and tooling can force a refresh.
        /// </summary>
        public void RefreshObservableState()
        {
            LocomotionState nextState = ResolveLocomotionState();
            if (nextState != _movementState)
            {
                LocomotionState previousState = _movementState;
                _movementState = nextState;
                MovementStateChanged?.Invoke(previousState, nextState);
            }

            bool isGrounded = _groundProbingEnabled && IsGrounded();
            bool isMoving = PlanarVelocity.sqrMagnitude
                            > movementEventSpeedThreshold * movementEventSpeedThreshold;
            bool isSprinting = IsSprintRequested && isMoving;
            bool isCrouching = CurrentStance == PlayerStance.Crouching;

            // The first frame establishes a baseline instead of reporting every state as a change.
            if (!_hasObservedFirstFrame)
            {
                _hasObservedFirstFrame = true;
                _wasGrounded = isGrounded;
                _wasMoving = isMoving;
                _wasSprinting = isSprinting;
                _wasCrouching = isCrouching;
                return;
            }

            if (isGrounded != _wasGrounded)
            {
                _wasGrounded = isGrounded;
                if (isGrounded)
                    Grounded?.Invoke();
                else
                    LeftGround?.Invoke();
            }

            if (isMoving != _wasMoving)
            {
                _wasMoving = isMoving;
                if (isMoving)
                    StartedMoving?.Invoke();
                else
                    StoppedMoving?.Invoke();
            }

            if (isSprinting != _wasSprinting)
            {
                _wasSprinting = isSprinting;
                if (isSprinting)
                    SprintStarted?.Invoke();
                else
                    SprintEnded?.Invoke();
            }

            if (isCrouching != _wasCrouching)
            {
                _wasCrouching = isCrouching;
                if (isCrouching)
                    CrouchStarted?.Invoke();
                else
                    CrouchEnded?.Invoke();
            }
        }

        /// <summary>
        /// The single place locomotion state is derived from. The animation and speed-mode enums are
        /// projections of this, so all three can never disagree.
        /// </summary>
        private LocomotionState ResolveLocomotionState()
        {
            State state = CurrentState;
            if (state == null)
                return LocomotionState.None;

            if (state is VaultingState) return LocomotionState.Vaulting;
            if (state is DashingState) return LocomotionState.Dashing;
            if (state is PlayerSlideState || state is SlidingState) return LocomotionState.Sliding;
            if (state is JumpingState) return LocomotionState.Jumping;
            if (state is FallingState) return LocomotionState.Falling;
            if (state is ICharacterParkourState) return LocomotionState.Custom;

            if (CurrentStance == PlayerStance.Prone) return LocomotionState.Prone;
            if (CurrentStance == PlayerStance.Crouching) return LocomotionState.Crouching;

            if (!CanMove || !InputSource.IsMoving) return LocomotionState.Idle;
            if (IsSprintRequested) return LocomotionState.Sprinting;
            if (IsWalkRequested) return LocomotionState.Walking;
            return LocomotionState.Running;
        }

        /// <summary>Projects a locomotion state onto the coarser speed-mode enum.</summary>
        public static CharacterSpeedMode ToSpeedMode(LocomotionState state)
        {
            switch (state)
            {
                case LocomotionState.Walking: return CharacterSpeedMode.Walk;
                case LocomotionState.Running: return CharacterSpeedMode.Run;
                case LocomotionState.Sprinting: return CharacterSpeedMode.Sprint;
                case LocomotionState.Crouching: return CharacterSpeedMode.Crouch;
                case LocomotionState.Prone: return CharacterSpeedMode.Prone;
                case LocomotionState.Jumping:
                case LocomotionState.Falling: return CharacterSpeedMode.Air;
                case LocomotionState.Sliding: return CharacterSpeedMode.Slide;
                case LocomotionState.Dashing: return CharacterSpeedMode.Dash;
                case LocomotionState.Vaulting: return CharacterSpeedMode.Vault;
                case LocomotionState.Custom: return CharacterSpeedMode.Parkour;
                default: return CharacterSpeedMode.Idle;
            }
        }

        /// <summary>Projects a locomotion state onto the animator's state enum.</summary>
        public static CharacterAnimationState ToAnimationState(LocomotionState state)
        {
            switch (state)
            {
                case LocomotionState.Idle: return CharacterAnimationState.Idle;
                case LocomotionState.Walking:
                case LocomotionState.Running:
                case LocomotionState.Sprinting: return CharacterAnimationState.Moving;
                case LocomotionState.Crouching: return CharacterAnimationState.Crouching;
                case LocomotionState.Prone: return CharacterAnimationState.Prone;
                case LocomotionState.Jumping: return CharacterAnimationState.Jumping;
                case LocomotionState.Falling: return CharacterAnimationState.Falling;
                case LocomotionState.Sliding: return CharacterAnimationState.Sliding;
                case LocomotionState.Dashing: return CharacterAnimationState.Dashing;
                case LocomotionState.Vaulting: return CharacterAnimationState.Vaulting;
                case LocomotionState.Custom: return CharacterAnimationState.Parkour;
                default: return CharacterAnimationState.None;
            }
        }
    }
}
