using UnityEngine;

namespace CharacterMovement
{
    /// <summary>
    /// A reusable movement feel preset. Assign one to <see cref="PlayerController.MotorSettings"/> to
    /// drive that character's tuning from a shared asset instead of per-instance values.
    /// </summary>
    /// <remarks>
    /// The controller copies these values on validate and on start, so editing the asset re-feels
    /// every character using it.
    /// <para>
    /// A preset describes how movement <i>feels</i>: speeds, acceleration, the jump arc, gravity,
    /// and the probe tuning underneath them. It deliberately does not describe which abilities a
    /// character has, or whether sprint is hold or toggle. Because a preset overwrites the
    /// controller every time it validates, anything stored here can never be overridden per
    /// character — so those choices stay on <see cref="PlayerController"/> where a designer can
    /// actually make them.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Character Controller/Core/Character Motor Settings", fileName = "CharacterMotorSettings")]
    public class CharacterMotorSettings : ScriptableObject
    {
        [Header("Movement Speeds")]
        [SerializeField, Min(0f)] private float runSpeed = 5f;
        [Tooltip("Target speed while sprinting. An absolute speed, not a bonus added to Run Speed.")]
        [SerializeField, Min(0f)] private float sprintSpeed = 8f;
        [Tooltip("Target speed while the walk modifier is held.")]
        [SerializeField, Min(0f)] private float walkSpeed = 2f;
        [Tooltip("Target speed while crouched.")]
        [SerializeField, Min(0f)] private float crouchSpeed = 2.4f;
        [Tooltip("Target speed while prone.")]
        [SerializeField, Min(0f)] private float proneSpeed = 1.2f;

        [Header("Acceleration")]
        [Tooltip("How quickly the character reaches its target speed, in m/s squared.")]
        [SerializeField, Min(0f)] private float groundAcceleration = 38f;
        [Tooltip("How quickly the character slows when input stops, in m/s squared.")]
        [SerializeField, Min(0f)] private float groundDeceleration = 44f;
        [Tooltip("How quickly the character reaches its target speed while airborne.")]
        [SerializeField, Min(0f)] private float airAcceleration = 12f;
        [Tooltip("How quickly airborne speed bleeds off with no input. Low values preserve jump momentum.")]
        [SerializeField, Min(0f)] private float airDeceleration = 2f;

        [Header("Jump And Fall")]
        [SerializeField, Min(0f)]
        [Tooltip("Upward speed applied at launch, in m/s.")]
        private float jumpingForce = 8f;
        [SerializeField]
        [Tooltip("Releasing the jump button while rising cuts the jump short, giving tap-versus-hold "
                 + "height control.")]
        private bool variableJumpHeight = true;
        [SerializeField, Range(0.05f, 1f)]
        [Tooltip("How much upward speed survives an early jump release. 1 disables the cut.")]
        private float jumpCutMultiplier = 0.5f;
        [SerializeField, Min(1f)]
        [Tooltip("Extra gravity while falling, on top of Gravity Scale. Above 1 makes descents feel "
                 + "weightier than ascents.")]
        private float fallGravityMultiplier = 1f;
        [SerializeField] private bool canMoveWhileJumping = true;
        [Tooltip("Grace period after walking off a ledge during which a jump still works.")]
        [SerializeField, Min(0f)] private float coyoteTime = 0.15f;
        [Tooltip("How long a jump press is remembered so it can fire on landing.")]
        [SerializeField, Min(0f)] private float jumpBufferTime = 0.12f;
        [Tooltip("How long a jump press stays available to traversal actions such as vaulting.")]
        [SerializeField, Min(0f)] private float parkourBufferTime = 0.12f;
        [SerializeField, Min(0.01f)] private float gravityScale = 1f;
        [SerializeField, Min(0f)] private float maxFallSpeed = 28f;
        [SerializeField, Min(0f)]
        [Tooltip("Protected window right after launch where ground stick, ground snapping and coyote "
                 + "refresh stay off so the jump cannot be cancelled by nearby ground.")]
        private float jumpGraceDuration = 0.08f;

