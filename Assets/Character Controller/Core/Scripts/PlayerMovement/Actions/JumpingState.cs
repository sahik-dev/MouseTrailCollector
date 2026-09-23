using UnityEngine;

namespace CharacterMovement
{
    public class JumpingState : PlayerStateBase
    {
        private Vector3 _airMomentum;

        public JumpingState(PlayerController playerController) : base(playerController)
        {
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Jumping");

            _playerController.FallingEvent += OnFalling;
            _playerController.InputSource.DashPerformed += OnDash;

            _airMomentum = _playerController.RigidBody.linearVelocity;
            _airMomentum.y = 0f;

            // A refused jump only means trouble when nothing else launched the character:
            // skills such as double jump set the launch velocity themselves before entering here.
            if (!_playerController.Jump(_playerController.JumpingForce)
                && _playerController.RigidBody.linearVelocity.y <= 0f)
            {
                _playerController.SwitchState(new FallingState(_playerController));
            }
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            float verticalVelocity = _playerController.RigidBody.linearVelocity.y;

            if (!_playerController.IsJumpGraceActive)
            {
                if (_playerController.IsGrounded() && verticalVelocity <= 0f)
                {
                    _playerController.SwitchState(new IdleState(_playerController));
                    return;
                }

                if (verticalVelocity < 0f)
                {
                    _playerController.SwitchState(new FallingState(_playerController));
                    return;
                }
            }

            if (_playerController.CanMoveWhileJumping)
                _airMomentum = _playerController.CalculateMovement();

            _playerController.Move(_airMomentum, deltaTime, _playerController.GetAirborneAdditionalSpeed());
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

            float downwardBoost = _playerController.JumpingForce * _playerController.AirDashDownwardBoost;
            if (downwardBoost > 0f)
                _playerController.RigidBody.AddForce(Vector3.down * downwardBoost, ForceMode.VelocityChange);
            _playerController.SwitchState(new DashingState(_playerController));
        }
    }
}
