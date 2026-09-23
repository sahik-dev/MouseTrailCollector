using System.Text;
using UnityEngine;
#if CC_TMP_AVAILABLE
using TMPro;
#endif

namespace CharacterMovement
{
    public partial class PlayerController
    {
        [Header("Debug")]
#if CC_TMP_AVAILABLE
        [Tooltip("Optional TextMeshPro label that shows the current state name at runtime.")]
        [SerializeField] private TextMeshProUGUI _stateLabel;
#endif

        [Header("Debug Tools")]
        [Tooltip("Master switch for the debug overlay and all scene gizmos. Turn off for release builds; "
                 + "the debug code then costs nothing.")]
        [SerializeField] private bool _enableDebugTools = true;
        [Tooltip("Draws the on-screen state readout during play.")]
        [SerializeField] private bool _showDebugOverlay = true;
        [Tooltip("Keeps drawing gizmos when the character is not selected in the hierarchy. Useful while "
                 + "tuning, noisy in a busy scene.")]
        [SerializeField] private bool _drawGizmosWhenNotSelected;
        [Tooltip("Draws the ground sweep and supplementary rays, coloured by whether they found walkable "
                 + "ground.")]
        [SerializeField] private bool _drawGroundProbeGizmos = true;
        [Tooltip("Draws the step-up probes and the resolved step height.")]
        [SerializeField] private bool _drawStepUpGizmos = true;
        [Tooltip("Draws the current rigidbody velocity as an arrow.")]
        [SerializeField] private bool _drawVelocityGizmos = true;
        [Tooltip("Draws the requested movement direction as an arrow.")]
        [SerializeField] private bool _drawMovementGizmos = true;
        [Tooltip("Draws the normal of the surface under the character.")]
        [SerializeField] private bool _drawSurfaceNormalGizmos = true;
        [Tooltip("Length multiplier for the velocity and movement arrows.")]
        [SerializeField, Min(0.05f)] private float _debugVectorScale = 0.35f;
        [Tooltip("Colour for probes that found walkable ground.")]
        [SerializeField] private Color _groundHitColor = new Color(0.2f, 1f, 0.3f, 1f);
        [Tooltip("Colour for probes that found nothing, or found an unwalkable surface.")]
        [SerializeField] private Color _groundMissColor = new Color(1f, 0.3f, 0.3f, 1f);
        [Tooltip("Colour for the step-up probe gizmos.")]
        [SerializeField] private Color _stepUpColor = new Color(1f, 0.72f, 0.2f, 1f);
        [Tooltip("Colour for the velocity arrow.")]
        [SerializeField] private Color _velocityColor = new Color(0.95f, 0.15f, 1f, 1f);
        [Tooltip("Colour for the movement direction arrow.")]
        [SerializeField] private Color _movementColor = new Color(0.2f, 0.8f, 1f, 1f);

        private enum StepUpDebugResult
        {
            NotAttempted,
            NoMoveInput,
            NotGrounded,
            NoPlanarDirection,
            NoFootObstacle,
            ObstacleAboveStep,
            NoStepSurface,
            UnwalkableLanding,
            InvalidStepHeight,
            Stepped
        }

        private bool _debugLastIsGrounded;
        private bool _debugHasSurfaceHit;
        private RaycastHit _debugSurfaceHit;
        private float _debugLastSlopeAngle;
        private Vector3 _debugLastMoveDirection;
        private Vector3 _debugLastAppliedVelocity;

        private Vector3 _debugCapsuleTop;
        private Vector3 _debugCapsuleBottom;
        private float _debugCapsuleCastRadius;
        private float _debugCapsuleCastDistance;
        private readonly Vector3[] _debugSupplementaryRayOrigins = new Vector3[8];
        private readonly Vector3[] _debugSupplementaryRayDirections = new Vector3[8];
        private readonly float[] _debugSupplementaryRayDistances = new float[8];
        private readonly bool[] _debugSupplementaryRayHits = new bool[8];
        private readonly RaycastHit[] _debugSupplementaryRayHitInfos = new RaycastHit[8];
        private int _debugSupplementaryRayCount;

