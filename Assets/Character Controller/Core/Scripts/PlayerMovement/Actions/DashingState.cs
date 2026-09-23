using UnityEngine;

namespace CharacterMovement
{
    public class DashingState : PlayerStateBase
    {
        private float _remainingDashTime;

        public DashingState(PlayerController playerController) : base(playerController)
        {
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Dashing");
            _remainingDashTime = _playerController.DashDuration;
            _playerController.DashCooldown = _playerController.DashCooldownDuration;
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            if (_remainingDashTime <= 0f)
            {
                _playerController.SwitchState(new IdleState(_playerController));
                return;
            }

            ExecuteDash(deltaTime);
        }

        public override void Exit()
        {
        }

        private void ExecuteDash(float deltaTime)
        {
            float frameStepTime = Mathf.Min(deltaTime, _remainingDashTime);
            _remainingDashTime -= deltaTime;

            float dashSpeed = _playerController.DashLength / Mathf.Max(_playerController.DashDuration, 0.0001f);
            float frameDistance = dashSpeed * frameStepTime;
            Vector3 origin = _playerController.RigidBody.position;
            Vector3 direction = _playerController.transform.forward;
            Vector3 targetPosition = origin + direction * frameDistance;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, frameDistance,
                    _playerController.GroundLayerMask, QueryTriggerInteraction.Ignore))
            {
                targetPosition = hit.point + hit.normal * _playerController.CapsuleCollider.radius;
            }

            _playerController.RigidBody.MovePosition(targetPosition);
        }
    }
}
