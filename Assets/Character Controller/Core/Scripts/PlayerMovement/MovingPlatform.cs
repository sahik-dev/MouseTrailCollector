using UnityEngine;

namespace CharacterMovement
{
    [AddComponentMenu("Character Controller/Core/Moving Platform")]
    public class MovingPlatform : MonoBehaviour, IMovingPlatform
    {
        [Tooltip("Rigidbody driving this platform, if it has one. Found on this GameObject if left empty.")]
        [SerializeField] private Rigidbody platformRigidbody;
        [Tooltip("Reads velocity from the Rigidbody when available. Turn off for platforms whose Rigidbody "
                 + "velocity does not reflect their real motion, such as animated kinematic platforms.")]
        [SerializeField] private bool preferRigidbodyVelocity = true;

        private Vector3 _previousPosition;
        private Quaternion _previousRotation;
        private Vector3 _linearVelocity;
        private Vector3 _angularVelocity;

        public Transform PlatformTransform => transform;
        public Vector3 LinearVelocity => ResolveLinearVelocity();
        public Vector3 AngularVelocity => ResolveAngularVelocity();

        private void Reset()
        {
            platformRigidbody = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            _previousPosition = transform.position;
            _previousRotation = transform.rotation;
            _linearVelocity = Vector3.zero;
            _angularVelocity = Vector3.zero;
        }

        private void FixedUpdate()
        {
            float deltaTime = Mathf.Max(Time.fixedDeltaTime, 0.0001f);
            Vector3 currentPosition = transform.position;
            Quaternion currentRotation = transform.rotation;

            _linearVelocity = (currentPosition - _previousPosition) / deltaTime;
            Quaternion deltaRotation = currentRotation * Quaternion.Inverse(_previousRotation);
            deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f)
                angle -= 360f;

            _angularVelocity = axis.sqrMagnitude > 0.0001f
                ? axis.normalized * (angle * Mathf.Deg2Rad / deltaTime)
                : Vector3.zero;

            _previousPosition = currentPosition;
            _previousRotation = currentRotation;
        }

        public Vector3 GetVelocityAtPoint(Vector3 worldPoint)
        {
            if (preferRigidbodyVelocity && platformRigidbody)
                return platformRigidbody.GetPointVelocity(worldPoint);

            return LinearVelocity + Vector3.Cross(AngularVelocity, worldPoint - transform.position);
        }

        private Vector3 ResolveLinearVelocity()
        {
            if (preferRigidbodyVelocity && platformRigidbody)
                return platformRigidbody.linearVelocity;

            return _linearVelocity;
        }

        private Vector3 ResolveAngularVelocity()
        {
            if (preferRigidbodyVelocity && platformRigidbody)
                return platformRigidbody.angularVelocity;

            return _angularVelocity;
        }
    }
}