        private StepUpDebugResult _debugStepUpResult;
        private float _debugStepHeight;
        private float _debugStepCheckDistance;
        private float _debugStepMaxHeight;
        private Vector3 _debugStepDirection;
        private Vector3 _debugStepOrigin;
        private Vector3 _debugStepAboveOrigin;
        private Vector3 _debugStepProbeOrigin;
        private bool _debugStepFootBlocked;
        private bool _debugStepHeadBlocked;
        private bool _debugStepProbeHit;
        private bool _debugStepLandingWalkable;
        private RaycastHit _debugStepHit;

        private string _debugPreviousStateName = "None";
        private string _debugCurrentStateName = "None";
        private float _debugLastStateChangeTime;
        private readonly StringBuilder _debugOverlayBuilder = new StringBuilder(512);
        private GUIStyle _debugOverlayStyle;

        public void SetStateLabel(string label)
        {
#if CC_TMP_AVAILABLE
            if (_stateLabel) _stateLabel.SetText(label);
#endif
        }

        public void SetDebugOverlayVisible(bool visible) => _showDebugOverlay = visible;

        public string GetDebugSummary()
        {
            _debugOverlayBuilder.Clear();
            BuildDebugOverlayText(_debugOverlayBuilder);
            return _debugOverlayBuilder.ToString();
        }

        private void OnStateChangedDebug(State previous, State next)
        {
            _debugPreviousStateName = previous?.GetType().Name ?? "None";
            _debugCurrentStateName = next?.GetType().Name ?? "None";
            _debugLastStateChangeTime = Time.time;
        }

        private void OnGUI()
        {
            if (!_enableDebugTools || !_showDebugOverlay || !Application.isPlaying) return;
            EnsureDebugOverlayStyle();
            _debugOverlayBuilder.Clear();
            BuildDebugOverlayText(_debugOverlayBuilder);
            GUI.Box(new Rect(10f, 10f, 460f, 240f), _debugOverlayBuilder.ToString(), _debugOverlayStyle);
        }

        private void EnsureDebugOverlayStyle()
        {
            if (_debugOverlayStyle != null) return;
            _debugOverlayStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 12,
                richText = false,
                wordWrap = false,
                padding = new RectOffset(8, 8, 8, 8)
            };
        }

        private void BuildDebugOverlayText(StringBuilder builder)
        {
            builder.AppendLine("Character Controller Debug");
            builder.Append("State: ").Append(_debugCurrentStateName)
                .Append(" (prev: ").Append(_debugPreviousStateName).AppendLine(")");
            builder.Append("Last Transition: ").Append(Time.time - _debugLastStateChangeTime).AppendLine("s ago");
            builder.Append("Grounded: ").Append(_debugLastIsGrounded)
                .Append(" | Coyote: ").Append(IsCoyoteTimeActive)
                .Append(" | Slope: ").Append(_debugLastSlopeAngle.ToString("F1")).AppendLine(" deg");
            builder.Append("Velocity: ").Append(RigidBody ? RigidBody.linearVelocity.ToString("F3") : "n/a").AppendLine();
            builder.Append("Applied Vel: ").Append(_debugLastAppliedVelocity.ToString("F3")).AppendLine();
            builder.Append("Move Dir: ").Append(_debugLastMoveDirection.ToString("F3")).AppendLine();
            builder.Append("StepUp: ").Append(_debugStepUpResult)
                .Append(" | Height: ").Append(_debugStepHeight.ToString("F3")).AppendLine("m");
            builder.Append("Step Flags: foot=")
                .Append(_debugStepFootBlocked)
                .Append(", headBlocked=")
                .Append(_debugStepHeadBlocked)
                .Append(", probeHit=")
                .Append(_debugStepProbeHit)
                .Append(", walkable=")
                .Append(_debugStepLandingWalkable);
        }

        private void OnDrawGizmos()
        {
            if (_drawGizmosWhenNotSelected)
                DrawDebugGizmos();
        }

        private void OnDrawGizmosSelected()
        {
            if (!_drawGizmosWhenNotSelected)
                DrawDebugGizmos();
        }