        [Header("Stance")]
        [Tooltip("Capsule height while crouched.")]
        [SerializeField, Min(0.1f)] private float crouchCapsuleHeight = 1.15f;
        [Tooltip("Capsule height while prone.")]
        [SerializeField, Min(0.1f)] private float proneCapsuleHeight = 0.55f;
        [Tooltip("How fast the capsule resizes between stances. 0 snaps instantly.")]
        [SerializeField, Min(0f)] private float stanceTransitionSpeed = 14f;

        [Header("Slide")]
        [Tooltip("How long a slide lasts before returning to normal locomotion.")]
        [SerializeField, Min(0.05f)] private float slideDuration = 0.75f;
        [Tooltip("Speed at the start of a slide.")]
        [SerializeField, Min(0f)] private float slideStartSpeed = 9f;
        [Tooltip("Speed at the end of a slide.")]
        [SerializeField, Min(0f)] private float slideEndSpeed = 2.5f;
        [Tooltip("How much the player can steer mid-slide. 0 locks the direction.")]
        [SerializeField, Min(0f)] private float slideSteeringStrength = 0.35f;
        [SerializeField, Min(0f)] private float slideCooldownDuration = 0.5f;
        [SerializeField, Min(0f)] private float minimumSlideInputSpeed = 5.5f;
        [SerializeField, Min(0f)]
        [Tooltip("Speed cap while sliding down a slope too steep to stand on.")]
        private float maxSlopeSlideSpeed = 10f;

        [Header("Ground And Slopes")]
        [Tooltip("Steepest surface the character can stand and walk on.")]
        [SerializeField, Range(0f, 90f)] private float maxSlopeAngle = 45f;
        [Tooltip("Steepest walkable angle for colliders on the Stairs layer.")]
        [SerializeField, Range(0f, 90f)] private float maxStairsAngle = 60f;
        [Tooltip("Ground probe width as a fraction of the capsule radius.")]
        [SerializeField, Range(0.5f, 1f)] private float groundProbeRadiusScale = 0.95f;
        [Tooltip("How far below the feet still counts as grounded.")]
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.15f;
        [Tooltip("How far the character is pulled down to stay attached over crests and down stairs. 0 "
                 + "disables snapping.")]
        [SerializeField, Min(0f)] private float groundSnapDistance = 0.18f;
        [Tooltip("Downward acceleration while grounded that keeps contact on slopes and platforms. Never "
                 + "applied while rising.")]
        [SerializeField, Min(0f)] private float groundStickForce = 24f;
        [Tooltip("Tallest step the character can climb without jumping.")]
        [SerializeField, Min(0.01f)] private float stepHeight = 0.35f;
        [Tooltip("How far ahead to look for a step.")]
        [SerializeField, Min(0.01f)] private float stepCheckDistance = 0.2f;
        [SerializeField, Range(0.1f, 1f)] private float stepProbeRadiusScale = 0.85f;
        [SerializeField, Min(0f)] private float ceilingCheckDistance = 0.05f;
        [SerializeField, Range(0.5f, 1f)]
        [Tooltip("Width of the ceiling probe as a fraction of the capsule radius.")]
        private float ceilingProbeRadiusScale = 0.95f;
        [SerializeField, Range(0.5f, 1f)]
        [Tooltip("Width of the stand-up clearance check as a fraction of the capsule radius.")]
        private float stanceClearanceRadiusScale = 0.95f;
        [SerializeField]
        [Tooltip("Casts extra downward rays as well as the main sweep, keeping footing on grates, "
                 + "stair noses and narrow ledges.")]
        private bool useSupplementaryGroundRays = true;
        [SerializeField, Range(0f, 1f)]
        [Tooltip("How far the supplementary rays sit from the capsule centre, as a fraction of the "
                 + "probe radius.")]
        private float supplementaryRaySpread = 0.3f;
        [SerializeField, Min(0f)]
        [Tooltip("How far the ground probe starts above the capsule before sweeping down.")]
        private float groundProbeLiftOffset = 0.05f;
        [SerializeField, Min(0f)]
        [Tooltip("Extra reach added to the probe rays, absorbing float error at contact.")]
        private float groundProbeEpsilon = 0.05f;
        [SerializeField, Range(0.1f, 2f)] private float uphillSlopeSpeedMultiplier = 0.9f;
        [SerializeField, Range(0.1f, 2f)] private float downhillSlopeSpeedMultiplier = 1.05f;
        [Tooltip("Acceleration pulling the character down slopes steeper than Max Slope Angle.")]
        [SerializeField, Min(0f)] private float slideForce = 15f;
        [Tooltip("How fast the character tilts toward the slope normal.")]
        [SerializeField, Min(0f)] private float slopeAlignment = 5f;
        [Tooltip("Tilts the character to match the slope it stands on. Suits third-person characters; "
                 + "usually off for first-person.")]
        [SerializeField] private bool alignToSlopeNormal = true;

