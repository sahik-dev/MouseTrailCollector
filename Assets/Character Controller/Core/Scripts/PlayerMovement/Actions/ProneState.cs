using UnityEngine;

namespace CharacterMovement
{
    public class ProneState : PlayerStateBase, IGroundLocomotionState
    {
        public ProneState(PlayerController playerController) : base(playerController)
        {
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Prone");
            _playerController.TryProne();
            _playerController.FallingEvent += OnFalling;
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            if (_playerController.HasBufferedJumpIntent && _playerController.TryStand() && _playerController.TryConsumeBufferedJump())
                return;

            if (!_playerController.IsGrounded())
            {
                _playerController.SwitchState(new FallingState(_playerController));
                return;
            }

            Vector3 movement = _playerController.CalculateMovement();
            float additionalSpeed = _playerController.ProneSpeed - _playerController.Speed;
            _playerController.Move(movement, deltaTime, additionalSpeed);

            if (_playerController.CanMove && _playerController.InputSource.IsMoving)
                FaceMovementDirection(movement, deltaTime);

            if (!_playerController.InputSource.IsProne && _playerController.TryStand())
                _playerController.SwitchToBaseGroundLocomotion();
        }

        public override void Exit()
        {
            _playerController.FallingEvent -= OnFalling;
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
