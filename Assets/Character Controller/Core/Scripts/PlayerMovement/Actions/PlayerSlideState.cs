using UnityEngine;

namespace CharacterMovement
{
    public class PlayerSlideState : PlayerStateBase, IGroundLocomotionState
    {
        private Vector3 _slideDirection;
        private float _elapsedTime;

        public PlayerSlideState(PlayerController playerController) : base(playerController)
        {
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Sliding");
            _playerController.SlideCooldown = _playerController.SlideCooldownDuration;
            _playerController.SetTemporaryCapsuleHeight(_playerController.CrouchCapsuleHeight);

            _slideDirection = ResolveSlideDirection();
            Vector3 velocity = _playerController.RigidBody.linearVelocity;
            _playerController.RigidBody.linearVelocity = new Vector3(
                _slideDirection.x * _playerController.SlideStartSpeed,
                velocity.y,
                _slideDirection.z * _playerController.SlideStartSpeed);

            _playerController.FallingEvent += OnFalling;
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            if (!_playerController.IsGrounded())
            {
                _playerController.SwitchState(new FallingState(_playerController));
                return;
            }

            // [Mouse Trail Collector 修改] 滑鏟中可以跳 (類似 Apex 的滑鏟跳)。
            // 滑鏟時姿勢其實還是「站著」，只是膠囊暫時變矮，所以先把高度恢復再起跳；
            // JumpingState 會保留目前的水平速度，滑鏟的速度會帶進空中。
            if (_playerController.HasBufferedJumpIntent && _playerController.CanStartJump())
            {
                _playerController.SetTemporaryCapsuleHeight(_playerController.OriginalCapsuleHeight);
                if (_playerController.TryConsumeBufferedJump())
                    return;
            }

            _elapsedTime += deltaTime;
            float normalized = Mathf.Clamp01(_elapsedTime / Mathf.Max(0.01f, _playerController.SlideDuration));
            Vector3 inputDirection = _playerController.CalculateMovement();
            if (inputDirection.sqrMagnitude > 0.0001f)
            {
                _slideDirection = Vector3.Slerp(
                    _slideDirection,
                    Vector3.ProjectOnPlane(inputDirection, Vector3.up).normalized,
                    _playerController.SlideSteeringStrength * deltaTime).normalized;
            }

            float speed = Mathf.Lerp(_playerController.SlideStartSpeed, _playerController.SlideEndSpeed, normalized);
            _playerController.Move(_slideDirection, deltaTime, speed - _playerController.Speed);

            if (normalized >= 1f || !_playerController.InputSource.IsCrouching)
            {
                if (_playerController.InputSource.IsCrouching)
                    _playerController.TryCrouch();
                else
                    _playerController.TryStand();

                _playerController.SwitchToBaseGroundLocomotion();
            }
        }

        public override void Exit()
        {
            _playerController.FallingEvent -= OnFalling;
            if (!_playerController.InputSource.IsCrouching && _playerController.CurrentStance == PlayerStance.Standing)
                _playerController.SetTemporaryCapsuleHeight(_playerController.OriginalCapsuleHeight);
        }

        private Vector3 ResolveSlideDirection()
        {
            Vector3 velocity = Vector3.ProjectOnPlane(_playerController.RigidBody.linearVelocity, Vector3.up);
            if (velocity.sqrMagnitude > 0.0001f)
                return velocity.normalized;

            Vector3 movement = _playerController.CalculateMovement();
            if (movement.sqrMagnitude > 0.0001f)
                return Vector3.ProjectOnPlane(movement, Vector3.up).normalized;

            return Vector3.ProjectOnPlane(_playerController.transform.forward, Vector3.up).normalized;
        }

        private void OnFalling()
        {
            _playerController.SwitchState(new FallingState(_playerController));
        }
    }
}
