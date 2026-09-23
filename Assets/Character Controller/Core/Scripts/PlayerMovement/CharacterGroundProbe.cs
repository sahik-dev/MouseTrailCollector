using UnityEngine;

namespace CharacterMovement
{
    internal sealed class CharacterGroundProbe
    {
        /// <summary>
        /// Finds the surface supporting the capsule.
        /// The returned hit distance is normalised to the vertical gap between the capsule's foot
        /// plane and the surface, so every caller measures ground clearance the same way regardless
        /// of which probe produced the hit.
        /// </summary>
        public bool TryGetSurfaceHit(
            Transform characterTransform,
            CapsuleCollider capsule,
            LayerMask probeMask,
            float radiusScale,
            float groundCheckDistance,
            float extraDistance,
            float epsilon,
            float liftOffset,
            bool useSupplementaryRays,
            float supplementaryRaySpread,
            out RaycastHit bestHit,
            ref GroundProbeDebugData debugData)
        {
            bestHit = default;

            Vector3 up = characterTransform.up;
            Vector3 center = characterTransform.TransformPoint(capsule.center);
            float castRadius = Mathf.Max(0.01f, capsule.radius * radiusScale);
            float halfHeight = Mathf.Max(capsule.height * 0.5f, castRadius);
            float halfSegment = Mathf.Max(0f, halfHeight - castRadius);
            float maxGroundDistance = Mathf.Max(0.01f, groundCheckDistance + extraDistance);
            Vector3 footPoint = center - up * halfHeight;

            Vector3 topPoint = center + up * (halfSegment + liftOffset);
            Vector3 bottomPoint = center - up * (halfSegment - liftOffset);
            debugData.CapsuleTop = topPoint;
            debugData.CapsuleBottom = bottomPoint;
            debugData.CapsuleCastRadius = castRadius;
            debugData.CapsuleCastDistance = maxGroundDistance + liftOffset;
            debugData.SupplementaryRayCount = 0;

            bool hasHit = false;
            if (Physics.CapsuleCast(
                    topPoint,
                    bottomPoint,
                    castRadius,
                    Vector3.down,
                    out RaycastHit capsuleHit,
                    maxGroundDistance + liftOffset,
                    probeMask,
                    QueryTriggerInteraction.Ignore))
            {
                TryAcceptCandidate(capsuleHit, characterTransform, footPoint, up, maxGroundDistance, ref bestHit, ref hasHit);
            }

            if (!useSupplementaryRays)
            {
                debugData.HasSurfaceHit = hasHit;
                if (hasHit)
                {
                    debugData.SurfaceHit = bestHit;
                    debugData.SlopeAngle = Vector3.Angle(bestHit.normal, Vector3.up);
                }

                return hasHit;
            }

            float fullRayDistance = halfHeight + maxGroundDistance + epsilon;

            TrySupplementaryRay(center, fullRayDistance, probeMask, characterTransform, footPoint, up, maxGroundDistance, ref bestHit, ref hasHit, ref debugData);
            TrySupplementaryRay(center + Vector3.up * (castRadius * 0.5f), fullRayDistance + castRadius * 0.5f, probeMask, characterTransform, footPoint, up, maxGroundDistance, ref bestHit, ref hasHit, ref debugData);

            float offset = castRadius * Mathf.Max(0f, supplementaryRaySpread);
            Vector3 worldForward = Vector3.ProjectOnPlane(characterTransform.forward, Vector3.up).normalized;
            if (worldForward.sqrMagnitude > 0.0001f)
            {
                Vector3 worldRight = Vector3.Cross(worldForward, Vector3.up);
                TrySupplementaryRay(center + worldForward * offset, fullRayDistance, probeMask, characterTransform, footPoint, up, maxGroundDistance, ref bestHit, ref hasHit, ref debugData);
                TrySupplementaryRay(center - worldForward * offset, fullRayDistance, probeMask, characterTransform, footPoint, up, maxGroundDistance, ref bestHit, ref hasHit, ref debugData);
                TrySupplementaryRay(center + worldRight * offset, fullRayDistance, probeMask, characterTransform, footPoint, up, maxGroundDistance, ref bestHit, ref hasHit, ref debugData);
                TrySupplementaryRay(center - worldRight * offset, fullRayDistance, probeMask, characterTransform, footPoint, up, maxGroundDistance, ref bestHit, ref hasHit, ref debugData);
            }

            debugData.HasSurfaceHit = hasHit;
            if (hasHit)
            {
                debugData.SurfaceHit = bestHit;
                debugData.SlopeAngle = Vector3.Angle(bestHit.normal, Vector3.up);
            }

            return hasHit;
        }

