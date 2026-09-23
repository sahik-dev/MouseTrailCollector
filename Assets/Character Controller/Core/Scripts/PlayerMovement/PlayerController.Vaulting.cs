using UnityEngine;

namespace CharacterMovement
{
    public readonly struct VaultTarget
    {
        public VaultTarget(Vector3 startPosition, Vector3 endPosition, Vector3 travelDirection)
        {
            StartPosition = startPosition;
            EndPosition = endPosition;
            TravelDirection = travelDirection;
        }

        public Vector3 StartPosition { get; }
        public Vector3 EndPosition { get; }
        public Vector3 TravelDirection { get; }
    }

    public partial class PlayerController
    {
        public bool TryStartVault()
        {
            if (!TryGetVaultTarget(out VaultTarget target))
                return false;

            SwitchState(new VaultingState(this, target));
            return true;
        }

        public bool TryGetVaultTarget(out VaultTarget target)
        {
            target = default;

            if (!CanMove || !IsCapabilityAllowed(MovementCapability.Vault)
                || VaultCooldown > 0f || CurrentStance != PlayerStance.Standing || !IsGrounded())
                return false;

            Vector3 direction = CalculateMovement();
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (direction.sqrMagnitude <= 0.0001f)
                return false;

            direction.Normalize();
            Vector3 rootPosition = RigidBody.position;
            Vector3 capsuleCenter = transform.TransformPoint(CapsuleCollider.center);
            float footY = capsuleCenter.y - CapsuleCollider.height * 0.5f;
            float probeRadius = Mathf.Max(0.03f, CapsuleCollider.radius * VaultProbeRadiusScale);
            float obstacleProbeHeight = Mathf.Clamp(
                (VaultMinHeight + VaultMaxHeight) * 0.5f,
                CapsuleCollider.radius + 0.05f,
                CapsuleCollider.height - CapsuleCollider.radius);
            Vector3 obstacleOrigin = new Vector3(capsuleCenter.x, footY + obstacleProbeHeight, capsuleCenter.z);

            if (!Physics.SphereCast(
                    obstacleOrigin,
                    probeRadius,
                    direction,
                    out RaycastHit obstacleHit,
                    VaultForwardCheckDistance,
                    SurfaceProbeMask,
                    QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (IsSelfCollider(obstacleHit.collider))
                return false;

            float topProbeY = footY + VaultMaxHeight + 0.35f;
            Vector3 topProbeOrigin = obstacleHit.point + direction * 0.25f;
            topProbeOrigin.y = topProbeY;
            float topProbeDistance = Mathf.Max(0.1f, topProbeY - footY + 0.2f);

            if (!Physics.Raycast(topProbeOrigin, Vector3.down, out RaycastHit topHit, topProbeDistance, SurfaceProbeMask, QueryTriggerInteraction.Ignore))
                return false;

            float obstacleHeight = topHit.point.y - footY;
            if (obstacleHeight < VaultMinHeight || obstacleHeight > VaultMaxHeight)
                return false;

            Vector3 landingProbeOrigin = topHit.point + direction * VaultLandingForwardOffset + Vector3.up * 0.5f;
            float landingProbeDistance = VaultMaxHeight + 1.5f;
            Vector3 landingPoint = topHit.point;
            if (Physics.Raycast(landingProbeOrigin, Vector3.down, out RaycastHit landingHit, landingProbeDistance, SurfaceProbeMask, QueryTriggerInteraction.Ignore)
                && !IsSelfCollider(landingHit.collider))
            {
                landingPoint = landingHit.point;
            }

            Vector3 endPosition = new Vector3(
                landingProbeOrigin.x,
                landingPoint.y + VaultGroundOffset,
                landingProbeOrigin.z);

            if (!HasCapsuleClearanceAt(endPosition, OriginalCapsuleHeight))
                return false;

            target = new VaultTarget(rootPosition, endPosition, direction);
            return true;
        }
    }
}
