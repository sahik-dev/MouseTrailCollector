using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        private float _originalHeight;
        private Vector3 _originalCenter;
        private float _targetCapsuleHeight;
        private Vector3 _targetCapsuleCenter;
        private bool _hasPendingStandRequest;
        private readonly Collider[] _stanceOverlapBuffer = new Collider[16];

        public float OriginalCapsuleHeight => _originalHeight;
        public Vector3 OriginalCapsuleCenter => _originalCenter;

        public bool TrySetStance(PlayerStance stance)
        {
            if (stance == CurrentStance)
                return true;

            float targetHeight = GetCapsuleHeightForStance(stance);
            if (targetHeight > CapsuleCollider.height && !HasCapsuleClearance(targetHeight))
            {
                _hasPendingStandRequest = stance == PlayerStance.Standing;
                return false;
            }

            PlayerStance previousStance = CurrentStance;
            CurrentStance = stance;
            _targetCapsuleHeight = targetHeight;
            _targetCapsuleCenter = GetCapsuleCenterForHeight(targetHeight);
            _hasPendingStandRequest = false;
            StanceChanged?.Invoke(previousStance, CurrentStance);

            if (CurrentState is IGroundLocomotionState)
                SwitchToBaseGroundLocomotion();

            return true;
        }

        public bool TryStand() => TrySetStance(PlayerStance.Standing);

        public bool TryCrouch()
        {
            return IsCapabilityAllowed(MovementCapability.Crouch) && TrySetStance(PlayerStance.Crouching);
        }

        public bool TryProne()
        {
            return IsCapabilityAllowed(MovementCapability.Prone) && TrySetStance(PlayerStance.Prone);
        }

        public void SetTemporaryCapsuleHeight(float height)
        {
            float clampedHeight = Mathf.Clamp(height, CapsuleCollider.radius * 2f, _originalHeight);
            _targetCapsuleHeight = clampedHeight;
            _targetCapsuleCenter = GetCapsuleCenterForHeight(clampedHeight);
        }

        private void OnCrouch()
        {
            if (CurrentState is not IGroundLocomotionState)
                return;

            if (CanStartSlide())
            {
                BeginSlide();
                return;
            }

            TryCrouch();
        }

        private void OnProne()
        {
            if (CurrentState is not IGroundLocomotionState)
                return;

            if (CurrentStance == PlayerStance.Prone)
                TryStand();
            else
                TryProne();
        }

        private void UpdateStanceFromInput()
        {
            if (CurrentState is PlayerSlideState)
                return;

            if (InputSource.IsProne)
            {
                if (CurrentStance != PlayerStance.Prone && CurrentState is IGroundLocomotionState)
                    TryProne();
                return;
            }

            if (CurrentStance == PlayerStance.Prone)
            {
                TryStand();
                return;
            }

            if (InputSource.IsCrouching)
            {
                if (CurrentStance == PlayerStance.Standing && CurrentState is IGroundLocomotionState)
                    TryCrouch();
                return;
            }

            if (CurrentStance == PlayerStance.Crouching || _hasPendingStandRequest)
                TryStand();
        }

        private void UpdateCapsuleStance(float deltaTime)
        {
            if (!CapsuleCollider)
                return;

            float lerp = StanceTransitionSpeed <= 0f ? 1f : Mathf.Clamp01(StanceTransitionSpeed * deltaTime);
            CapsuleCollider.height = Mathf.Lerp(CapsuleCollider.height, _targetCapsuleHeight, lerp);
            CapsuleCollider.center = Vector3.Lerp(CapsuleCollider.center, _targetCapsuleCenter, lerp);
        }

        private float GetCapsuleHeightForStance(PlayerStance stance)
        {
            switch (stance)
            {
                case PlayerStance.Prone:
                    return Mathf.Clamp(ProneCapsuleHeight, CapsuleCollider.radius * 2f, _originalHeight);
                case PlayerStance.Crouching:
                    return Mathf.Clamp(CrouchCapsuleHeight, CapsuleCollider.radius * 2f, _originalHeight);
                default:
                    return _originalHeight;
            }
        }

        private Vector3 GetCapsuleCenterForHeight(float height)
        {
            return new Vector3(_originalCenter.x, height * 0.5f, _originalCenter.z);
        }

        private bool HasCapsuleClearance(float targetHeight)
        {
            return HasCapsuleClearanceAt(RigidBody.position, targetHeight);
        }

        private bool HasCapsuleClearanceAt(Vector3 rootPosition, float targetHeight)
        {
            float radius = Mathf.Max(0.01f, CapsuleCollider.radius * StanceClearanceRadiusScale);
            float halfHeight = Mathf.Max(targetHeight * 0.5f, radius);
            float segment = Mathf.Max(0f, halfHeight - radius);
            Vector3 center = rootPosition + GetCapsuleCenterForHeight(targetHeight);
            Vector3 top = center + Vector3.up * segment;
            Vector3 bottom = center - Vector3.up * segment;

            // [Mouse Trail Collector 修改] 原本檢查用的膠囊底部剛好貼著地面，角色只要稍微陷進地板
            // (落地、Ground Stick Force) 就會撞到地板本身，被判定「頭上有東西」而站不起來，卡在蹲姿。
            // 這裡只是要確認頭頂有沒有空間，所以把底部往上抬一點，不去碰腳下的地板。
            const float FloorLift = 0.1f;
            bottom = Vector3.MoveTowards(bottom, top, FloorLift);
            LayerMask mask = GroundLayerMask | StairsLayerMask;
            int hitCount = Physics.OverlapCapsuleNonAlloc(
                bottom,
                top,
                radius,
                _stanceOverlapBuffer,
                mask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _stanceOverlapBuffer[i];
                if (!hit || hit == CapsuleCollider || hit.transform.IsChildOf(transform))
                    continue;

                return false;
            }

            return true;
        }

        private bool IsSelfCollider(Collider hit)
        {
            return hit && (hit == CapsuleCollider || hit.transform == transform || hit.transform.IsChildOf(transform));
        }
    }
}