        [Header("External Forces")]
        [SerializeField, Min(0f)] private float externalForceDrag = 5f;
        [SerializeField, Min(0f)]
        [Tooltip("Upward speed above which a grounded character is considered launched and hands "
                 + "over to the airborne state immediately.")]
        private float airborneLaunchVelocityThreshold = 0.1f;
        [SerializeField, Min(0f)]
        [Tooltip("Downward speed below which the character is considered to be falling.")]
        private float fallDetectionVelocityThreshold = 0.05f;

        public float RunSpeed => runSpeed;
        public float SprintSpeed => sprintSpeed;
        public float WalkSpeed => walkSpeed;
        public float CrouchSpeed => crouchSpeed;
        public float ProneSpeed => proneSpeed;
        public float GroundAcceleration => groundAcceleration;
        public float GroundDeceleration => groundDeceleration;
        public float AirAcceleration => airAcceleration;
        public float AirDeceleration => airDeceleration;
        public float JumpingForce => jumpingForce;
        public bool VariableJumpHeight => variableJumpHeight;
        public float JumpCutMultiplier => jumpCutMultiplier;
        public float FallGravityMultiplier => fallGravityMultiplier;
        public bool CanMoveWhileJumping => canMoveWhileJumping;
        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;
        public float ParkourBufferTime => parkourBufferTime;
        public float GravityScale => gravityScale;
        public float MaxFallSpeed => maxFallSpeed;
        public float JumpGraceDuration => jumpGraceDuration;
        public float CrouchCapsuleHeight => crouchCapsuleHeight;
        public float ProneCapsuleHeight => proneCapsuleHeight;
        public float StanceTransitionSpeed => stanceTransitionSpeed;
        public float SlideDuration => slideDuration;
        public float SlideStartSpeed => slideStartSpeed;
        public float SlideEndSpeed => slideEndSpeed;
        public float SlideSteeringStrength => slideSteeringStrength;
        public float SlideCooldownDuration => slideCooldownDuration;
        public float MinimumSlideInputSpeed => minimumSlideInputSpeed;
        public float MaxSlopeSlideSpeed => maxSlopeSlideSpeed;
        public float MaxSlopeAngle => maxSlopeAngle;
        public float MaxStairsAngle => maxStairsAngle;
        public float GroundProbeRadiusScale => groundProbeRadiusScale;
        public float GroundCheckDistance => groundCheckDistance;
        public float GroundSnapDistance => groundSnapDistance;
        public float GroundStickForce => groundStickForce;
        public float StepHeight => stepHeight;
        public float StepCheckDistance => stepCheckDistance;
        public float StepProbeRadiusScale => stepProbeRadiusScale;
        public float CeilingCheckDistance => ceilingCheckDistance;
        public float CeilingProbeRadiusScale => ceilingProbeRadiusScale;
        public float StanceClearanceRadiusScale => stanceClearanceRadiusScale;
        public bool UseSupplementaryGroundRays => useSupplementaryGroundRays;
        public float SupplementaryRaySpread => supplementaryRaySpread;
        public float GroundProbeLiftOffset => groundProbeLiftOffset;
        public float GroundProbeEpsilon => groundProbeEpsilon;
        public float UphillSlopeSpeedMultiplier => uphillSlopeSpeedMultiplier;
        public float DownhillSlopeSpeedMultiplier => downhillSlopeSpeedMultiplier;
        public float SlideForce => slideForce;
        public float SlopeAlignment => slopeAlignment;
        public bool AlignToSlopeNormal => alignToSlopeNormal;
        public float ExternalForceDrag => externalForceDrag;
        public float AirborneLaunchVelocityThreshold => airborneLaunchVelocityThreshold;
        public float FallDetectionVelocityThreshold => fallDetectionVelocityThreshold;

