using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        private Vector3 _externalVelocity;
        private bool _movementFacingEnabled = true;

        public bool IsMovementFacingEnabled => _movementFacingEnabled;

        public override void Move(Vector3 moveDirection, float deltaTime, float additionalSpeed = 0)
        {
            if (!CanMove)
            {
                moveDirection = Vector3.zero;
                additionalSpeed = 0f;
            }

            moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);
            _debugLastMoveDirection = moveDirection;
            float targetSpeed = Mathf.Max(0f, (Speed + additionalSpeed) * EffectiveSpeedMultiplier);
            Vector3 targetLocomotionVelocity = moveDirection * targetSpeed;

            Vector3 currentVelocity = RigidBody.linearVelocity;
            Vector3 currentPlanarVelocity = Vector3.ProjectOnPlane(currentVelocity, Vector3.up);
            Vector3 additivePlanarVelocity = new Vector3(
                _platformVelocity.x + _externalVelocity.x,
                0f,
                _platformVelocity.z + _externalVelocity.z);
            Vector3 currentLocomotionPlanarVelocity = currentPlanarVelocity - additivePlanarVelocity;
            Vector3 targetPlanarVelocity = Vector3.ProjectOnPlane(targetLocomotionVelocity, Vector3.up);
            bool isJumpOrFallState = CurrentState is JumpingState || CurrentState is FallingState;
            Vector3 planarDirection = Vector3.ProjectOnPlane(moveDirection, Vector3.up);
            bool hasMoveInput = planarDirection.sqrMagnitude > 0.0001f;
            bool isGrounded = IsGrounded();
            bool useAirControl = isJumpOrFallState || !isGrounded;
            float acceleration = useAirControl
                ? (hasMoveInput ? AirAcceleration : AirDeceleration)
                : (hasMoveInput ? GroundAcceleration : GroundDeceleration);
            Vector3 locomotionPlanarVelocity = targetPlanarVelocity;

            if (acceleration > 0f)
            {
                locomotionPlanarVelocity = Vector3.MoveTowards(
                    currentLocomotionPlanarVelocity,
                    targetPlanarVelocity,
                    acceleration * deltaTime);
            }

            Vector3 targetVelocity = locomotionPlanarVelocity + additivePlanarVelocity;
            targetVelocity.y = ResolveVerticalVelocity(
                moveDirection,
                planarDirection,
                locomotionPlanarVelocity,
                currentVelocity.y,
                isGrounded,
                isJumpOrFallState);

            targetVelocity.y += _externalVelocity.y;

            if (_platformVelocity.y > 0f)
                targetVelocity.y = Mathf.Max(targetVelocity.y, _platformVelocity.y);

            _debugLastAppliedVelocity = targetVelocity;
            RigidBody.linearVelocity = targetVelocity;
        }

        /// <summary>
        /// Ground locomotion on a slope is fed a direction that already follows the surface, so the
        /// vertical part of that direction has to be rebuilt from the planar speed actually reached.
        /// Without it the character is pinned to a flat plane while climbing or descending.
        /// </summary>
        private float ResolveVerticalVelocity(
            Vector3 moveDirection,
            Vector3 planarDirection,
            Vector3 locomotionPlanarVelocity,
            float currentVerticalVelocity,
            bool isGrounded,
            bool isJumpOrFallState)
        {
            float planarDirectionMagnitude = planarDirection.magnitude;
            bool followsSurface = isGrounded
                && !isJumpOrFallState
                && planarDirectionMagnitude > 0.0001f
                && Mathf.Abs(moveDirection.y) > 0.0001f;

            if (followsSurface)
            {
                float slopeRatio = moveDirection.y / planarDirectionMagnitude;
                return locomotionPlanarVelocity.magnitude * slopeRatio;
            }

            if (isGrounded && !isJumpOrFallState)
                return Mathf.Min(0f, currentVerticalVelocity);

            return currentVerticalVelocity;
        }

        /// <summary>
        /// The ground speed the current input and stance ask for. Airborne states use it as their
        /// target so a jump neither accelerates a walking character nor drains sprint momentum.
        /// </summary>
        public float GetInputTargetSpeed()
        {
            if (!CanMove)
                return Speed;

            switch (CurrentStance)
            {
                case PlayerStance.Prone:
                    return ProneSpeed;
                case PlayerStance.Crouching:
                    return CrouchSpeed;
            }

            if (IsSprintRequested)
                return SprintSpeed;
            if (IsWalkRequested)
                return WalkSpeed;

            return Speed;
        }

        /// <summary>
        /// Extra speed an airborne state should request so it keeps the momentum it took off with
        /// while still allowing air control up to the speed the current input asks for.
        /// </summary>
        public float GetAirborneAdditionalSpeed()
        {
            return Mathf.Max(GetInputTargetSpeed(), GetPlanarSpeed()) - Speed;
        }

        public float GetPlanarSpeed()
        {
            return Vector3.ProjectOnPlane(RigidBody.linearVelocity, Vector3.up).magnitude;
        }

        public Vector3 CalculateMovement()
        {
            if (!CanMove)
                return Vector3.zero;

            Vector2 moveInput = InputSource.MoveDirection;
            if (moveInput.sqrMagnitude <= 0.0001f)
                return Vector3.zero;

            Transform reference = MainCameraTransform ? MainCameraTransform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(reference.forward, Vector3.up);
            if (forward.sqrMagnitude <= 0.0001f)
                forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (forward.sqrMagnitude <= 0.0001f)
                forward = Vector3.forward;

            forward.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude <= 0.0001f)
                right = Vector3.right;
            else
                right.Normalize();

            return forward * moveInput.y + right * moveInput.x;
        }

        public void AddExternalForce(Vector3 force, bool add = true)
        {
            if (add)
                _externalVelocity += force;
            else
                _externalVelocity = force;
        }

        public void SetMovementFacingEnabled(bool isEnabled)
        {
            _movementFacingEnabled = isEnabled;
        }

        public bool CanStartSlide()
        {
            if (!CanMove || !IsCapabilityAllowed(MovementCapability.Slide))
                return false;
            if (SlideCooldown > 0f || CurrentStance != PlayerStance.Standing)
                return false;
            if (!IsGrounded() || !InputSource.IsMoving || !IsSprintRequested)
                return false;

            Vector3 planarVelocity = Vector3.ProjectOnPlane(RigidBody.linearVelocity, Vector3.up);
            return planarVelocity.magnitude >= MinimumSlideInputSpeed || CalculateMovement().sqrMagnitude > 0.0001f;
        }

        public void BeginSlide()
        {
            TryStartSlide();
        }

        public void SwitchToBaseGroundLocomotion()
        {
            if (CurrentStance == PlayerStance.Prone)
            {
                if (!(CurrentState is ProneState))
                    SwitchState(new ProneState(this));
                return;
            }

            if (CurrentStance == PlayerStance.Crouching)
            {
                if (!(CurrentState is CrouchingState))
                    SwitchState(new CrouchingState(this));
                return;
            }

            if (CanMove && InputSource.IsMoving)
            {
                if (!(CurrentState is MovingState))
                    SwitchState(new MovingState(this));
                return;
            }

            if (!(CurrentState is IdleState))
                SwitchState(new IdleState(this));
        }

        private void DecayExternalVelocity(float deltaTime)
        {
            _externalVelocity = Vector3.MoveTowards(_externalVelocity, Vector3.zero, ExternalForceDrag * deltaTime);
        }
    }
}
