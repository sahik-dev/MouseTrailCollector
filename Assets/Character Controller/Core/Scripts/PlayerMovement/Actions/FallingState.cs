using UnityEngine;

namespace CharacterMovement
{
    public class FallingState : PlayerStateBase
    {
        private Vector3 _airMomentum;

        public FallingState(PlayerController playerController) : base(playerController)
        {
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Falling");

            _playerController.InputSource.DashPerformed += OnDash;

            _airMomentum = _playerController.RigidBody.linearVelocity;
            _airMomentum.y = 0f;
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            if (_playerController.TryConsumeBufferedJump())
                return;

            if (_playerController.IsGrounded() && _playerController.RigidBody.linearVelocity.y <= 0f)
            {
                _playerController.SwitchState(new IdleState(_playerController));
                return;
            }

            if (_playerController.CanMoveWhileJumping)
                _airMomentum = _playerController.CalculateMovement();

            _playerController.Move(_airMomentum, deltaTime, _playerController.GetAirborneAdditionalSpeed());
        }

        public override void Exit()
        {
            _playerController.InputSource.DashPerformed -= OnDash;
        }

        private void OnDash()
        {
            if (!_playerController.CanStartDash())
                return;

            _playerController.SwitchState(new DashingState(_playerController));
        }

    }
}
