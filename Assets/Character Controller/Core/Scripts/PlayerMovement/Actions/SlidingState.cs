using UnityEngine;

namespace CharacterMovement
{
    public class SlidingState : PlayerStateBase
    {
        private RaycastHit _currentSlopeHit;

        public SlidingState(PlayerController playerController, RaycastHit? slopeHit) : base(playerController)
        {
            if (slopeHit.HasValue)
                _currentSlopeHit = slopeHit.Value;
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Sliding");
            _playerController.FallingEvent += OnFalling;
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            RaycastHit? slopeHit = _playerController.OnSlope();
            if (!slopeHit.HasValue)
            {
                _playerController.SwitchState(new IdleState(_playerController));
                return;
            }

            _currentSlopeHit = slopeHit.Value;
            float slopeAngle = Vector3.Angle(_currentSlopeHit.normal, Vector3.up);
            if (slopeAngle <= _playerController.MaxSlopeAngle)
            {
                _playerController.SwitchState(new IdleState(_playerController));
                return;
            }

            _playerController.SlideDownSlope(_currentSlopeHit.normal);

            float maxSlideSpeed = _playerController.MaxSlopeSlideSpeed;
            Vector3 velocity = _playerController.RigidBody.linearVelocity;
            Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            if (maxSlideSpeed > 0f && horizontalVelocity.sqrMagnitude > maxSlideSpeed * maxSlideSpeed)
            {
                horizontalVelocity = horizontalVelocity.normalized * maxSlideSpeed;
                _playerController.RigidBody.linearVelocity =
                    new Vector3(horizontalVelocity.x, velocity.y, horizontalVelocity.z);
            }
        }

        public override void Exit()
        {
            _playerController.FallingEvent -= OnFalling;
        }

        private void OnFalling()
        {
            _playerController.SwitchState(new FallingState(_playerController));
        }
    }
}
