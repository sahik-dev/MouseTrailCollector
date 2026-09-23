using UnityEngine;

namespace CharacterMovement
{
    public class IdleState : PlayerStateBase, IGroundLocomotionState
    {
        public IdleState(PlayerController playerController) : base(playerController)
        {
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Idle");

            _playerController.FallingEvent += OnFalling;
            _playerController.InputSource.DashPerformed += OnDash;
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            if (_playerController.TryConsumeBufferedJump())
                return;

            if (_playerController.ShouldEnterAirborneState)
            {
                _playerController.SwitchState(new FallingState(_playerController));
                return;
            }

            if (_playerController.IsGrounded())
                _playerController.Move(Vector3.zero, deltaTime);

            if (_playerController.CanMove && _playerController.InputSource.IsMoving && _playerController.IsGrounded())
            {
                _playerController.SwitchState(new MovingState(_playerController));
                return;
            }

            RaycastHit? slopeHit = _playerController.OnSlope();
            if (!slopeHit.HasValue)
                return;

            float slopeAngle = Vector3.Angle(slopeHit.Value.normal, Vector3.up);
            if (slopeAngle > _playerController.MaxSlopeAngle)
                _playerController.SwitchState(new SlidingState(_playerController, slopeHit));
        }

        public override void Exit()
        {
            _playerController.FallingEvent -= OnFalling;
            _playerController.InputSource.DashPerformed -= OnDash;
        }

        private void OnFalling()
        {
            _playerController.SwitchState(new FallingState(_playerController));
        }

        private void OnDash()
        {
            if (!_playerController.CanStartDash())
                return;

            _playerController.SwitchState(new DashingState(_playerController));
        }

    }
}