        private void DrawDebugGizmos()
        {
            if (!_enableDebugTools || !Application.isPlaying) return;

            if (_drawGroundProbeGizmos && _groundProbingEnabled)
            {
                Vector3 castDirection = Vector3.down;
                Gizmos.color = _debugHasSurfaceHit ? _groundHitColor : _groundMissColor;
                Gizmos.DrawWireSphere(_debugCapsuleTop, _debugCapsuleCastRadius);
                Gizmos.DrawWireSphere(_debugCapsuleBottom, _debugCapsuleCastRadius);
                Gizmos.DrawLine(_debugCapsuleTop, _debugCapsuleBottom);
                Gizmos.DrawWireSphere(_debugCapsuleTop + castDirection * _debugCapsuleCastDistance, _debugCapsuleCastRadius);
                Gizmos.DrawWireSphere(_debugCapsuleBottom + castDirection * _debugCapsuleCastDistance, _debugCapsuleCastRadius);
                Gizmos.DrawLine(_debugCapsuleTop, _debugCapsuleTop + castDirection * _debugCapsuleCastDistance);
                Gizmos.DrawLine(_debugCapsuleBottom, _debugCapsuleBottom + castDirection * _debugCapsuleCastDistance);

                for (int i = 0; i < _debugSupplementaryRayCount && i < _debugSupplementaryRayOrigins.Length; i++)
                {
                    Vector3 origin = _debugSupplementaryRayOrigins[i];
                    Vector3 end = origin + _debugSupplementaryRayDirections[i] * _debugSupplementaryRayDistances[i];
                    Gizmos.color = _debugSupplementaryRayHits[i] ? _groundHitColor : _groundMissColor;
                    Gizmos.DrawLine(origin, end);
                    if (_debugSupplementaryRayHits[i])
                    {
                        Gizmos.DrawSphere(_debugSupplementaryRayHitInfos[i].point, 0.02f);
                        if (_drawSurfaceNormalGizmos)
                        {
                            Gizmos.DrawLine(
                                _debugSupplementaryRayHitInfos[i].point,
                                _debugSupplementaryRayHitInfos[i].point + _debugSupplementaryRayHitInfos[i].normal * 0.25f
                            );
                        }
                    }
                }

                if (_debugHasSurfaceHit)
                {
                    Gizmos.color = _groundHitColor;
                    Gizmos.DrawSphere(_debugSurfaceHit.point, 0.03f);
                    if (_drawSurfaceNormalGizmos)
                    {
                        Gizmos.DrawLine(_debugSurfaceHit.point, _debugSurfaceHit.point + _debugSurfaceHit.normal * 0.35f);
                    }
                }
            }

            if (_drawStepUpGizmos)
            {
                Gizmos.color = _stepUpColor;
                if (_debugStepDirection.sqrMagnitude > 0.0001f && _debugStepCheckDistance > 0.001f)
                {
                    Gizmos.DrawLine(_debugStepOrigin, _debugStepOrigin + _debugStepDirection * _debugStepCheckDistance);
                    Gizmos.DrawLine(_debugStepAboveOrigin, _debugStepAboveOrigin + _debugStepDirection * _debugStepCheckDistance);
                }

                float probeDistance = Mathf.Max(0.05f, _debugStepMaxHeight + 0.05f);
                Gizmos.DrawLine(_debugStepProbeOrigin, _debugStepProbeOrigin + Vector3.down * probeDistance);
                if (_debugStepProbeHit)
                {
                    Gizmos.DrawSphere(_debugStepHit.point, 0.03f);
                    if (_drawSurfaceNormalGizmos)
                        Gizmos.DrawLine(_debugStepHit.point, _debugStepHit.point + _debugStepHit.normal * 0.3f);
                }
            }

            if (_drawVelocityGizmos && RigidBody)
                DrawVectorGizmo(transform.position, RigidBody.linearVelocity * _debugVectorScale, _velocityColor);

            if (_drawMovementGizmos)
            {
                DrawVectorGizmo(
                    transform.position + Vector3.up * 0.05f,
                    _debugLastMoveDirection * (Mathf.Max(1f, Speed) * _debugVectorScale),
                    _movementColor
                );
            }
        }

        private static void DrawVectorGizmo(Vector3 origin, Vector3 vector, Color color)
        {
            if (vector.sqrMagnitude < 0.0001f) return;
            Gizmos.color = color;
            Vector3 end = origin + vector;
            Gizmos.DrawLine(origin, end);
            Vector3 back = -vector.normalized * 0.15f;
            Vector3 right = Vector3.Cross(vector.normalized, Vector3.up);
            if (right.sqrMagnitude < 0.0001f)
                right = Vector3.Cross(vector.normalized, Vector3.right);
            right.Normalize();
            Gizmos.DrawLine(end, end + back + right * 0.06f);
            Gizmos.DrawLine(end, end + back - right * 0.06f);
        }
    }
}
