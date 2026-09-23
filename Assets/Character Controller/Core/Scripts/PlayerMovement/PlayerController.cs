using System;
using UnityEngine;

namespace CharacterMovement
{
    public enum PlayerStance
    {
        Standing,
        Crouching,
        Prone
    }

    public partial class PlayerController : StateController
    {

        [Header("References")]
        [field: SerializeField]
        [field: Tooltip("Rigidbody the motor drives. Added automatically if missing.")]
        public Rigidbody RigidBody { get; private set; }

        [field: SerializeField]
        [field: Tooltip("Default input source. Added automatically if missing. To drive the character "
                        + "from your own input stack, AI or network code instead, assign an "
                        + "ICharacterInputSource under Advanced.")]
        public InputHandler InputHandler { get; private set; }

        [field: SerializeField]
        [field: Tooltip("Collider used for grounding, step and clearance probes. Added automatically "
                        + "if missing.")]
        public CapsuleCollider CapsuleCollider { get; private set; }

        [field: SerializeField]
        [field: Tooltip("Optional. Only used as a fallback reference for CharacterAnimatorBridge; the "
                        + "controller works fine without an Animator.")]
        public Animator PlayerAnimator { get; private set; }

        [Header("Preset")]
        [field: SerializeField]
        [field: Tooltip("Optional tuning preset. When assigned, its values overwrite the movement "
                        + "settings below at edit time and on start, so one asset can re-feel the "
                        + "character. Leave empty to tune this character directly.")]
        public CharacterMotorSettings MotorSettings { get; private set; }

