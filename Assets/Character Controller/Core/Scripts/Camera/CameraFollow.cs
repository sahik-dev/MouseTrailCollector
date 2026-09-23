using UnityEngine;
using UnityEngine.InputSystem;

namespace CharacterMovement
{
    [RequireComponent(typeof(Camera))]
    /// <summary>
    /// A simple follow camera for testing the character controller and running the demo scene.
    /// </summary>
    /// <remarks>
    /// Deliberately not a gameplay camera framework. Its only contract with the motor is calling
    /// <see cref="PlayerController.SetMainCameraTransform"/> so movement becomes camera-relative,
    /// which means any camera — your own, Cinemachine, or an add-on's — can replace it.
    /// </remarks>
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [Tooltip("If Target is not assigned, search this component's scene for one PlayerController at startup. Assign Target explicitly for production, split-screen, additive scenes, or multiplayer.")]
        [SerializeField] private bool autoFindTargetInScene = true;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.4f, 0f);
        [Tooltip("Lateral camera offset in local space (positive X = over right shoulder).")]
        [SerializeField] private Vector3 shoulderOffset = new Vector3(0.35f, 0f, 0f);

        [Header("Distance & Follow")]
        [Tooltip("How far the camera sits behind the pivot, in metres.")]
        [SerializeField, Min(0.1f)] private float distance = 5f;
        [Tooltip("How quickly the camera catches up to the target. Higher is tighter.")]
        [SerializeField, Min(1f)] private float followSpeed = 12f;

        [Header("Look - Mouse")]
        [Tooltip("Degrees of rotation per unit of mouse delta.")]
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.15f;
        [Tooltip("Caps mouse delta per frame so a hitch cannot whip the camera around.")]
        [SerializeField, Min(0f)] private float maxMouseDeltaPerFrame = 120f;

        [Header("Look - Gamepad")]
        [Tooltip("Degrees per second at full stick deflection.")]
        [SerializeField, Min(0f)] private float gamepadSensitivity = 180f;
        [Tooltip("Stick movement below this is ignored.")]
        [SerializeField, Range(0f, 0.5f)] private float gamepadDeadzone = 0.15f;

        [Header("Look - Clamp")]
        [Tooltip("Lowest pitch angle in degrees. Negative looks down at the character.")]
        [SerializeField] private float minPitch = -20f;
        [Tooltip("Highest pitch angle in degrees.")]
        [SerializeField] private float maxPitch = 60f;
        [Tooltip("Pitch the camera starts at.")]
        [SerializeField] private float initialPitch = 20f;
        [Tooltip("Inverts vertical look input.")]
        [SerializeField] private bool invertY;

        [Header("Collision")]
        [SerializeField] private bool enableCollision = true;
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField, Min(0.05f)] private float collisionRadius = 0.3f;
        [Tooltip("How fast the camera retracts when blocked (units/sec).")]
        [SerializeField, Min(1f)] private float retractSpeed = 30f;
        [Tooltip("How fast the camera extends back out after a block clears (units/sec).")]
        [SerializeField, Min(0.1f)] private float extendSpeed = 4f;

        [Header("Soft Lock-On")]
        [SerializeField] private bool enableLockOn = true;
        [Tooltip("0 = ignore the lock target, 1 = full yaw alignment toward target.")]
        [SerializeField, Range(0f, 1f)] private float lockOnInfluence = 0.65f;
        [SerializeField, Min(0.1f)] private float lockOnLerpSpeed = 6f;
        [Tooltip("Optional pitch bias when locked on (degrees).")]
        [SerializeField, Range(-30f, 30f)] private float lockOnPitchBias = 8f;

        [Header("Auto Follow")]
        [Tooltip("Drift camera yaw behind the player when moving and the user is idle on look input.")]
        [SerializeField, Range(0f, 4f)] private float autoFollowYawSpeed = 1.2f;
        [Tooltip("Seconds after last look input before auto-follow kicks in.")]
        [SerializeField, Min(0f)] private float autoFollowIdleTime = 0.6f;

        public Transform LockOnTarget { get; set; }

        private Camera _camera;
        private float _yaw;
        private float _pitch;
        private float _currentDistance;
        private Vector3 _followVelocity;
        private float _idleTimer;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void Start()
        {
            if (!target && autoFindTargetInScene)
            {
                PlayerController player = SceneReferenceResolver.FindComponentInSameScene<PlayerController>(this);
                if (player)
                    target = player.transform;
            }

            if (target && target.TryGetComponent(out PlayerController controller))
                controller.SetMainCameraTransform(transform);

            Vector3 euler = transform.eulerAngles;
            _yaw = euler.y;
            _pitch = initialPitch;
            _currentDistance = distance;
        }

        private void LateUpdate()
        {
            if (!target)
                return;

            Vector2 lookDelta = ReadLookInput(out bool gamepadActive);
            ApplyLook(lookDelta, gamepadActive);
            ApplyAutoFollow(lookDelta.sqrMagnitude);
            ApplyLockOn();

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;
            Vector3 lateral = rotation * shoulderOffset;

            Vector3 cameraDirection = -(rotation * Vector3.forward);
            float targetDistance = ResolveCollisionDistance(pivot + lateral, cameraDirection);

            if (targetDistance < _currentDistance)
                _currentDistance = Mathf.MoveTowards(_currentDistance, targetDistance, retractSpeed * Time.deltaTime);
            else
                _currentDistance = Mathf.MoveTowards(_currentDistance, targetDistance, extendSpeed * Time.deltaTime);

            Vector3 desiredPosition = pivot + lateral + cameraDirection * _currentDistance;

            Vector3 smoothedPosition = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref _followVelocity,
                1f / followSpeed);

            transform.SetPositionAndRotation(smoothedPosition, rotation);
        }

        private Vector2 ReadLookInput(out bool gamepadActive)
        {
            gamepadActive = false;
            Vector2 result = Vector2.zero;

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 mouseDelta = mouse.delta.ReadValue();
                if (maxMouseDeltaPerFrame > 0f)
                    mouseDelta = Vector2.ClampMagnitude(mouseDelta, maxMouseDeltaPerFrame);
                result = mouseDelta * mouseSensitivity;
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                Vector2 stick = gamepad.rightStick.ReadValue();
                if (stick.sqrMagnitude > gamepadDeadzone * gamepadDeadzone)
                {
                    Vector2 stickDelta = stick * (gamepadSensitivity * Time.deltaTime);
                    if (stickDelta.sqrMagnitude > result.sqrMagnitude)
                    {
                        result = stickDelta;
                        gamepadActive = true;
                    }
                    else if (result.sqrMagnitude < 0.001f)
                    {
                        result = stickDelta;
                        gamepadActive = true;
                    }
                }
            }

            return result;
        }

        private void ApplyLook(Vector2 lookDelta, bool gamepadActive)
        {
            float yawDelta = lookDelta.x;
            float pitchDelta = invertY ? lookDelta.y : -lookDelta.y;

            _yaw += yawDelta;
            _pitch = Mathf.Clamp(_pitch + pitchDelta, minPitch, maxPitch);

            _idleTimer = lookDelta.sqrMagnitude > 0.0001f ? 0f : _idleTimer + Time.deltaTime;
        }

        private void ApplyAutoFollow(float lookDeltaSqr)
        {
            if (autoFollowYawSpeed <= 0f)
                return;

            if (_idleTimer < autoFollowIdleTime)
                return;

            if (!target.TryGetComponent(out PlayerController controller) || controller.RigidBody == null)
                return;

            Vector3 velocity = controller.RigidBody.linearVelocity;
            velocity.y = 0f;
            if (velocity.sqrMagnitude < 0.5f)
                return;

            float targetYaw = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
            _yaw = Mathf.LerpAngle(_yaw, targetYaw, autoFollowYawSpeed * Time.deltaTime);
        }

        private void ApplyLockOn()
        {
            if (!enableLockOn || lockOnInfluence <= 0f || LockOnTarget == null)
                return;

            Vector3 toTarget = LockOnTarget.position - (target.position + pivotOffset);
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f)
                return;

            float yawToTarget = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
            float blend = lockOnInfluence * lockOnLerpSpeed * Time.deltaTime;
            _yaw = Mathf.LerpAngle(_yaw, yawToTarget, blend);

            if (Mathf.Abs(lockOnPitchBias) > 0.01f)
                _pitch = Mathf.LerpAngle(_pitch, lockOnPitchBias, blend);
        }

        private float ResolveCollisionDistance(Vector3 castOrigin, Vector3 castDirection)
        {
            if (!enableCollision)
                return distance;

            if (Physics.SphereCast(castOrigin, collisionRadius, castDirection, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
                return Mathf.Max(hit.distance, collisionRadius);

            return distance;
        }
    }
}
