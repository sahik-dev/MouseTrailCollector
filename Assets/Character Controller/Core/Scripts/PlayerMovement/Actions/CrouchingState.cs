using UnityEngine;

namespace CharacterMovement
{
    public class CrouchingState : PlayerStateBase, IGroundLocomotionState
    {
        public CrouchingState(PlayerController playerController) : base(playerController)
        {
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Crouching");
            _playerController.TryCrouch();
            _playerController.FallingEvent += OnFalling;
            _playerController.InputSource.DashPerformed += OnDash;
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            if (_playerController.HasBufferedJumpIntent && _playerController.TryStand() && _playerController.TryConsumeBufferedJump())
                return;

            if (_playerController.ShouldEnterAirborneState)
            {
                _playerController.SwitchState(new FallingState(_playerController));
                return;
            }

            Vector3 movement = _playerController.CalculateMovement();
            MoveOnGround(movement, deltaTime);

            if (!_playerController.InputSource.IsCrouching && _playerController.TryStand())
            {
                _playerController.SwitchToBaseGroundLocomotion();
                return;
            }

            if (_playerController.CanMove && _playerController.InputSource.IsMoving)
                FaceMovementDirection(movement, deltaTime);
        }

        public override void Exit()
        {
            _playerController.FallingEvent -= OnFalling;
            _playerController.InputSource.DashPerformed -= OnDash;
        }

        private void MoveOnGround(Vector3 movement, float deltaTime)
        {
            RaycastHit? slopeHit = _playerController.OnSlope();
            float additionalSpeed = _playerController.CrouchSpeed - _playerController.Speed;

            if (slopeHit.HasValue)
            {
                float slopeAngle = Vector3.Angle(slopeHit.Value.normal, Vector3.up);
                if (slopeAngle > _playerController.MaxSlopeAngle)
                {
                    _playerController.SwitchState(new SlidingState(_playerController, slopeHit));
                    return;
                }

                Vector3 slopeMovement = Vector3.ProjectOnPlane(movement, slopeHit.Value.normal).normalized;
                float slopeAdditionalSpeed = _playerController.GetSlopeAdjustedAdditionalSpeed(movement, slopeHit.Value, additionalSpeed);
                _playerController.Move(slopeMovement, deltaTime, slopeAdditionalSpeed);
            }
            else
            {
                _playerController.Move(movement, deltaTime, additionalSpeed);
            }

            if (movement.sqrMagnitude > 0.0001f)
                _playerController.StepUp(movement);
        }

        private void OnDash()
        {
            if (_playerController.CanStartDash() && _playerController.TryStand())
                _playerController.SwitchState(new DashingState(_playerController));
        }

        private void OnFalling()
        {
            _playerController.SwitchState(new FallingState(_playerController));
        }

        private void FaceMovementDirection(Vector3 movement, float deltaTime)
        {
            if (!_playerController.IsMovementFacingEnabled || movement.sqrMagnitude < 0.0001f)
                return;

            Vector3 planarMovement = Vector3.ProjectOnPlane(movement, Vector3.up);
            if (planarMovement.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(planarMovement.normalized, Vector3.up);
            _playerController.RigidBody.MoveRotation(Quaternion.Slerp(
                _playerController.RigidBody.rotation,
                targetRotation,
                _playerController.RotationDamping * deltaTime));
        }
    }
}