        private static void TrySupplementaryRay(
            Vector3 origin,
            float distance,
            LayerMask mask,
            Transform characterTransform,
            Vector3 footPoint,
            Vector3 up,
            float maxGroundDistance,
            ref RaycastHit bestHit,
            ref bool hasHit,
            ref GroundProbeDebugData debugData)
        {
            int debugIndex = debugData.SupplementaryRayCount;
            if (debugIndex < GroundProbeDebugData.MaxSupplementaryRays)
            {
                debugData.SupplementaryRayOrigins[debugIndex] = origin;
                debugData.SupplementaryRayDirections[debugIndex] = Vector3.down;
                debugData.SupplementaryRayDistances[debugIndex] = distance;
                debugData.SupplementaryRayHits[debugIndex] = false;
                debugData.SupplementaryRayCount++;
            }

            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, distance, mask, QueryTriggerInteraction.Ignore))
                return;

            if (debugIndex < GroundProbeDebugData.MaxSupplementaryRays)
            {
                debugData.SupplementaryRayHits[debugIndex] = true;
                debugData.SupplementaryRayHitInfos[debugIndex] = hit;
            }

            TryAcceptCandidate(hit, characterTransform, footPoint, up, maxGroundDistance, ref bestHit, ref hasHit);
        }

        /// <summary>
        /// Rewrites the hit distance as the vertical gap below the foot plane and keeps the
        /// candidate only when that gap is inside the allowed ground range.
        /// </summary>
        private static void TryAcceptCandidate(
            RaycastHit hit,
            Transform characterTransform,
            Vector3 footPoint,
            Vector3 up,
            float maxGroundDistance,
            ref RaycastHit bestHit,
            ref bool hasHit)
        {
            // Weapons, hitboxes and other child colliders are part of the character, not the floor.
            // Without this a child collider on a ground layer would report the character as standing
            // on itself, which never resolves.
            if (IsSelfCollider(hit.collider, characterTransform))
                return;

            float footDistance = Vector3.Dot(footPoint - hit.point, up);
            if (footDistance > maxGroundDistance)
                return;

            hit.distance = Mathf.Max(0f, footDistance);

            if (!hasHit || hit.normal.y > bestHit.normal.y)
            {
                bestHit = hit;
                hasHit = true;
            }
        }

        private static bool IsSelfCollider(Collider hitCollider, Transform characterTransform)
        {
            if (!hitCollider || !characterTransform)
                return false;

            Transform hitTransform = hitCollider.transform;
            return hitTransform == characterTransform || hitTransform.IsChildOf(characterTransform);
        }
    }

    internal struct GroundProbeDebugData
    {
        public const int MaxSupplementaryRays = 8;

        public bool HasSurfaceHit;
        public RaycastHit SurfaceHit;
        public float SlopeAngle;
        public Vector3 CapsuleTop;
        public Vector3 CapsuleBottom;
        public float CapsuleCastRadius;
        public float CapsuleCastDistance;
        public readonly Vector3[] SupplementaryRayOrigins;
        public readonly Vector3[] SupplementaryRayDirections;
        public readonly float[] SupplementaryRayDistances;
        public readonly bool[] SupplementaryRayHits;
        public readonly RaycastHit[] SupplementaryRayHitInfos;
        public int SupplementaryRayCount;

        public GroundProbeDebugData(int maxRays)
        {
            HasSurfaceHit = false;
            SurfaceHit = default;
            SlopeAngle = 0f;
            CapsuleTop = Vector3.zero;
            CapsuleBottom = Vector3.zero;
            CapsuleCastRadius = 0f;
            CapsuleCastDistance = 0f;
            SupplementaryRayOrigins = new Vector3[maxRays];
            SupplementaryRayDirections = new Vector3[maxRays];
            SupplementaryRayDistances = new float[maxRays];
            SupplementaryRayHits = new bool[maxRays];
            SupplementaryRayHitInfos = new RaycastHit[maxRays];
            SupplementaryRayCount = 0;
        }
    }
}
