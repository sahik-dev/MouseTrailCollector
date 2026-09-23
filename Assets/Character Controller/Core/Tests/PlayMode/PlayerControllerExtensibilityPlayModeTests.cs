using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CharacterMovement.Tests
{
    /// <summary>
    /// Covers the contracts add-on modules depend on: movement modifiers, capability gates,
    /// locomotion state, observable events, the external force API and input source swapping.
    /// </summary>
    public class PlayerControllerExtensibilityPlayModeTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();
        private float _previousFixedDeltaTime;

        [SetUp]
        public void SetUp()
        {
            _previousFixedDeltaTime = Time.fixedDeltaTime;
            Time.fixedDeltaTime = 1f / 60f;
            Physics.gravity = new Vector3(0f, -9.81f, 0f);

            GameObject cameraObject = new GameObject("Test Main Camera") { tag = "MainCamera" };
            cameraObject.transform.rotation = Quaternion.identity;
            cameraObject.AddComponent<Camera>();
            Track(cameraObject);
        }

        [TearDown]
        public void TearDown()
        {
            Time.fixedDeltaTime = _previousFixedDeltaTime;
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i])
                    UnityEngine.Object.Destroy(_createdObjects[i]);
            }

            _createdObjects.Clear();
        }

        [UnityTest]
        public IEnumerator SpeedModifiersCombineMultiplicatively()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(8);

            MovementModifierHandle armor = rig.Controller.CreateMovementModifier("armor");
            MovementModifierHandle curse = rig.Controller.CreateMovementModifier("curse");
            armor.SpeedMultiplier = 0.5f;
            curse.SpeedMultiplier = 0.5f;
            rig.Controller.EvaluateMovementModifiers();

            Assert.AreEqual(0.25f, rig.Controller.EffectiveSpeedMultiplier, 0.0001f);

            rig.Controller.RemoveMovementModifier(curse);
            Assert.AreEqual(0.5f, rig.Controller.EffectiveSpeedMultiplier, 0.0001f);

            rig.Controller.RemoveMovementModifier(armor);
            Assert.AreEqual(1f, rig.Controller.EffectiveSpeedMultiplier, 0.0001f);
        }

        [UnityTest]
        public IEnumerator SpeedModifierActuallyLimitsTravelSpeed()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(8);

            rig.Input.MoveDirection = Vector2.up;
            yield return WaitForFixedSteps(45);
            float unmodifiedSpeed = rig.Controller.GetPlanarSpeed();

            MovementModifierHandle slow = rig.Controller.CreateMovementModifier("slow");
            slow.SpeedMultiplier = 0.4f;
            yield return WaitForFixedSteps(45);

            Assert.Less(rig.Controller.GetPlanarSpeed(), unmodifiedSpeed * 0.6f);
        }

        [UnityTest]
        public IEnumerator BlockingSprintDropsTheCharacterBackToRunSpeed()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(8);

            rig.Input.MoveDirection = Vector2.up;
            rig.Input.IsSprinting = true;
            yield return WaitForFixedSteps(70);

            Assert.IsTrue(rig.Controller.IsSprintRequested);
            Assert.AreEqual(LocomotionState.Sprinting, rig.Controller.MovementState);

            MovementModifierHandle exhausted = rig.Controller.CreateMovementModifier("exhausted");
            exhausted.BlockedCapabilities = MovementCapability.Sprint;
            yield return WaitForFixedSteps(70);

            Assert.IsFalse(rig.Controller.IsSprintRequested);
            Assert.IsFalse(rig.Controller.CanSprint);
            Assert.AreEqual(LocomotionState.Running, rig.Controller.MovementState);
            Assert.That(
                rig.Controller.GetPlanarSpeed(),
                Is.InRange(rig.Controller.Speed - 0.75f, rig.Controller.Speed + 0.75f));
        }

        [UnityTest]
        public IEnumerator BlockingJumpPreventsJumpingWithoutTouchingTheController()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(10);

            MovementModifierHandle stunned = rig.Controller.CreateMovementModifier("stunned");
            stunned.BlockedCapabilities = MovementCapability.Jump;
            rig.Controller.EvaluateMovementModifiers();

            Assert.IsFalse(rig.Controller.CanStartJump());
            Assert.IsFalse(rig.Controller.TryJump());

            rig.Controller.BufferJumpIntent();
            yield return WaitForFixedSteps(6);
            Assert.IsNotInstanceOf<JumpingState>(rig.Controller.CurrentState);

            rig.Controller.RemoveMovementModifier(stunned);
            rig.Controller.BufferJumpIntent();
            yield return WaitForFixedSteps(3);
            Assert.IsInstanceOf<JumpingState>(rig.Controller.CurrentState);
        }

        [UnityTest]
        public IEnumerator BlockingMovementStopsTheCharacter()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(8);

            rig.Input.MoveDirection = Vector2.up;
            yield return WaitForFixedSteps(40);
            Assert.Greater(rig.Controller.GetPlanarSpeed(), 1f);

            MovementModifierHandle rooted = rig.Controller.CreateMovementModifier("rooted");
            rooted.BlockedCapabilities = MovementCapability.Move;
            yield return WaitForFixedSteps(40);

            Assert.IsFalse(rig.Controller.CanMove);
            Assert.Less(rig.Controller.GetPlanarSpeed(), 0.2f);
        }

        [UnityTest]
        public IEnumerator MovementStateChangedReportsTransitions()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(10);

            List<LocomotionState> observed = new List<LocomotionState>();
            rig.Controller.MovementStateChanged += (previous, next) => observed.Add(next);

            rig.Input.MoveDirection = Vector2.up;
            yield return WaitForFixedSteps(20);
            rig.Controller.BufferJumpIntent();
            yield return WaitForFixedSteps(40);

            CollectionAssert.Contains(observed, LocomotionState.Running);
            CollectionAssert.Contains(observed, LocomotionState.Jumping);
        }

        [UnityTest]
        public IEnumerator GroundedAndLeftGroundFireOncePerTransition()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(12);

            int groundedCount = 0;
            int leftGroundCount = 0;
            rig.Controller.Grounded += () => groundedCount++;
            rig.Controller.LeftGround += () => leftGroundCount++;

            rig.Controller.BufferJumpIntent();
            yield return WaitForFixedSteps(120);

            Assert.AreEqual(1, leftGroundCount, "Exactly one takeoff expected.");
            Assert.AreEqual(1, groundedCount, "Exactly one touchdown expected.");
        }

        [UnityTest]
        public IEnumerator StartedAndStoppedMovingFireOncePerTransition()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(12);

            int started = 0;
            int stopped = 0;
            rig.Controller.StartedMoving += () => started++;
            rig.Controller.StoppedMoving += () => stopped++;

            rig.Input.MoveDirection = Vector2.up;
            yield return WaitForFixedSteps(40);
            Assert.AreEqual(1, started);
            Assert.AreEqual(0, stopped);

            rig.Input.MoveDirection = Vector2.zero;
            yield return WaitForFixedSteps(50);
            Assert.AreEqual(1, started);
            Assert.AreEqual(1, stopped);
        }

        [UnityTest]
        public IEnumerator AddImpulseSurvivesLocomotionCorrection()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(12);

            float startZ = rig.Rigidbody.position.z;
            rig.Controller.AddImpulse(Vector3.forward * 10f);
            yield return WaitForFixedSteps(20);

            Assert.Greater(
                rig.Rigidbody.position.z - startZ,
                0.8f,
                "A knockback impulse must not be cancelled by ground locomotion.");
        }

        [UnityTest]
        public IEnumerator UpwardImpulseLeavesTheGroundAndEntersAnAirborneState()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(12);

            rig.Controller.AddImpulse(Vector3.up * 7f);
            yield return WaitForFixedSteps(12);

            Assert.IsTrue(rig.Controller.IsAirborne, rig.Controller.MovementState.ToString());
        }

        [UnityTest]
        public IEnumerator ExternalVelocityCanBeSetAndCleared()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(12);

            rig.Controller.SetExternalVelocity(Vector3.right * 5f);
            Assert.AreEqual(5f, rig.Controller.ExternalVelocity.x, 0.001f);

            rig.Controller.ClearExternalVelocity();
            Assert.AreEqual(Vector3.zero, rig.Controller.ExternalVelocity);
        }

        [UnityTest]
        public IEnumerator ControllerCanBeDrivenByACustomInputSource()
        {
            Rig rig = CreateRig();
            yield return WaitForFixedSteps(10);

            ScriptedInputSource scripted = new ScriptedInputSource();
            rig.Controller.SetInputSource(scripted);
            scripted.MoveDirection = Vector2.up;
            yield return WaitForFixedSteps(40);

            Assert.Greater(rig.Controller.GetPlanarSpeed(), 1f);

            scripted.RaiseJump();
            yield return WaitForFixedSteps(3);
            Assert.IsInstanceOf<JumpingState>(rig.Controller.CurrentState);
        }

        [UnityTest]
        public IEnumerator ToggleSprintStaysOnAfterTheInputIsReleased()
        {
            Rig rig = CreateRig();
            SetAutoProperty(rig.Controller, nameof(PlayerController.SprintActivation), SprintActivationMode.Toggle);
            yield return WaitForFixedSteps(10);

            rig.Input.MoveDirection = Vector2.up;
            rig.Input.IsSprinting = true;
            yield return null;
            rig.Input.IsSprinting = false;
            yield return WaitForFixedSteps(40);

            Assert.IsTrue(rig.Controller.IsSprintRequested, "A toggled sprint should persist after release.");

            // Releasing the movement input ends the toggled sprint.
            rig.Input.MoveDirection = Vector2.zero;
            yield return WaitForFixedSteps(4);
            Assert.IsFalse(rig.Controller.IsSprintRequested);
        }

        [UnityTest]
        public IEnumerator ReleasingJumpEarlyProducesALowerJump()
        {
            Rig tallRig = CreateRig();
            yield return WaitForFixedSteps(12);
            tallRig.Input.IsJumpHeld = true;
            float fullHeight = 0f;
            yield return MeasureJumpApex(tallRig, holdJump: true, apex: value => fullHeight = value);

            Rig shortRig = CreateRig(new Vector3(6f, 0.08f, 0f));
            yield return WaitForFixedSteps(12);
            float cutHeight = 0f;
            yield return MeasureJumpApex(shortRig, holdJump: false, apex: value => cutHeight = value);

            Assert.Less(
                cutHeight,
                fullHeight * 0.8f,
                $"Cut jump {cutHeight:F2}m should be clearly lower than held jump {fullHeight:F2}m.");
        }

        [UnityTest]
        public IEnumerator DisablingJumpInTheInspectorBlocksJumping()
        {
            Rig rig = CreateRig();
            SetAutoProperty(rig.Controller, nameof(PlayerController.AllowJump), false);
            yield return WaitForFixedSteps(10);

            Assert.IsFalse(rig.Controller.IsCapabilityAllowed(MovementCapability.Jump));
            Assert.IsFalse(rig.Controller.CanStartJump());

            rig.Controller.BufferJumpIntent();
            yield return WaitForFixedSteps(6);
            Assert.IsNotInstanceOf<JumpingState>(rig.Controller.CurrentState);
        }

        [UnityTest]
        public IEnumerator DisablingSprintInTheInspectorCapsSpeedAtRunSpeed()
        {
            Rig rig = CreateRig();
            SetAutoProperty(rig.Controller, nameof(PlayerController.AllowSprint), false);
            yield return WaitForFixedSteps(10);

            rig.Input.MoveDirection = Vector2.up;
            rig.Input.IsSprinting = true;
            yield return WaitForFixedSteps(70);

            Assert.IsFalse(rig.Controller.CanSprint);
            Assert.AreEqual(LocomotionState.Running, rig.Controller.MovementState);
            Assert.That(
                rig.Controller.GetPlanarSpeed(),
                Is.InRange(rig.Controller.Speed - 0.75f, rig.Controller.Speed + 0.75f));
        }

        [UnityTest]
        public IEnumerator DisablingCrouchInTheInspectorKeepsTheCharacterStanding()
        {
            Rig rig = CreateRig();
            SetAutoProperty(rig.Controller, nameof(PlayerController.AllowCrouch), false);
            yield return WaitForFixedSteps(10);

            Assert.IsFalse(rig.Controller.TryCrouch());
            Assert.AreEqual(PlayerStance.Standing, rig.Controller.CurrentStance);
        }

        [UnityTest]
        public IEnumerator DisabledAbilitiesReportThroughTheSameCapabilityGate()
        {
            Rig rig = CreateRig();
            SetAutoProperty(rig.Controller, nameof(PlayerController.AllowDash), false);
            SetAutoProperty(rig.Controller, nameof(PlayerController.AllowVault), false);
            yield return WaitForFixedSteps(10);

            // Design-time toggles and runtime modifiers must resolve through one gate, so a caller
            // never has to ask two different questions.
            Assert.IsFalse(rig.Controller.IsCapabilityAllowed(MovementCapability.Dash));
            Assert.IsFalse(rig.Controller.IsCapabilityAllowed(MovementCapability.Vault));
            Assert.IsFalse(rig.Controller.CanStartDash());
            Assert.IsTrue(rig.Controller.IsCapabilityAllowed(MovementCapability.Jump));

            MovementCapability disabled = rig.Controller.DisabledAbilities;
            Assert.IsTrue((disabled & MovementCapability.Dash) != 0);
            Assert.IsTrue((disabled & MovementCapability.Vault) != 0);
        }

        [UnityTest]
        public IEnumerator GroundProbeStillWorksWithSupplementaryRaysDisabled()
        {
            Rig rig = CreateRig();
            SetAutoProperty(rig.Controller, nameof(PlayerController.UseSupplementaryGroundRays), false);
            yield return WaitForFixedSteps(15);

            Assert.IsTrue(rig.Controller.IsGrounded(), rig.Controller.GetDebugSummary());
            Assert.AreEqual(LocomotionState.Idle, rig.Controller.MovementState);
        }

        [UnityTest]
        public IEnumerator FallGravityMultiplierShortensTimeToFall()
        {
            Rig slowRig = CreateRig(new Vector3(0f, 6f, 0f));
            yield return WaitForFixedSteps(4);
            float slowSpeed = 0f;
            yield return MeasureFallSpeed(slowRig, value => slowSpeed = value);

            Rig fastRig = CreateRig(new Vector3(12f, 6f, 0f));
            SetAutoProperty(fastRig.Controller, nameof(PlayerController.FallGravityMultiplier), 2f);
            yield return WaitForFixedSteps(4);
            float fastSpeed = 0f;
            yield return MeasureFallSpeed(fastRig, value => fastSpeed = value);

            Assert.Greater(
                fastSpeed,
                slowSpeed * 1.4f,
                $"Fall multiplier 2 reached {fastSpeed:F2} m/s where 1 reached {slowSpeed:F2} m/s.");
        }

        [UnityTest]
        public IEnumerator AssigningAPresetDoesNotOverrideAbilityToggles()
        {
            Rig rig = CreateRig();
            SetAutoProperty(rig.Controller, nameof(PlayerController.AllowDash), false);
            SetAutoProperty(rig.Controller, nameof(PlayerController.AllowSprint), false);

            CharacterMotorSettings preset = ScriptableObject.CreateInstance<CharacterMotorSettings>();
            preset.name = "Test Preset";
            Track(preset);
            SetAutoProperty(rig.Controller, nameof(PlayerController.MotorSettings), preset);

            // Start applies the preset. Feel values come from it; ability toggles must survive,
            // otherwise a designer could never turn an ability off on a character using a preset.
            yield return WaitForFixedSteps(12);

            Assert.IsFalse(
                rig.Controller.AllowDash,
                "A preset must not switch abilities back on.");
            Assert.IsFalse(rig.Controller.AllowSprint);
            Assert.IsFalse(rig.Controller.IsCapabilityAllowed(MovementCapability.Dash));
            Assert.IsFalse(rig.Controller.CanSprint);

            // The preset did drive the feel values.
            Assert.AreEqual(preset.RunSpeed, rig.Controller.Speed, 0.001f);
        }

        private IEnumerator MeasureFallSpeed(Rig rig, Action<float> result)
        {
            yield return WaitForFixedSteps(18);
            result(-rig.Rigidbody.linearVelocity.y);
        }

        private IEnumerator MeasureJumpApex(Rig rig, bool holdJump, Action<float> apex)
        {
            rig.Input.IsJumpHeld = true;
            float startY = rig.Rigidbody.position.y;
            rig.Controller.BufferJumpIntent();
            yield return WaitForFixedSteps(2);

            if (!holdJump)
                rig.Input.IsJumpHeld = false;

            float peak = startY;
            for (int i = 0; i < 90; i++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, rig.Rigidbody.position.y);
                if (rig.Rigidbody.linearVelocity.y < 0f && i > 3)
                    break;
            }

            rig.Input.IsJumpHeld = false;
            apex(peak - startY);
        }

        private Rig CreateRig(Vector3? position = null)
        {
            CreateGround();

            GameObject root = new GameObject("Extensibility Rig");
            root.transform.position = position ?? new Vector3(0f, 0.08f, 0f);
            Track(root);

            Rigidbody rigidbody = root.AddComponent<Rigidbody>();
            rigidbody.freezeRotation = true;
            rigidbody.interpolation = RigidbodyInterpolation.None;

            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.32f;
            capsule.center = new Vector3(0f, 0.9f, 0f);

            ScriptedInputBehaviour input = root.AddComponent<ScriptedInputBehaviour>();

            PlayerController controller = root.AddComponent<PlayerController>();
            SetAutoProperty(controller, nameof(PlayerController.RigidBody), rigidbody);
            SetAutoProperty(controller, nameof(PlayerController.CapsuleCollider), capsule);
            SetAutoProperty(controller, nameof(PlayerController.Speed), 5f);
            SetAutoProperty(controller, nameof(PlayerController.SprintSpeed), 8f);
            SetAutoProperty(controller, nameof(PlayerController.WalkSpeed), 2.2f);
            SetAutoProperty(controller, nameof(PlayerController.GroundAcceleration), 45f);
            SetAutoProperty(controller, nameof(PlayerController.GroundDeceleration), 55f);
            SetAutoProperty(controller, nameof(PlayerController.JumpingForce), 8f);
            SetAutoProperty(controller, nameof(PlayerController.CoyoteTime), 0.15f);
            SetAutoProperty(controller, nameof(PlayerController.JumpBufferTime), 0.2f);
            SetAutoProperty(controller, nameof(PlayerController.GroundLayerMask), (LayerMask)LayerMask.GetMask("Default"));
            SetAutoProperty(controller, nameof(PlayerController.StairsLayerMask), (LayerMask)LayerMask.GetMask("Default"));
            SetAutoProperty(controller, nameof(PlayerController.AlignToSlopeNormal), false);
            SetPrivateField(controller, "inputSourceBehaviour", input);
            SetPrivateField(controller, "lockCursorOnStart", false);

            return new Rig(root, controller, input, rigidbody);
        }

        private void CreateGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Extensibility Ground";
            ground.transform.position = new Vector3(0f, -0.05f, 0f);
            ground.transform.localScale = new Vector3(40f, 0.1f, 40f);
            Track(ground);
        }

        private IEnumerator WaitForFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }

        private T Track<T>(T createdObject) where T : UnityEngine.Object
        {
            _createdObjects.Add(createdObject);
            return createdObject;
        }

        private static void SetAutoProperty<T>(object target, string propertyName, T value)
        {
            SetPrivateField(target, $"<{propertyName}>k__BackingField", value);
        }

        private static void SetPrivateField<T>(object target, string fieldName, T value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing field '{fieldName}' on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private readonly struct Rig
        {
            public Rig(GameObject root, PlayerController controller, ScriptedInputBehaviour input, Rigidbody rigidbody)
            {
                Root = root;
                Controller = controller;
                Input = input;
                Rigidbody = rigidbody;
            }

            public GameObject Root { get; }
            public PlayerController Controller { get; }
            public ScriptedInputBehaviour Input { get; }
            public Rigidbody Rigidbody { get; }
        }

        /// <summary>A component input source, proving the serialized override path works.</summary>
        private sealed class ScriptedInputBehaviour : MonoBehaviour, ICharacterInputSource
        {
            public Vector2 MoveDirection { get; set; }
            public bool IsMoving => MoveDirection.sqrMagnitude > 0.0001f;
            public bool IsSprinting { get; set; }
            public bool IsWalking { get; set; }
            public bool IsCrouching { get; set; }
            public bool IsProne { get; set; }
            public bool IsJumpHeld { get; set; }

            public event Action JumpPerformed;
            public event Action DashPerformed;
            public event Action CrouchPerformed;
            public event Action PronePerformed;

            public void RaiseJump() => JumpPerformed?.Invoke();
            public void RaiseDash() => DashPerformed?.Invoke();
            public void RaiseCrouch() => CrouchPerformed?.Invoke();
            public void RaiseProne() => PronePerformed?.Invoke();
        }

        /// <summary>A plain C# input source, proving SetInputSource works without a component.</summary>
        private sealed class ScriptedInputSource : ICharacterInputSource
        {
            public Vector2 MoveDirection { get; set; }
            public bool IsMoving => MoveDirection.sqrMagnitude > 0.0001f;
            public bool IsSprinting { get; set; }
            public bool IsWalking { get; set; }
            public bool IsCrouching { get; set; }
            public bool IsProne { get; set; }
            public bool IsJumpHeld { get; set; }

            public event Action JumpPerformed;
            public event Action DashPerformed;
            public event Action CrouchPerformed;
            public event Action PronePerformed;

            public void RaiseJump() => JumpPerformed?.Invoke();
            public void RaiseDash() => DashPerformed?.Invoke();
            public void RaiseCrouch() => CrouchPerformed?.Invoke();
            public void RaiseProne() => PronePerformed?.Invoke();
        }
    }
}
