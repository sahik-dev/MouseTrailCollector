using UnityEngine;

namespace CharacterMovement
{
    public class VaultingState : PlayerStateBase
    {
        private readonly VaultTarget _target;
        private float _elapsedTime;

        public VaultingState(PlayerController playerController, VaultTarget target) : base(playerController)
        {
            _target = target;
        }

        public override void Enter()
        {
            _playerController.SetStateLabel("Vaulting");
            _playerController.VaultCooldown = _playerController.VaultCooldownDuration;
            _playerController.TryStand();
            _playerController.RigidBody.linearVelocity = Vector3.zero;
        }

        public override void UpdateState(float deltaTime)
        {
        }

        public override void FixedUpdateState(float deltaTime)
        {
            _elapsedTime += deltaTime;
            float normalized = Mathf.Clamp01(_elapsedTime / Mathf.Max(0.01f, _playerController.VaultDuration));
            float eased = Mathf.SmoothStep(0f, 1f, normalized);
            Vector3 position = Vector3.Lerp(_target.StartPosition, _target.EndPosition, eased);
            position += Vector3.up * (Mathf.Sin(normalized * Mathf.PI) * _playerController.VaultArcHeight);

            _playerController.RigidBody.MovePosition(position);
            FaceVaultDirection(deltaTime);

            if (normalized >= 1f)
                _playerController.SwitchToBaseGroundLocomotion();
        }

        public override void Exit()
        {
            _playerController.RigidBody.linearVelocity = Vector3.zero;
        }

        private void FaceVaultDirection(float deltaTime)
        {
            Vector3 planarDirection = Vector3.ProjectOnPlane(_target.TravelDirection, Vector3.up);
            if (!_playerController.IsMovementFacingEnabled || planarDirection.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(planarDirection.normalized, Vector3.up);
            _playerController.RigidBody.MoveRotation(Quaternion.Slerp(
                _playerController.RigidBody.rotation,
                targetRotation,
                _playerController.RotationDamping * deltaTime));
        }
    }
}
