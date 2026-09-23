using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        private void ApplyMotorSettings()
        {
            if (!MotorSettings)
                return;

            Speed = MotorSettings.RunSpeed;
            SprintSpeed = MotorSettings.SprintSpeed;
            WalkSpeed = MotorSettings.WalkSpeed;
            CrouchSpeed = MotorSettings.CrouchSpeed;
            ProneSpeed = MotorSettings.ProneSpeed;
            GroundAcceleration = MotorSettings.GroundAcceleration;
            GroundDeceleration = MotorSettings.GroundDeceleration;
            AirAcceleration = MotorSettings.AirAcceleration;
            AirDeceleration = MotorSettings.AirDeceleration;
            JumpingForce = MotorSettings.JumpingForce;
            VariableJumpHeight = MotorSettings.VariableJumpHeight;
            JumpCutMultiplier = MotorSettings.JumpCutMultiplier;
            FallGravityMultiplier = MotorSettings.FallGravityMultiplier;
            CanMoveWhileJumping = MotorSettings.CanMoveWhileJumping;
            CoyoteTime = MotorSettings.CoyoteTime;
            JumpBufferTime = MotorSettings.JumpBufferTime;
            ParkourBufferTime = MotorSettings.ParkourBufferTime;
            GravityScale = MotorSettings.GravityScale;
            MaxFallSpeed = MotorSettings.MaxFallSpeed;
            JumpGraceDuration = MotorSettings.JumpGraceDuration;
            CrouchCapsuleHeight = MotorSettings.CrouchCapsuleHeight;
            ProneCapsuleHeight = MotorSettings.ProneCapsuleHeight;
            StanceTransitionSpeed = MotorSettings.StanceTransitionSpeed;
            SlideDuration = MotorSettings.SlideDuration;
            SlideStartSpeed = MotorSettings.SlideStartSpeed;
            SlideEndSpeed = MotorSettings.SlideEndSpeed;
            SlideSteeringStrength = MotorSettings.SlideSteeringStrength;
            SlideCooldownDuration = MotorSettings.SlideCooldownDuration;
            MinimumSlideInputSpeed = MotorSettings.MinimumSlideInputSpeed;
            MaxSlopeSlideSpeed = MotorSettings.MaxSlopeSlideSpeed;
            MaxSlopeAngle = MotorSettings.MaxSlopeAngle;
            MaxStairsAngle = MotorSettings.MaxStairsAngle;
            GroundProbeRadiusScale = MotorSettings.GroundProbeRadiusScale;
            GroundCheckDistance = MotorSettings.GroundCheckDistance;
            GroundSnapDistance = MotorSettings.GroundSnapDistance;
            GroundStickForce = MotorSettings.GroundStickForce;
            StepHeight = MotorSettings.StepHeight;
            StepCheckDistance = MotorSettings.StepCheckDistance;
            StepProbeRadiusScale = MotorSettings.StepProbeRadiusScale;
            CeilingCheckDistance = MotorSettings.CeilingCheckDistance;
            CeilingProbeRadiusScale = MotorSettings.CeilingProbeRadiusScale;
            StanceClearanceRadiusScale = MotorSettings.StanceClearanceRadiusScale;
            UseSupplementaryGroundRays = MotorSettings.UseSupplementaryGroundRays;
            SupplementaryRaySpread = MotorSettings.SupplementaryRaySpread;
            GroundProbeLiftOffset = MotorSettings.GroundProbeLiftOffset;
            GroundProbeEpsilon = MotorSettings.GroundProbeEpsilon;
            UphillSlopeSpeedMultiplier = MotorSettings.UphillSlopeSpeedMultiplier;
            DownhillSlopeSpeedMultiplier = MotorSettings.DownhillSlopeSpeedMultiplier;
            SlideForce = MotorSettings.SlideForce;
            Alignment = MotorSettings.SlopeAlignment;
            AlignToSlopeNormal = MotorSettings.AlignToSlopeNormal;
            ExternalForceDrag = MotorSettings.ExternalForceDrag;
            AirborneLaunchVelocityThreshold = MotorSettings.AirborneLaunchVelocityThreshold;
            FallDetectionVelocityThreshold = MotorSettings.FallDetectionVelocityThreshold;
        }

        private void ValidateMotorValues()
        {
            Speed = Mathf.Max(0f, Speed);
            SprintSpeed = Mathf.Max(0f, SprintSpeed);
            WalkSpeed = Mathf.Max(0f, WalkSpeed);
            CrouchSpeed = Mathf.Max(0f, CrouchSpeed);
            ProneSpeed = Mathf.Max(0f, ProneSpeed);
            GroundAcceleration = Mathf.Max(0f, GroundAcceleration);
            GroundDeceleration = Mathf.Max(0f, GroundDeceleration);
            AirAcceleration = Mathf.Max(0f, AirAcceleration);
            AirDeceleration = Mathf.Max(0f, AirDeceleration);
            JumpingForce = Mathf.Max(0f, JumpingForce);
            JumpCutMultiplier = Mathf.Clamp(JumpCutMultiplier, 0.05f, 1f);
            FallGravityMultiplier = Mathf.Max(1f, FallGravityMultiplier);
            MovementEventSpeedThreshold = Mathf.Max(0f, MovementEventSpeedThreshold);
            CoyoteTime = Mathf.Max(0f, CoyoteTime);
            JumpBufferTime = Mathf.Max(0f, JumpBufferTime);
            ParkourBufferTime = Mathf.Max(0f, ParkourBufferTime);
            GravityScale = Mathf.Max(0.01f, GravityScale);
            MaxFallSpeed = Mathf.Max(0f, MaxFallSpeed);
            DashDuration = Mathf.Max(0f, DashDuration);
            DashLength = Mathf.Max(0f, DashLength);
            DashCooldownDuration = Mathf.Max(0f, DashCooldownDuration);
            CrouchCapsuleHeight = Mathf.Max(0.1f, CrouchCapsuleHeight);
            ProneCapsuleHeight = Mathf.Max(0.1f, ProneCapsuleHeight);
            StanceTransitionSpeed = Mathf.Max(0f, StanceTransitionSpeed);
            SlideDuration = Mathf.Max(0.05f, SlideDuration);
            SlideStartSpeed = Mathf.Max(0f, SlideStartSpeed);
            SlideEndSpeed = Mathf.Max(0f, SlideEndSpeed);
            SlideSteeringStrength = Mathf.Max(0f, SlideSteeringStrength);
            SlideCooldownDuration = Mathf.Max(0f, SlideCooldownDuration);
            MinimumSlideInputSpeed = Mathf.Max(0f, MinimumSlideInputSpeed);
            GroundCheckDistance = Mathf.Max(0.01f, GroundCheckDistance);
            GroundSnapDistance = Mathf.Max(0f, GroundSnapDistance);
            GroundStickForce = Mathf.Max(0f, GroundStickForce);
            StepHeight = Mathf.Max(0.01f, StepHeight);
            StepCheckDistance = Mathf.Max(0.01f, StepCheckDistance);
            CeilingCheckDistance = Mathf.Max(0f, CeilingCheckDistance);
            SlideForce = Mathf.Max(0f, SlideForce);
            Alignment = Mathf.Max(0f, Alignment);
            ExternalForceDrag = Mathf.Max(0f, ExternalForceDrag);
            JumpGraceDuration = Mathf.Max(0f, JumpGraceDuration);
            MaxSlopeSlideSpeed = Mathf.Max(0f, MaxSlopeSlideSpeed);
            GroundProbeLiftOffset = Mathf.Max(0f, GroundProbeLiftOffset);
            GroundProbeEpsilon = Mathf.Max(0f, GroundProbeEpsilon);
            AirborneLaunchVelocityThreshold = Mathf.Max(0f, AirborneLaunchVelocityThreshold);
            FallDetectionVelocityThreshold = Mathf.Max(0f, FallDetectionVelocityThreshold);
            VaultGroundOffset = Mathf.Max(0f, VaultGroundOffset);
            AirDashDownwardBoost = Mathf.Max(0f, AirDashDownwardBoost);
        }

        private void ApplyGravityScale(float deltaTime)
        {
            if (Mathf.Approximately(GravityScale, 1f) || !RigidBody || !RigidBody.useGravity)
                return;

            RigidBody.AddForce(Physics.gravity * (GravityScale - 1f), ForceMode.Acceleration);
        }

        private void ClampFallSpeed()
        {
            if (MaxFallSpeed <= 0f || !RigidBody)
                return;

            Vector3 velocity = RigidBody.linearVelocity;
            if (velocity.y >= -MaxFallSpeed)
                return;

            velocity.y = -MaxFallSpeed;
            RigidBody.linearVelocity = velocity;
        }
    }
}
