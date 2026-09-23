using UnityEngine;

namespace CharacterMovement
{
    /// <summary>
    /// Ping-pongs a platform between two points. Demo helper used by the generated movement gym;
    /// it is not part of the character motor.
    /// </summary>
    [AddComponentMenu("Character Controller/Core/Demo Moving Platform Mover")]
    public sealed class DemoMovingPlatformMover : MonoBehaviour
    {
        [Tooltip("Offset from the starting position the platform travels to, in local space.")]
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 0f, 3f);
        [Tooltip("Seconds for one leg of the round trip.")]
        [SerializeField, Min(0.1f)] private float duration = 2.5f;

        private Vector3 _startPosition;
        private Rigidbody _rigidbody;

        public Vector3 LocalOffset
        {
            get => localOffset;
            set => localOffset = value;
        }

        public float Duration
        {
            get => duration;
            set => duration = Mathf.Max(0.1f, value);
        }

        private void Awake()
        {
            _startPosition = transform.position;
            _rigidbody = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            float phase = Mathf.PingPong(Time.time / duration, 1f);
            Vector3 target = _startPosition + transform.TransformDirection(localOffset) * phase;

            if (_rigidbody && _rigidbody.isKinematic)
                _rigidbody.MovePosition(target);
            else
                transform.position = target;
        }
    }
}