        [Header("Movement")]
        [field: SerializeField, Min(0f)]
        [field: Tooltip("Default ground speed, used when neither walk nor sprint is held.")]
        public float Speed { get; private set; } = 5f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Target speed while the walk modifier is held. Lower than Speed.")]
        public float WalkSpeed { get; private set; } = 2f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How quickly the character reaches its target speed, in m/s squared. "
                        + "Higher is snappier; lower feels heavier.")]
        public float GroundAcceleration { get; private set; } = 38f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How quickly the character slows down when input stops, in m/s squared. "
                        + "Usually a little higher than Ground Acceleration so stopping feels crisp.")]
        public float GroundDeceleration { get; private set; } = 44f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How fast the character turns to face its movement direction. Only used by "
                        + "third-person style facing; ignored when movement facing is disabled.")]
        public float RotationDamping { get; private set; } = 10f;

        [Header("Sprint")]
        [field: SerializeField]
        [field: Tooltip("Turn sprinting off entirely for this character. Gameplay systems can also "
                        + "deny it at runtime with MovementCapability.Sprint.")]
        public bool AllowSprint { get; private set; } = true;

        [field: SerializeField]
        [field: Tooltip("Hold: sprint only while the input is held. Toggle: a press switches "
                        + "sprinting on and off, and releasing the movement input ends it.")]
        public SprintActivationMode SprintActivation { get; private set; } = SprintActivationMode.Hold;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Target speed while sprinting. This is an absolute speed, not a bonus added "
                        + "to Speed.")]
        public float SprintSpeed { get; private set; } = 8f;

        [Header("Jump")]
        [field: SerializeField]
        [field: Tooltip("Turn jumping off entirely for this character. Gameplay systems can also "
                        + "deny it at runtime with MovementCapability.Jump.")]
        public bool AllowJump { get; private set; } = true;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Upward speed applied at launch, in m/s. Jump height is roughly "
                        + "(force * force) / (2 * gravity).")]
        public float JumpingForce { get; private set; } = 8f;

        [field: SerializeField]
        [field: Tooltip("Releasing the jump button while rising cuts the jump short, so a tap gives a "
                        + "small hop and a hold gives full height. Needs an input source that reports "
                        + "IsJumpHeld; buffered and scripted jumps always reach full height.")]
        public bool VariableJumpHeight { get; private set; } = true;

        [field: SerializeField, Range(0.05f, 1f)]
        [field: Tooltip("How much upward speed survives an early jump release. 1 disables the cut.")]
        public float JumpCutMultiplier { get; private set; } = 0.5f;

        [field: SerializeField]
        [field: Tooltip("Allows steering while airborne. Turn off for a committed, arcade-style jump.")]
        public bool CanMoveWhileJumping { get; private set; } = true;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Grace period after walking off a ledge during which a jump still works. "
                        + "Around 0.1-0.2s feels forgiving without feeling floaty.")]
        public float CoyoteTime { get; private set; } = 0.15f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How long a jump press is remembered. If the player presses jump just before "
                        + "landing, the jump fires on touchdown instead of being dropped.")]
        public float JumpBufferTime { get; private set; } = 0.12f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How long a jump press stays available to traversal actions such as vaulting. "
                        + "Traversal is offered before a plain jump while this is active.")]
        public float ParkourBufferTime { get; private set; } = 0.12f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How quickly the character reaches its target speed while airborne. Much "
                        + "lower than Ground Acceleration in most games.")]
        public float AirAcceleration { get; private set; } = 12f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How quickly airborne speed bleeds off with no input. Low values preserve "
                        + "jump momentum.")]
        public float AirDeceleration { get; private set; } = 2f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Protected window right after launch where ground stick, ground snapping and "
                        + "coyote refresh stay off so the jump cannot be cancelled by the ground the "
                        + "character is still next to. Raise it only if jumps are being swallowed.")]
        public float JumpGraceDuration { get; private set; } = 0.08f;

        [Header("Gravity")]
        [field: SerializeField, Min(0.01f)]
        [field: Tooltip("Scales Physics.gravity for this character only. Above 1 gives a heavier, "
                        + "faster arc without changing project physics.")]
        public float GravityScale { get; private set; } = 1f;

        [field: SerializeField, Min(1f)]
        [field: Tooltip("Extra gravity while falling, on top of Gravity Scale. Above 1 makes the fall "
                        + "snappier than the rise, which most action games want. 1 keeps a pure arc.")]
        public float FallGravityMultiplier { get; private set; } = 1f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Terminal velocity, in m/s. Caps fall speed so long drops stay controllable "
                        + "and do not tunnel through thin floors.")]
        public float MaxFallSpeed { get; private set; } = 28f;

        [Header("Crouch & Stance")]
        [field: SerializeField]
        [field: Tooltip("Turn crouching off entirely for this character.")]
        public bool AllowCrouch { get; private set; } = true;

        [field: SerializeField]
        [field: Tooltip("Turn prone off entirely for this character.")]
        public bool AllowProne { get; private set; } = true;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Target speed while crouched.")]
        public float CrouchSpeed { get; private set; } = 2.4f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Target speed while prone.")]
        public float ProneSpeed { get; private set; } = 1.2f;

        [field: SerializeField, Min(0.1f)]
        [field: Tooltip("Capsule height while crouched. Must clear the obstacles you expect the "
                        + "character to crouch under.")]
        public float CrouchCapsuleHeight { get; private set; } = 1.15f;

        [field: SerializeField, Min(0.1f)]
        [field: Tooltip("Capsule height while prone.")]
        public float ProneCapsuleHeight { get; private set; } = 0.55f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How fast the capsule resizes between stances. Higher is snappier; 0 snaps "
                        + "instantly.")]
        public float StanceTransitionSpeed { get; private set; } = 14f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How far above the head to check for ceilings. Stops upward velocity on "
                        + "impact so the character does not stick to low roofs.")]
        public float CeilingCheckDistance { get; private set; } = 0.05f;

        [field: SerializeField, Range(0.5f, 1f)]
        [field: Tooltip("Width of the ceiling probe as a fraction of the capsule radius. Slightly "
                        + "under 1 stops the character bumping its head on walls it is brushing.")]
        public float CeilingProbeRadiusScale { get; private set; } = 0.95f;

        [field: SerializeField, Range(0.5f, 1f)]
        [field: Tooltip("Width of the stand-up clearance check as a fraction of the capsule radius. "
                        + "Lower it slightly if the character refuses to stand in tight spaces it "
                        + "should fit in.")]
        public float StanceClearanceRadiusScale { get; private set; } = 0.95f;

        [Header("Ground Detection")]
        [field: SerializeField]
        [field: Tooltip("Layers treated as walkable ground. Must not include the character's own "
                        + "layer. Leave empty to fall back to Default.")]
        public LayerMask GroundLayerMask { get; private set; }

        [field: SerializeField]
        [field: Tooltip("Layers treated as stairs, which use the more forgiving Max Stairs Angle. "
                        + "Leave empty to reuse Ground Layer Mask.")]
        public LayerMask StairsLayerMask { get; private set; }

        [field: SerializeField, Min(0.01f)]
        [field: Tooltip("How far below the feet still counts as grounded. Small values make jumps "
                        + "crisp; large values can make the character appear to float.")]
        public float GroundCheckDistance { get; private set; } = 0.15f;

        [field: SerializeField, Range(0.5f, 1f)]
        [field: Tooltip("Ground probe width as a fraction of the capsule radius. Slightly under 1 "
                        + "avoids catching on walls the character is brushing against.")]
        public float GroundProbeRadiusScale { get; private set; } = 0.95f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How far the character is pulled down to stay attached when walking over "
                        + "crests and down stairs. 0 disables snapping.")]
        public float GroundSnapDistance { get; private set; } = 0.18f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Downward acceleration applied while grounded to keep contact on slopes and "
                        + "moving platforms. Never applied while rising, so it cannot eat a jump.")]
        public float GroundStickForce { get; private set; } = 24f;

        [field: SerializeField]
        [field: Tooltip("Casts extra downward rays around the capsule as well as the main sweep. "
                        + "Keeps footing on grates, stair noses and narrow ledges the sweep misses. "
                        + "Turn off to save six raycasts per physics step on simple geometry.")]
        public bool UseSupplementaryGroundRays { get; private set; } = true;

        [field: SerializeField, Range(0f, 1f)]
        [field: Tooltip("How far the supplementary rays sit from the capsule centre, as a fraction "
                        + "of the probe radius. Wider catches more ledge edges but can find ground "
                        + "the character is not really over.")]
        public float SupplementaryRaySpread { get; private set; } = 0.3f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How far the ground probe starts above the capsule before sweeping down. "
                        + "Prevents the sweep starting inside a surface the character is resting on.")]
        public float GroundProbeLiftOffset { get; private set; } = 0.05f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Extra reach added to the probe rays, absorbing float error at contact.")]
        public float GroundProbeEpsilon { get; private set; } = 0.05f;

        [Header("Slopes & Steps")]
        [field: SerializeField, Range(0, 90)]
        [field: Tooltip("Steepest surface the character can stand and walk on. Anything steeper is "
                        + "treated as a slide.")]
        public float MaxSlopeAngle { get; private set; } = 45f;

        [field: SerializeField, Range(0, 90)]
        [field: Tooltip("Steepest walkable angle for colliders on the Stairs layer. Usually higher "
                        + "than Max Slope Angle so stair edges stay walkable.")]
        public float MaxStairsAngle { get; private set; } = 60f;

        [field: SerializeField, Min(0.01f)]
        [field: Tooltip("Tallest step the character can climb without jumping.")]
        public float StepHeight { get; private set; } = 0.35f;

        [field: SerializeField, Min(0.01f)]
        [field: Tooltip("How far ahead to look for a step. Increase if the character catches on "
                        + "stair noses at high speed.")]
        public float StepCheckDistance { get; private set; } = 0.2f;

        [field: SerializeField, Range(0.1f, 1f)]
        [field: Tooltip("Step probe width as a fraction of the capsule radius.")]
        public float StepProbeRadiusScale { get; private set; } = 0.85f;

        [field: SerializeField, Range(0.1f, 2f)]
        [field: Tooltip("Speed scale when moving uphill. Below 1 makes climbs feel like effort.")]
        public float UphillSlopeSpeedMultiplier { get; private set; } = 0.9f;

        [field: SerializeField, Range(0.1f, 2f)]
        [field: Tooltip("Speed scale when moving downhill. Slightly above 1 adds momentum.")]
        public float DownhillSlopeSpeedMultiplier { get; private set; } = 1.05f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Acceleration pulling the character down slopes steeper than Max Slope Angle.")]
        public float SlideForce { get; private set; } = 15f;

        [field: SerializeField]
        [field: Tooltip("Tilts the character to match the slope it is standing on. Suits third-person "
                        + "characters; usually turned off for first-person.")]
        public bool AlignToSlopeNormal { get; private set; } = true;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How fast the character tilts toward the slope normal when Align To Slope "
                        + "Normal is on.")]
        public float Alignment { get; private set; } = 5f;

        [Header("Abilities: Dash")]
        [field: SerializeField]
        [field: Tooltip("Turn dashing off entirely for this character.")]
        public bool AllowDash { get; private set; } = true;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How long a dash lasts.")]
        public float DashDuration { get; private set; } = 0.2f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Distance covered by one dash.")]
        public float DashLength { get; private set; } = 5f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Delay before another dash is allowed.")]
        public float DashCooldownDuration { get; private set; } = 3f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Downward speed added when dashing out of a jump, as a fraction of Jumping "
                        + "Force. Gives an air dash a downward slam. 0 keeps the dash level.")]
        public float AirDashDownwardBoost { get; private set; } = 0.5f;

        [Header("Abilities: Slide")]
        [field: SerializeField]
        [field: Tooltip("Turn input slides off entirely. Involuntary sliding down steep slopes is "
                        + "controlled by Max Slope Angle and is not affected by this.")]
        public bool AllowSlide { get; private set; } = true;

        [field: SerializeField, Min(0.05f)]
        [field: Tooltip("How long a slide lasts before returning to normal locomotion.")]
        public float SlideDuration { get; private set; } = 0.75f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Speed at the start of a slide.")]
        public float SlideStartSpeed { get; private set; } = 9f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Speed at the end of a slide. The slide eases from start to end speed.")]
        public float SlideEndSpeed { get; private set; } = 2.5f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How much the player can steer mid-slide. 0 locks the direction.")]
        public float SlideSteeringStrength { get; private set; } = 0.35f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Delay before another slide is allowed.")]
        public float SlideCooldownDuration { get; private set; } = 0.5f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Minimum speed required to start a slide, so crouching while walking does "
                        + "not slide.")]
        public float MinimumSlideInputSpeed { get; private set; } = 5.5f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Speed cap while sliding down a slope too steep to stand on, so long steep "
                        + "drops do not accelerate the character indefinitely.")]
        public float MaxSlopeSlideSpeed { get; private set; } = 10f;

        [Header("Abilities: Vault")]
        [field: SerializeField]
        [field: Tooltip("Turn vaulting off entirely for this character.")]
        public bool AllowVault { get; private set; } = true;

        [field: SerializeField, Min(0.05f)]
        [field: Tooltip("How long the vault movement takes.")]
        public float VaultDuration { get; private set; } = 0.36f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Extra height added mid-vault to arc over the obstacle.")]
        public float VaultArcHeight { get; private set; } = 0.32f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Delay before another vault is allowed.")]
        public float VaultCooldownDuration { get; private set; } = 0.2f;

        [field: SerializeField, Min(0.01f)]
        [field: Tooltip("How far ahead to look for a vaultable obstacle.")]
        public float VaultForwardCheckDistance { get; private set; } = 1.05f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How far past the obstacle the character lands.")]
        public float VaultLandingForwardOffset { get; private set; } = 1.05f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Obstacles shorter than this are stepped over instead of vaulted.")]
        public float VaultMinHeight { get; private set; } = 0.25f;

        [field: SerializeField, Min(0.01f)]
        [field: Tooltip("Obstacles taller than this cannot be vaulted. Keep below the standing "
                        + "capsule height.")]
        public float VaultMaxHeight { get; private set; } = 1.1f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Vault probe width as a fraction of the capsule radius.")]
        public float VaultProbeRadiusScale { get; private set; } = 0.75f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("How far above the landing surface the character is placed when a vault "
                        + "finishes, so it does not end the vault inside the floor.")]
        public float VaultGroundOffset { get; private set; } = 0.02f;

        [Header("Advanced")]
        [field: SerializeField, Min(0f)]
        [field: Tooltip("How quickly external pushes from AddImpulse and SetExternalVelocity bleed "
                        + "off, in m/s squared. Lower values make knockback carry further.")]
        public float ExternalForceDrag { get; private set; } = 5f;

        [field: SerializeField]
        [field: Tooltip("Applies the Rigidbody settings below on start. Turn off to keep whatever "
                        + "you configured on the Rigidbody yourself.")]
        public bool ConfigureRigidbodyOnStart { get; private set; } = true;

        [field: SerializeField]
        [field: Tooltip("Interpolation applied on start. Interpolate keeps motion smooth when the "
                        + "frame rate and physics rate differ.")]
        public RigidbodyInterpolation RigidbodyInterpolation { get; private set; } =
            UnityEngine.RigidbodyInterpolation.Interpolate;

        [field: SerializeField]
        [field: Tooltip("Collision detection applied on start. Continuous Dynamic stops fast falls "
                        + "tunnelling through thin floors.")]
        public CollisionDetectionMode RigidbodyCollisionDetection { get; private set; } =
            CollisionDetectionMode.ContinuousDynamic;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Upward speed above which a grounded character is considered launched and "
                        + "hands over to the airborne state immediately, without waiting for coyote "
                        + "time. Affects knockback and launch pads.")]
        public float AirborneLaunchVelocityThreshold { get; private set; } = 0.1f;

        [field: SerializeField, Min(0f)]
        [field: Tooltip("Downward speed below which the character is considered to be falling, used "
                        + "to raise the falling event. Small values react sooner.")]
        public float FallDetectionVelocityThreshold { get; private set; } = 0.05f;

        public float DashCooldown { get; set; }
        public float SlideCooldown { get; set; }
        public float VaultCooldown { get; set; }

        public float SpeedMultiplier { get; set; } = 1f;
        public PlayerStance CurrentStance { get; private set; } = PlayerStance.Standing;

        public event Action FallingEvent;
        public event Action JumpStarted;
        public event Action Landed;
        public event Action SlideStarted;
        public event Action SlideEnded;
        public event Action VaultStarted;
        public event Action VaultEnded;
        public event Action MantleStarted;
        public event Action MantleEnded;
        public event Action<PlayerStance, PlayerStance> StanceChanged;

        public Transform MainCameraTransform { get; private set; }
        private static PhysicsMaterial _sharedFrictionlessMaterial;
        private float _nextMainCameraRefreshTime;
        private bool _fallingEventLatched;

        private void OnValidate()
        {
            ApplyMotorSettings();
            ValidateMotorValues();
        }

        private void Start()
        {
            ApplyMotorSettings();
            ValidateMotorValues();

            InitializeInputSource();

            if (!CapsuleCollider)
                CapsuleCollider = GetComponent<CapsuleCollider>() ?? gameObject.AddComponent<CapsuleCollider>();
            if (!RigidBody)
                RigidBody = GetComponent<Rigidbody>() ?? gameObject.AddComponent<Rigidbody>();

            RigidBody.freezeRotation = true;
            if (ConfigureRigidbodyOnStart)
            {
                RigidBody.interpolation = RigidbodyInterpolation;
                RigidBody.collisionDetectionMode = RigidbodyCollisionDetection;
            }

            if (GroundLayerMask.value == 0)
                GroundLayerMask = LayerMask.GetMask("Default");

            if (StairsLayerMask.value == 0)
                StairsLayerMask = GroundLayerMask;

            if (lockCursorOnStart)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (mainCameraTransform)
                SetMainCameraTransform(mainCameraTransform);
            RefreshMainCameraReference(true);
            if (!MainCameraTransform)
                MainCameraTransform = transform;

            _originalCenter = CapsuleCollider.center;
            _originalHeight = CapsuleCollider.height;
            _targetCapsuleHeight = _originalHeight;
            _targetCapsuleCenter = _originalCenter;

            CapsuleCollider.material = GetSharedFrictionlessMaterial();

            StateChanged += OnStateChangedDebug;
            StateChanged += OnMovementStateChanged;

            InitializeSkillModules();

            _coyoteTimer = CoyoteTime;
            _slopeAlignmentEnabled = AlignToSlopeNormal;

            SwitchState(new IdleState(this));
            _debugCurrentStateName = CurrentState?.GetType().Name ?? "None";
            _debugLastStateChangeTime = Time.time;
        }

        private void OnDestroy()
        {
            UnsubscribeFromInputSource();
            ClearMovementModifiers();
            StateChanged -= OnStateChangedDebug;
            StateChanged -= OnMovementStateChanged;

            CleanupSkillModules();
        }

        private static PhysicsMaterial GetSharedFrictionlessMaterial()
        {
            if (_sharedFrictionlessMaterial)
                return _sharedFrictionlessMaterial;

            _sharedFrictionlessMaterial = new PhysicsMaterial("MotionCore_Frictionless")
            {
                hideFlags = HideFlags.HideAndDontSave,
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };

            return _sharedFrictionlessMaterial;
        }

        protected override void PreStateUpdate(float deltaTime)
        {
            EvaluateMovementModifiers();
            UpdateSprintActivation();
            RefreshObservableState();
        }

        protected override void PreStateFixedUpdate(float deltaTime)
        {
            BeginGroundProbeStep();
            EvaluateMovementModifiers();
        }

        protected override void CustomUpdate(float deltaTime)
        {
            if (DashCooldown > 0f)
                DashCooldown -= deltaTime;
            if (SlideCooldown > 0f)
                SlideCooldown -= deltaTime;
            if (VaultCooldown > 0f)
                VaultCooldown -= deltaTime;
            TickBufferedInputs(deltaTime);

            UpdateStanceFromInput();
            UpdateCapsuleStance(deltaTime);

            UpdateCoyoteTimer(deltaTime);

            RefreshMainCameraReference();
            UpdateSkillModules(deltaTime);
        }

        protected override void CustomFixedUpdate(float deltaTime)
        {
            TickJumpGrace(deltaTime);
            ApplyVariableJumpHeight();
            ApplyFallGravity(deltaTime);
            DecayExternalVelocity(deltaTime);
            UpdateGroundStickSuppression(deltaTime);
            ApplyGravityScale(deltaTime);
            ClampFallSpeed();

            if (_groundProbingEnabled)
            {
                UpdatePlatformMotion(deltaTime);
                bool isGrounded = IsGrounded();
                _debugLastIsGrounded = isGrounded;

                NotifyFallingIfNeeded(isGrounded);

                HandleCeilingCollision();

                if (!isGrounded && TrySnapToGround())
                    isGrounded = true;

                if (_slopeAlignmentEnabled && isGrounded)
                    AlignToSurface(deltaTime);

                if (ShouldApplyGroundStick(isGrounded))
                    RigidBody.AddForce(Vector3.down * GroundStickForce, ForceMode.Acceleration);
            }
            else
            {
                _platformVelocity = Vector3.zero;
                ResetPlatformTracking();
                _debugLastIsGrounded = false;
                _debugHasSurfaceHit = false;
                _debugSupplementaryRayCount = 0;
                InvalidateGroundProbeCache();
            }

            FixedUpdateSkillModules(deltaTime);
        }

        /// <summary>
        /// Ground stick only helps while the character is settling onto or running along a surface.
        /// Applying it during an ascent silently eats a large part of the jump velocity.
        /// </summary>
        private bool ShouldApplyGroundStick(bool isGrounded)
        {
            return isGrounded
                && GroundStickForce > 0f
                && CanApplyGroundStick
                && !IsJumpGraceActive
                && RigidBody.linearVelocity.y <= 0.01f;
        }

        /// <summary>
        /// Raises <see cref="FallingEvent"/> once per fall instead of once per physics step.
        /// The latch is released on landing and whenever the active state changes, so a state
        /// entered mid-fall still receives the notification it needs to hand over to falling.
        /// </summary>
        private void NotifyFallingIfNeeded(bool isGrounded)
        {
            bool isFalling = RigidBody.linearVelocity.y < -FallDetectionVelocityThreshold
                             && !isGrounded
                             && !IsCoyoteTimeActive;
            if (!isFalling)
            {
                _fallingEventLatched = false;
                return;
            }

            if (_fallingEventLatched)
                return;

            _fallingEventLatched = true;
            FallingEvent?.Invoke();
        }

    }
}
