using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _parkourBufferTimer;
        private float _jumpGraceTimer;
        private bool _jumpCutArmed;

        public bool IsCoyoteTimeActive => _coyoteTimer > 0f;
        public bool HasBufferedJumpIntent => _jumpBufferTimer > 0f;
        public bool HasBufferedParkourIntent => _parkourBufferTimer > 0f;

        /// <summary>
        /// True for the few physics steps right after a jump launch. While it lasts the ground
        /// stick, the ground snap and the coyote refresh stay off so the launch velocity survives
        /// the frames where the capsule is still inside the ground probe range.
        /// </summary>
        public bool IsJumpGraceActive => _jumpGraceTimer > 0f;

        public void NotifyMantleStarted() => MantleStarted?.Invoke();

        public void NotifyMantleEnded() => MantleEnded?.Invoke();

        public void NotifyExternalVaultStarted() => VaultStarted?.Invoke();

        public void NotifyExternalVaultEnded() => VaultEnded?.Invoke();

        public bool CanStartJump()
        {
            return CanMove
                && IsCapabilityAllowed(MovementCapability.Jump)
                && !IsJumpGraceActive
                && CurrentStance == PlayerStance.Standing
                && (IsGrounded() || IsCoyoteTimeActive);
        }

        /// <summary>
        /// Applies the launch velocity. Returns false when the jump could not be started so
        /// callers never leave the character in an airborne state that never left the ground.
        /// </summary>
        public bool Jump(float jumpForce)
        {
            if (!CanStartJump())
                return false;

            _coyoteTimer = 0f;
            _jumpCutArmed = InputSource.IsJumpHeld;
            _jumpGraceTimer = Mathf.Max(JumpGraceDuration, Time.fixedDeltaTime * 3f);
            _groundStickSuppressionTimer = Mathf.Max(_groundStickSuppressionTimer, _jumpGraceTimer);
            ClearBufferedInputs();
            InvalidateGroundProbeCache();
            Vector3 velocity = RigidBody.linearVelocity;
            velocity.y = Mathf.Max(0f, jumpForce);
            RigidBody.linearVelocity = velocity;
            return true;
        }

        public void BufferJumpIntent()
        {
            _jumpBufferTimer = Mathf.Max(0f, JumpBufferTime);
        }

        public void BufferParkourIntent()
        {
            _parkourBufferTimer = Mathf.Max(0f, ParkourBufferTime);
        }

        public bool TryConsumeBufferedJumpIntent()
        {
            if (_jumpBufferTimer <= 0f)
                return false;

            _jumpBufferTimer = 0f;
            return true;
        }

        public bool TryConsumeBufferedParkourIntent()
        {
            if (_parkourBufferTimer <= 0f)
                return false;

            _parkourBufferTimer = 0f;
            return true;
        }

        public void ClearBufferedInputs()
        {
            _jumpBufferTimer = 0f;
            _parkourBufferTimer = 0f;
        }

        public bool TryConsumeBufferedJump()
        {
            if (_jumpBufferTimer <= 0f)
                return false;

            if (_parkourBufferTimer > 0f && TryStartVault())
            {
                ClearBufferedInputs();
                return true;
            }

            if (!CanStartJump())
                return false;

            ClearBufferedInputs();
            SwitchState(new JumpingState(this));
            return true;
        }

        private void TickBufferedInputs(float deltaTime)
        {
            if (_jumpBufferTimer > 0f)
                _jumpBufferTimer -= deltaTime;
            if (_parkourBufferTimer > 0f)
                _parkourBufferTimer -= deltaTime;
        }

        /// <summary>
        /// Trims the rest of the jump when the player lets go early, giving tap-versus-hold height
        /// control. Only armed for jumps that actually started from a held button, so a scripted
        /// <see cref="TryJump"/> or a buffered landing jump still reaches full height.
        /// </summary>
        private void ApplyVariableJumpHeight()
        {
            if (!_jumpCutArmed)
                return;

            float verticalVelocity = RigidBody.linearVelocity.y;
            if (verticalVelocity <= 0f)
            {
                _jumpCutArmed = false;
                return;
            }

            if (!VariableJumpHeight || InputSource.IsJumpHeld)
                return;

            _jumpCutArmed = false;
            RigidBody.linearVelocity = new Vector3(
                RigidBody.linearVelocity.x,
                verticalVelocity * Mathf.Clamp01(JumpCutMultiplier),
                RigidBody.linearVelocity.z);
        }

        /// <summary>
        /// Adds extra downward acceleration while falling so descents feel weightier than ascents.
        /// </summary>
        private void ApplyFallGravity(float deltaTime)
        {
            if (FallGravityMultiplier <= 1f || !RigidBody || !RigidBody.useGravity)
                return;

            if (RigidBody.linearVelocity.y >= 0f)
                return;

            RigidBody.AddForce(
                Physics.gravity * (GravityScale * (FallGravityMultiplier - 1f)),
                ForceMode.Acceleration);
        }

        private void TickJumpGrace(float deltaTime)
        {
            if (_jumpGraceTimer > 0f)
                _jumpGraceTimer = Mathf.Max(0f, _jumpGraceTimer - deltaTime);
        }

        private void UpdateCoyoteTimer(float deltaTime)
        {
            if (_groundProbingEnabled)
            {
                bool isGrounded = IsGrounded();
                _debugLastIsGrounded = isGrounded;
                if (isGrounded && !IsJumpGraceActive)
                    _coyoteTimer = CoyoteTime;
                else
                    _coyoteTimer -= deltaTime;

                return;
            }

            _debugLastIsGrounded = false;
            _debugHasSurfaceHit = false;
            _debugSupplementaryRayCount = 0;
            _coyoteTimer = 0f;
        }

        private void OnJumpBuffered()
        {
            BufferJumpIntent();
            BufferParkourIntent();
        }

        private void OnMovementStateChanged(State previousState, State nextState)
        {
            _fallingEventLatched = nextState is FallingState;

            if (nextState is JumpingState)
                JumpStarted?.Invoke();

            if (IsAirborneMovementState(previousState) && nextState is IGroundLocomotionState)
                Landed?.Invoke();

            bool wasSliding = IsSlideState(previousState);
            bool isSliding = IsSlideState(nextState);
            if (!wasSliding && isSliding)
                SlideStarted?.Invoke();
            else if (wasSliding && !isSliding)
                SlideEnded?.Invoke();

            bool wasVaulting = previousState is VaultingState;
            bool isVaulting = nextState is VaultingState;
            if (!wasVaulting && isVaulting)
                VaultStarted?.Invoke();
            else if (wasVaulting && !isVaulting)
                VaultEnded?.Invoke();
        }

        private static bool IsAirborneMovementState(State state)
        {
            return state is JumpingState || state is FallingState;
        }

        private static bool IsSlideState(State state)
        {
            return state is PlayerSlideState || state is SlidingState;
        }
    }
}
