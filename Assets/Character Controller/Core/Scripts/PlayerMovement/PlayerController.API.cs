using System;
using UnityEngine;

namespace CharacterMovement
{
    public enum CharacterSpeedMode
    {
        Idle,
        Walk,
        Run,
        Sprint,
        Crouch,
        Prone,
        Slide,
        Air,
        Dash,
        Vault,
        Parkour
    }

    public interface ICharacterParkourState
    {
    }

    public readonly struct CharacterControllerStateSnapshot
    {
        public CharacterControllerStateSnapshot(
            string currentStateName,
            Type currentStateType,
            PlayerStance stance,
            bool grounded,
            Vector3 velocity,
            Vector3 planarVelocity,
            CharacterSpeedMode speedMode,
            float slopeAngle,
            bool hasSurfaceHit,
            RaycastHit surfaceHit,
            Transform platform)
        {
            CurrentStateName = currentStateName;
            CurrentStateType = currentStateType;
            Stance = stance;
            Grounded = grounded;
            Velocity = velocity;
            PlanarVelocity = planarVelocity;
            SpeedMode = speedMode;
            SlopeAngle = slopeAngle;
            HasSurfaceHit = hasSurfaceHit;
            SurfaceHit = surfaceHit;
            Platform = platform;
        }

        public string CurrentStateName { get; }
        public Type CurrentStateType { get; }
        public PlayerStance Stance { get; }
        public bool Grounded { get; }
        public Vector3 Velocity { get; }
        public Vector3 PlanarVelocity { get; }
        public CharacterSpeedMode SpeedMode { get; }
        public float SlopeAngle { get; }
        public bool HasSurfaceHit { get; }
        public RaycastHit SurfaceHit { get; }
        public Transform Platform { get; }
    }

    public partial class PlayerController
    {
        private bool _movementEnabled = true;
        private bool _lookEnabled = true;

        public bool IsMovementEnabled => _movementEnabled;
        public bool IsLookEnabled => _lookEnabled;
        public CharacterControllerStateSnapshot StateSnapshot => GetStateSnapshot();

        public CharacterControllerStateSnapshot GetStateSnapshot()
        {
            State state = CurrentState;
            bool grounded = IsGrounded();
            Vector3 velocity = RigidBody ? RigidBody.linearVelocity : Vector3.zero;
            Vector3 planarVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            bool hasSurfaceHit = TryGetCurrentSurfaceHit(out RaycastHit surfaceHit);
            float slopeAngle = hasSurfaceHit ? Vector3.Angle(surfaceHit.normal, Vector3.up) : 0f;

            return new CharacterControllerStateSnapshot(
                state?.GetType().Name ?? "None",
                state?.GetType(),
                CurrentStance,
                grounded,
                velocity,
                planarVelocity,
                ToSpeedMode(MovementState),
                slopeAngle,
                hasSurfaceHit,
                surfaceHit,
                CurrentPlatformTransform);
        }

        public void SetMovementEnabled(bool isEnabled)
        {
            _movementEnabled = isEnabled;
            if (!isEnabled)
                ClearBufferedInputs();
        }

        public void SetLookEnabled(bool isEnabled)
        {
            _lookEnabled = isEnabled;
        }

        /// <summary>
        /// Applies an instant velocity change that locomotion will not immediately cancel.
        /// </summary>
        /// <remarks>
        /// This is the entry point gameplay systems should use for knockback, explosions, recoil
        /// pushback and launch pads. The impulse is tracked separately from locomotion velocity and
        /// bleeds off at <see cref="ExternalForceDrag"/>, so the character keeps steering normally
        /// while being pushed instead of having the push erased on the next physics step.
        /// </remarks>
        /// <example>
        /// <code>
        /// Vector3 away = (controller.transform.position - blastCentre).normalized;
        /// controller.AddImpulse(away * 12f + Vector3.up * 4f);
        /// </code>
        /// </example>
        public void AddImpulse(Vector3 velocityChange)
        {
            AddExternalForce(velocityChange);
        }

        /// <summary>
        /// Adds a raw Rigidbody force. Prefer <see cref="AddImpulse"/> for gameplay pushes.
        /// </summary>
        /// <remarks>
        /// Horizontal components are overwritten by locomotion on the next physics step, so this is
        /// only appropriate for continuous physics such as wind or buoyancy applied every step, or
        /// for purely vertical forces.
        /// </remarks>
        public void AddForce(Vector3 force, ForceMode forceMode = ForceMode.Force)
        {
            if (RigidBody)
                RigidBody.AddForce(force, forceMode);
        }

        /// <summary>
        /// Velocity currently being contributed by external systems, on top of locomotion.
        /// </summary>
        public Vector3 ExternalVelocity => _externalVelocity;

        /// <summary>
        /// Replaces the external velocity outright, rather than adding to it.
        /// Use for effects that own the push completely, such as a conveyor or a wind volume.
        /// </summary>
        public void SetExternalVelocity(Vector3 velocity)
        {
            AddExternalForce(velocity, false);
        }

        /// <summary>Cancels any external velocity immediately.</summary>
        public void ClearExternalVelocity()
        {
            AddExternalForce(Vector3.zero, false);
        }

        /// <summary>
        /// Overwrites the rigidbody velocity directly, bypassing the external velocity system.
        /// Locomotion will start correcting the horizontal part on the next physics step.
        /// </summary>
        public void SetVelocity(Vector3 velocity)
        {
            if (RigidBody)
                RigidBody.linearVelocity = velocity;
        }

        public void Teleport(Vector3 position)
        {
            Teleport(position, RigidBody ? RigidBody.rotation : transform.rotation);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (RigidBody)
            {
                RigidBody.position = position;
                RigidBody.rotation = rotation;
                RigidBody.linearVelocity = Vector3.zero;
                RigidBody.angularVelocity = Vector3.zero;
            }
            else
            {
                transform.SetPositionAndRotation(position, rotation);
            }

            ResetPlatformTracking();
            InvalidateGroundProbeCache();
        }

        public bool ForceStance(PlayerStance stance)
        {
            return TrySetStance(stance);
        }

        public bool TryStartSlide()
        {
            if (!CanStartSlide())
                return false;

            SwitchState(new PlayerSlideState(this));
            return true;
        }

        public bool TryJump()
        {
            if (!CanStartJump())
                return false;

            SwitchState(new JumpingState(this));
            return true;
        }

    }
}
