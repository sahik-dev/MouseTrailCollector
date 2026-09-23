using UnityEngine;

namespace CharacterMovement
{
    public interface IMovingPlatform
    {
        Transform PlatformTransform { get; }
        Vector3 LinearVelocity { get; }
        Vector3 AngularVelocity { get; }
        Vector3 GetVelocityAtPoint(Vector3 worldPoint);
    }
}
