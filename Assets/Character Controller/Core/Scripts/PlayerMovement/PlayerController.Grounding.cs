using System.Collections.Generic;
using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        private readonly CharacterGroundProbe _groundProbe = new CharacterGroundProbe();
        private GroundProbeDebugData _groundProbeDebugData = new GroundProbeDebugData(GroundProbeDebugData.MaxSupplementaryRays);
        private Vector3 _platformVelocity;
        private Transform _currentPlatformTransform;
        private IMovingPlatform _currentMovingPlatform;
        private Vector3 _platformLocalPoint;
        private Vector3 _lastPlatformWorldPoint;
        private Quaternion _lastPlatformRotation;
        private bool _hasPlatformTracking;
        private float _groundStickSuppressionTimer;
        private readonly List<MonoBehaviour> _platformComponentBuffer = new List<MonoBehaviour>(4);
        // Keyed on the physics step, not the render frame: when physics runs more often than
        // rendering, a frame-keyed cache hands later steps a stale grounded result.
        private int _physicsStep;
        private int _lastGroundProbeStep = -1;
        private bool _cachedIsGrounded;
        private bool _cachedHasSurfaceHit;
        private RaycastHit _cachedGroundHit;
        private int _lastExtendedProbeStep = -1;
        private bool _cachedHasExtendedHit;
        private RaycastHit _cachedExtendedHit;
        private bool _slopeAlignmentEnabled = true;
        private bool _groundProbingEnabled = true;

        private LayerMask SurfaceProbeMask => GroundLayerMask | StairsLayerMask;

        public bool IsSlopeAlignmentEnabled => _slopeAlignmentEnabled;
        public bool IsGroundProbingEnabled => _groundProbingEnabled;
        public Transform CurrentPlatformTransform => _currentPlatformTransform;
        public IMovingPlatform CurrentMovingPlatform => _currentMovingPlatform;
        public bool CanApplyGroundStick => _groundStickSuppressionTimer <= 0f;

        /// <summary>
        /// False while the character has just been lifted deliberately (a step up, a jump launch).
        /// Snapping back to the surface during that window would undo the lift before the forward
        /// motion has carried the capsule over the obstacle.
        /// </summary>
        public bool CanSnapToGround => CanApplyGroundStick && !IsJumpGraceActive;

        public void SetSlopeAlignmentEnabled(bool isEnabled)
        {
            _slopeAlignmentEnabled = isEnabled;
        }

        public void SetGroundProbingEnabled(bool isEnabled)
        {
            _groundProbingEnabled = isEnabled;
            if (isEnabled)
                return;

            _platformVelocity = Vector3.zero;
            ResetPlatformTracking();
            _debugLastIsGrounded = false;
            _debugHasSurfaceHit = false;
            _debugSupplementaryRayCount = 0;
            _coyoteTimer = 0f;
            InvalidateGroundProbeCache();
        }

        /// <summary>
        /// True when a ground locomotion state should hand over to the airborne state: nothing is
        /// supporting the character and either coyote time has lapsed or something is pushing it up.
        /// </summary>
        public bool ShouldEnterAirborneState =>
            _groundProbingEnabled
            && !IsGrounded()
            && (!IsCoyoteTimeActive || VerticalVelocity > AirborneLaunchVelocityThreshold);

        public bool IsGrounded()
        {
            TryGetCachedGroundProbe(out _, out bool isGrounded);
            return isGrounded;
        }

        /// <summary>
        /// Runs the ground probe at most once per physics step and reports both whether anything was
        /// hit and whether that surface is walkable.
        /// </summary>
        private bool TryGetCachedGroundProbe(out RaycastHit surfaceHit, out bool isGrounded)
        {
            if (!_groundProbingEnabled)
            {
                _debugLastIsGrounded = false;
                _debugHasSurfaceHit = false;
                _debugSupplementaryRayCount = 0;
                surfaceHit = default;
                isGrounded = false;
                return false;
            }

            if (_lastGroundProbeStep == _physicsStep)
            {
                surfaceHit = _cachedGroundHit;
                isGrounded = _cachedIsGrounded;
                return _cachedHasSurfaceHit;
            }

            _lastGroundProbeStep = _physicsStep;

            if (!TryGetSurfaceHit(out RaycastHit hitInfo))
            {
                _debugLastIsGrounded = false;
                _cachedIsGrounded = false;
                _cachedHasSurfaceHit = false;
                _cachedGroundHit = default;
                surfaceHit = default;
                isGrounded = false;
                return false;
            }

            _debugHasSurfaceHit = true;
            _debugSurfaceHit = hitInfo;
            _debugLastSlopeAngle = Vector3.Angle(hitInfo.normal, Vector3.up);
            bool walkable = IsSurfaceWalkable(hitInfo);
            _debugLastIsGrounded = walkable;
            _cachedGroundHit = hitInfo;
            _cachedHasSurfaceHit = true;
            _cachedIsGrounded = walkable;
            surfaceHit = hitInfo;
            isGrounded = walkable;
            return true;
        }

        /// <summary>
        /// The extended probe, reaching a further <see cref="GroundSnapDistance"/> below the feet.
        /// Shared by slope queries, step support, ground snapping and platform tracking so those
        /// four do not each pay for their own sweep.
        /// </summary>
        private bool TryGetCachedExtendedProbe(out RaycastHit surfaceHit)
        {
            if (!_groundProbingEnabled)
            {
                surfaceHit = default;
                return false;
            }

            if (_lastExtendedProbeStep == _physicsStep)
            {
                surfaceHit = _cachedExtendedHit;
                return _cachedHasExtendedHit;
            }

            _lastExtendedProbeStep = _physicsStep;
            _cachedHasExtendedHit = TryGetSurfaceHit(out _cachedExtendedHit, GroundSnapDistance);
            surfaceHit = _cachedExtendedHit;
            return _cachedHasExtendedHit;
        }

        /// <summary>
        /// Opens a new physics step, so the cached probes are recomputed once and then reused by
        /// every system that asks during that step.
        /// </summary>
        private void BeginGroundProbeStep()
        {
            _physicsStep++;
        }

        public void AlignToSurface(float deltaTime)
        {
            if (!TryGetCachedGroundProbe(out RaycastHit hit, out bool isGrounded) || !isGrounded)
                return;

            Vector3 groundNormal = hit.normal;
            if (Vector3.Angle(groundNormal, Vector3.up) < 1f)
                groundNormal = Vector3.up;

            Vector3 projectedForward = Vector3.ProjectOnPlane(transform.forward, groundNormal);
            if (projectedForward.sqrMagnitude < 0.0001f)
                projectedForward = Vector3.ProjectOnPlane(transform.right, groundNormal);
            if (projectedForward.sqrMagnitude < 0.0001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(projectedForward.normalized, groundNormal);
            RigidBody.MoveRotation(Quaternion.Slerp(RigidBody.rotation, targetRotation, Alignment * deltaTime));
        }

        public RaycastHit? OnSlope()
        {
            if (!_groundProbingEnabled)
                return null;

            if (TryGetGroundHit(out RaycastHit slopeHit))
                return slopeHit;

            if (TryGetCachedExtendedProbe(out slopeHit))
                return slopeHit;
            return null;
        }

        public float GetSlopeAdjustedAdditionalSpeed(Vector3 movement, RaycastHit slopeHit, float additionalSpeed)
        {
            float baseTargetSpeed = Mathf.Max(0f, Speed + additionalSpeed);
            float multiplier = GetSlopeSpeedMultiplier(movement, slopeHit.normal);
            return baseTargetSpeed * multiplier - Speed;
        }

        public void SlideDownSlope(Vector3 slopeNormal)
        {
            if (slopeNormal.sqrMagnitude < 0.0001f) return;

            Vector3 slideDirection = Vector3.ProjectOnPlane(Vector3.down, slopeNormal).normalized;
            if (slideDirection.sqrMagnitude < 0.0001f) return;

            RigidBody.AddForce(slideDirection * SlideForce, ForceMode.Acceleration);
        }

        public void StepUp(Vector3 moveDir)
        {
            float maxStepHeight = StepHeight;
            _debugStepMaxHeight = maxStepHeight;
            _debugStepHeight = 0f;
            _debugStepDirection = Vector3.zero;
            _debugStepFootBlocked = false;
            _debugStepHeadBlocked = false;
            _debugStepProbeHit = false;
            _debugStepLandingWalkable = false;
            _debugStepUpResult = StepUpDebugResult.NotAttempted;

            if (!_groundProbingEnabled)
                return;

            if (moveDir.sqrMagnitude < 0.0001f)
            {
                _debugStepUpResult = StepUpDebugResult.NoMoveInput;
                return;
            }

            bool hasSurfaceSupport = TryGetCachedExtendedProbe(out RaycastHit supportHit)
                                     && IsSurfaceWalkable(supportHit);
            bool hasGroundSupport = IsGrounded() || IsCoyoteTimeActive || hasSurfaceSupport;
            if (!hasGroundSupport)
            {
                _debugStepUpResult = StepUpDebugResult.NotGrounded;
                return;
            }

            Vector3 dir = Vector3.ProjectOnPlane(moveDir, Vector3.up).normalized;
            _debugStepDirection = dir;
            if (dir.sqrMagnitude < 0.0001f)
            {
                _debugStepUpResult = StepUpDebugResult.NoPlanarDirection;
                return;
            }

            LayerMask probeMask = SurfaceProbeMask;
            Vector3 capsuleCenter = transform.TransformPoint(CapsuleCollider.center);
            float footY = capsuleCenter.y - CapsuleCollider.height * 0.5f;
            if (hasSurfaceSupport)
                footY = Mathf.Max(footY, supportHit.point.y);
            float checkDist = CapsuleCollider.radius + StepCheckDistance;
            _debugStepCheckDistance = checkDist;
            Vector3 origin = new Vector3(capsuleCenter.x, footY + 0.05f, capsuleCenter.z);
            _debugStepOrigin = origin;

            float probeRadius = Mathf.Max(0.02f, CapsuleCollider.radius * StepProbeRadiusScale);
            _debugStepFootBlocked = Physics.SphereCast(origin, probeRadius, dir, out _, checkDist, probeMask, QueryTriggerInteraction.Ignore);
            if (!_debugStepFootBlocked)
            {
                _debugStepUpResult = StepUpDebugResult.NoFootObstacle;
                return;
            }

            Vector3 aboveOrigin = new Vector3(capsuleCenter.x, footY + maxStepHeight + probeRadius + 0.02f, capsuleCenter.z);
            _debugStepAboveOrigin = aboveOrigin;
            _debugStepHeadBlocked = Physics.SphereCast(aboveOrigin, probeRadius, dir, out _, checkDist, probeMask, QueryTriggerInteraction.Ignore);
            if (_debugStepHeadBlocked)
            {
                _debugStepUpResult = StepUpDebugResult.ObstacleAboveStep;
                return;
            }

            Vector3 probe = aboveOrigin + dir * checkDist;
            _debugStepProbeOrigin = probe;
            _debugStepProbeHit = Physics.Raycast(probe, Vector3.down, out RaycastHit hit, maxStepHeight + probeRadius + 0.05f, probeMask, QueryTriggerInteraction.Ignore);
            if (!_debugStepProbeHit)
            {
                _debugStepUpResult = StepUpDebugResult.NoStepSurface;
                return;
            }

            _debugStepHit = hit;
            _debugStepLandingWalkable = IsSurfaceWalkable(hit);
            if (!_debugStepLandingWalkable)
            {
                _debugStepUpResult = StepUpDebugResult.UnwalkableLanding;
                return;
            }

            float stepHeight = hit.point.y - footY;
            _debugStepHeight = stepHeight;
            if (stepHeight <= 0.01f || stepHeight > maxStepHeight)
            {
                _debugStepUpResult = StepUpDebugResult.InvalidStepHeight;
                return;
            }

            _coyoteTimer = CoyoteTime;
            _groundStickSuppressionTimer = Mathf.Max(
                _groundStickSuppressionTimer,
                Mathf.Max(Time.fixedDeltaTime * 2f, JumpGraceDuration));
            RigidBody.MovePosition(RigidBody.position + Vector3.up * (stepHeight + 0.01f));
            if (RigidBody.linearVelocity.y < 0f)
                RigidBody.linearVelocity = new Vector3(RigidBody.linearVelocity.x, 0f, RigidBody.linearVelocity.z);
            InvalidateGroundProbeCache();
            _debugStepUpResult = StepUpDebugResult.Stepped;
        }

        public bool TryGetCurrentSurfaceHit(out RaycastHit surfaceHit)
        {
            if (TryGetGroundHit(out surfaceHit))
                return true;

            return TryGetCachedExtendedProbe(out surfaceHit);
        }

        private void UpdatePlatformMotion(float deltaTime)
        {
            if (!TryGetCachedGroundProbe(out RaycastHit hit, out _))
            {
                ResetPlatformTracking();
                return;
            }

            IMovingPlatform movingPlatform = ResolveMovingPlatform(hit.collider);
            Transform platformTransform = movingPlatform?.PlatformTransform
                ? movingPlatform.PlatformTransform
                : hit.rigidbody ? hit.rigidbody.transform : null;

            if (!platformTransform)
            {
                ResetPlatformTracking();
                return;
            }

            Vector3 sampledVelocity = movingPlatform != null
                ? movingPlatform.GetVelocityAtPoint(hit.point)
                : hit.rigidbody.GetPointVelocity(hit.point);

            if (_hasPlatformTracking && _currentPlatformTransform == platformTransform)
            {
                Vector3 currentWorldPoint = platformTransform.TransformPoint(_platformLocalPoint);
                Vector3 transformVelocity = (currentWorldPoint - _lastPlatformWorldPoint) / Mathf.Max(deltaTime, 0.0001f);
                if (transformVelocity.sqrMagnitude > 0.000001f)
                    sampledVelocity = transformVelocity;

                Quaternion deltaRotation = platformTransform.rotation * Quaternion.Inverse(_lastPlatformRotation);
                if (deltaRotation != Quaternion.identity && RigidBody)
                    RigidBody.MoveRotation(deltaRotation * RigidBody.rotation);
            }

            _currentPlatformTransform = platformTransform;
            _currentMovingPlatform = movingPlatform;
            _platformVelocity = sampledVelocity;
            _platformLocalPoint = platformTransform.InverseTransformPoint(RigidBody.position);
            _lastPlatformWorldPoint = platformTransform.TransformPoint(_platformLocalPoint);
            _lastPlatformRotation = platformTransform.rotation;
            _hasPlatformTracking = true;
        }

        private void UpdateGroundStickSuppression(float deltaTime)
        {
            if (_groundStickSuppressionTimer > 0f)
                _groundStickSuppressionTimer = Mathf.Max(0f, _groundStickSuppressionTimer - deltaTime);
        }

        private IMovingPlatform ResolveMovingPlatform(Collider hitCollider)
        {
            if (!hitCollider)
                return null;

            MovingPlatform movingPlatform = hitCollider.GetComponentInParent<MovingPlatform>();
            if (movingPlatform)
                return movingPlatform;

            _platformComponentBuffer.Clear();
            hitCollider.GetComponentsInParent(false, _platformComponentBuffer);
            for (int i = 0; i < _platformComponentBuffer.Count; i++)
            {
                if (_platformComponentBuffer[i] is IMovingPlatform customPlatform)
                {
                    _platformComponentBuffer.Clear();
                    return customPlatform;
                }
            }

            _platformComponentBuffer.Clear();
            return null;
        }

        private void ResetPlatformTracking()
        {
            _platformVelocity = Vector3.zero;
            _currentPlatformTransform = null;
            _currentMovingPlatform = null;
            _platformLocalPoint = Vector3.zero;
            _lastPlatformWorldPoint = Vector3.zero;
            _lastPlatformRotation = Quaternion.identity;
            _hasPlatformTracking = false;
        }

        private bool TryGetSurfaceHit(out RaycastHit bestHit, float extraDistance = 0f)
        {
            bool hasHit = _groundProbe.TryGetSurfaceHit(
                transform,
                CapsuleCollider,
                SurfaceProbeMask,
                GroundProbeRadiusScale,
                GroundCheckDistance,
                extraDistance,
                GroundProbeEpsilon,
                GroundProbeLiftOffset,
                UseSupplementaryGroundRays,
                SupplementaryRaySpread,
                out bestHit,
                ref _groundProbeDebugData);

            SyncGroundProbeDebugData();
            return hasHit;
        }

        private bool IsSurfaceWalkable(RaycastHit hit)
        {
            if (!hit.collider) return false;

            int surfaceLayer = hit.collider.gameObject.layer;
            int surfaceLayerMask = 1 << surfaceLayer;
            bool isGround = (GroundLayerMask.value & surfaceLayerMask) != 0;
            bool isStairs = !isGround && (StairsLayerMask.value & surfaceLayerMask) != 0;
            float maxAngle = isStairs ? MaxStairsAngle : MaxSlopeAngle;
            return hit.normal.y >= Mathf.Cos(maxAngle * Mathf.Deg2Rad);
        }

        private bool TryGetGroundHit(out RaycastHit groundHit)
        {
            TryGetCachedGroundProbe(out groundHit, out bool isGrounded);
            return isGrounded;
        }

        /// <summary>
        /// Forces the next query to re-probe. Used after the controller moves the body itself, since
        /// the cached result describes where the character was before the move.
        /// </summary>
        private void InvalidateGroundProbeCache()
        {
            _lastGroundProbeStep = -1;
            _lastExtendedProbeStep = -1;
        }

        private float GetSlopeSpeedMultiplier(Vector3 movement, Vector3 surfaceNormal)
        {
            Vector3 planarMovement = Vector3.ProjectOnPlane(movement, Vector3.up);
            if (planarMovement.sqrMagnitude <= 0.0001f)
                return 1f;

            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, surfaceNormal);
            if (downhill.sqrMagnitude <= 0.0001f)
                return 1f;

            float slopeDot = Vector3.Dot(planarMovement.normalized, downhill.normalized);
            if (slopeDot > 0.1f)
                return Mathf.Lerp(1f, DownhillSlopeSpeedMultiplier, slopeDot);
            if (slopeDot < -0.1f)
                return Mathf.Lerp(1f, UphillSlopeSpeedMultiplier, -slopeDot);

            return 1f;
        }

        private bool TrySnapToGround()
        {
            if (GroundSnapDistance <= 0f || RigidBody.linearVelocity.y > 0f || !CanSnapToGround)
                return false;

            if (!TryGetCachedExtendedProbe(out RaycastHit hit) || !IsSurfaceWalkable(hit))
                return false;

            float snapDistance = Mathf.Clamp(hit.distance, 0f, GroundSnapDistance);
            if (snapDistance <= 0.001f)
                return false;

            Vector3 velocity = RigidBody.linearVelocity;
            if (velocity.y < 0f)
            {
                velocity.y = 0f;
                RigidBody.linearVelocity = velocity;
            }

            RigidBody.MovePosition(RigidBody.position + Vector3.down * snapDistance);
            _coyoteTimer = CoyoteTime;
            _cachedGroundHit = hit;
            _cachedHasSurfaceHit = true;
            _cachedIsGrounded = true;
            _lastGroundProbeStep = _physicsStep;
            return true;
        }

        private void HandleCeilingCollision()
        {
            if (CeilingCheckDistance <= 0f || RigidBody.linearVelocity.y <= 0f)
                return;

            float radius = Mathf.Max(0.01f, CapsuleCollider.radius * CeilingProbeRadiusScale);
            float halfHeight = Mathf.Max(CapsuleCollider.height * 0.5f, radius);
            float segment = Mathf.Max(0f, halfHeight - radius);
            Vector3 center = transform.TransformPoint(CapsuleCollider.center);
            Vector3 top = center + transform.up * segment;

            if (!Physics.SphereCast(top, radius, Vector3.up, out RaycastHit hit, CeilingCheckDistance, SurfaceProbeMask, QueryTriggerInteraction.Ignore)
                || IsSelfCollider(hit.collider))
            {
                return;
            }

            Vector3 velocity = RigidBody.linearVelocity;
            velocity.y = 0f;
            RigidBody.linearVelocity = velocity;
        }

        private void SyncGroundProbeDebugData()
        {
            _debugHasSurfaceHit = _groundProbeDebugData.HasSurfaceHit;
            _debugSurfaceHit = _groundProbeDebugData.SurfaceHit;
            _debugLastSlopeAngle = _groundProbeDebugData.SlopeAngle;
            _debugCapsuleTop = _groundProbeDebugData.CapsuleTop;
            _debugCapsuleBottom = _groundProbeDebugData.CapsuleBottom;
            _debugCapsuleCastRadius = _groundProbeDebugData.CapsuleCastRadius;
            _debugCapsuleCastDistance = _groundProbeDebugData.CapsuleCastDistance;
            _debugSupplementaryRayCount = _groundProbeDebugData.SupplementaryRayCount;

            for (int i = 0; i < _debugSupplementaryRayOrigins.Length; i++)
            {
                _debugSupplementaryRayOrigins[i] = _groundProbeDebugData.SupplementaryRayOrigins[i];
                _debugSupplementaryRayDirections[i] = _groundProbeDebugData.SupplementaryRayDirections[i];
                _debugSupplementaryRayDistances[i] = _groundProbeDebugData.SupplementaryRayDistances[i];
                _debugSupplementaryRayHits[i] = _groundProbeDebugData.SupplementaryRayHits[i];
                _debugSupplementaryRayHitInfos[i] = _groundProbeDebugData.SupplementaryRayHitInfos[i];
            }
        }
    }
}