        private void OnValidate()
        {
            runSpeed = Mathf.Max(0f, runSpeed);
            sprintSpeed = Mathf.Max(0f, sprintSpeed);
            walkSpeed = Mathf.Max(0f, walkSpeed);
            crouchSpeed = Mathf.Max(0f, crouchSpeed);
            proneSpeed = Mathf.Max(0f, proneSpeed);
            groundAcceleration = Mathf.Max(0f, groundAcceleration);
            groundDeceleration = Mathf.Max(0f, groundDeceleration);
            airAcceleration = Mathf.Max(0f, airAcceleration);
            airDeceleration = Mathf.Max(0f, airDeceleration);
            jumpingForce = Mathf.Max(0f, jumpingForce);
            jumpCutMultiplier = Mathf.Clamp(jumpCutMultiplier, 0.05f, 1f);
            fallGravityMultiplier = Mathf.Max(1f, fallGravityMultiplier);
            coyoteTime = Mathf.Max(0f, coyoteTime);
            jumpBufferTime = Mathf.Max(0f, jumpBufferTime);
            parkourBufferTime = Mathf.Max(0f, parkourBufferTime);
            gravityScale = Mathf.Max(0.01f, gravityScale);
            maxFallSpeed = Mathf.Max(0f, maxFallSpeed);
            crouchCapsuleHeight = Mathf.Max(0.1f, crouchCapsuleHeight);
            proneCapsuleHeight = Mathf.Max(0.1f, proneCapsuleHeight);
            stanceTransitionSpeed = Mathf.Max(0f, stanceTransitionSpeed);
            slideDuration = Mathf.Max(0.05f, slideDuration);
            slideStartSpeed = Mathf.Max(0f, slideStartSpeed);
            slideEndSpeed = Mathf.Max(0f, slideEndSpeed);
            slideSteeringStrength = Mathf.Max(0f, slideSteeringStrength);
            slideCooldownDuration = Mathf.Max(0f, slideCooldownDuration);
            minimumSlideInputSpeed = Mathf.Max(0f, minimumSlideInputSpeed);
            groundSnapDistance = Mathf.Max(0f, groundSnapDistance);
            groundStickForce = Mathf.Max(0f, groundStickForce);
            stepHeight = Mathf.Max(0.01f, stepHeight);
            stepCheckDistance = Mathf.Max(0.01f, stepCheckDistance);
            ceilingCheckDistance = Mathf.Max(0f, ceilingCheckDistance);
            slideForce = Mathf.Max(0f, slideForce);
            slopeAlignment = Mathf.Max(0f, slopeAlignment);
            externalForceDrag = Mathf.Max(0f, externalForceDrag);
            jumpGraceDuration = Mathf.Max(0f, jumpGraceDuration);
            maxSlopeSlideSpeed = Mathf.Max(0f, maxSlopeSlideSpeed);
            groundProbeLiftOffset = Mathf.Max(0f, groundProbeLiftOffset);
            groundProbeEpsilon = Mathf.Max(0f, groundProbeEpsilon);
            airborneLaunchVelocityThreshold = Mathf.Max(0f, airborneLaunchVelocityThreshold);
            fallDetectionVelocityThreshold = Mathf.Max(0f, fallDetectionVelocityThreshold);
        }
    }
}
