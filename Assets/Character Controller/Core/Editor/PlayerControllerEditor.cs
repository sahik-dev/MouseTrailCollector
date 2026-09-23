using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CharacterMovement.Editor
{
    /// <summary>
    /// Groups the controller's settings into collapsible sections, surfaces configuration problems
    /// as inline warnings, and shows live locomotion state during play.
    /// </summary>
    /// <remarks>
    /// Sections are driven by the table below rather than by field declaration order, because the
    /// controller is a partial class split across several files and the compiler's field order is not
    /// something the inspector should depend on. Any serialized property not listed here still gets
    /// drawn, under "Other", so a new field can never silently become invisible.
    /// </remarks>
    [CustomEditor(typeof(PlayerController))]
    [CanEditMultipleObjects]
    public class PlayerControllerEditor : UnityEditor.Editor
    {
        private const string FoldoutPrefKey = "MotionCore.PlayerControllerEditor.Section.";

        private static readonly (string Title, bool ExpandedByDefault, string[] Properties)[] Sections =
        {
            ("References", true, new[]
            {
                "<RigidBody>k__BackingField",
                "<InputHandler>k__BackingField",
                "<CapsuleCollider>k__BackingField",
                "<PlayerAnimator>k__BackingField",
            }),
            ("Preset", true, new[]
            {
                "<MotorSettings>k__BackingField",
            }),
            ("Movement", true, new[]
            {
                "<Speed>k__BackingField",
                "<WalkSpeed>k__BackingField",
                "<GroundAcceleration>k__BackingField",
                "<GroundDeceleration>k__BackingField",
                "<RotationDamping>k__BackingField",
            }),
            ("Sprint", true, new[]
            {
                "<AllowSprint>k__BackingField",
                "<SprintActivation>k__BackingField",
                "<SprintSpeed>k__BackingField",
            }),
            ("Jump", true, new[]
            {
                "<AllowJump>k__BackingField",
                "<JumpingForce>k__BackingField",
                "<VariableJumpHeight>k__BackingField",
                "<JumpCutMultiplier>k__BackingField",
                "<CanMoveWhileJumping>k__BackingField",
                "<CoyoteTime>k__BackingField",
                "<JumpBufferTime>k__BackingField",
                "<ParkourBufferTime>k__BackingField",
                "<AirAcceleration>k__BackingField",
                "<AirDeceleration>k__BackingField",
                "<JumpGraceDuration>k__BackingField",
            }),
            ("Gravity", true, new[]
            {
                "<GravityScale>k__BackingField",
                "<FallGravityMultiplier>k__BackingField",
                "<MaxFallSpeed>k__BackingField",
            }),
            ("Crouch & Stance", false, new[]
            {
                "<AllowCrouch>k__BackingField",
                "<AllowProne>k__BackingField",
                "<CrouchSpeed>k__BackingField",
                "<ProneSpeed>k__BackingField",
                "<CrouchCapsuleHeight>k__BackingField",
                "<ProneCapsuleHeight>k__BackingField",
                "<StanceTransitionSpeed>k__BackingField",
                "<CeilingCheckDistance>k__BackingField",
                "<CeilingProbeRadiusScale>k__BackingField",
                "<StanceClearanceRadiusScale>k__BackingField",
            }),
            ("Ground Detection", false, new[]
            {
                "<GroundLayerMask>k__BackingField",
                "<StairsLayerMask>k__BackingField",
                "<GroundCheckDistance>k__BackingField",
                "<GroundProbeRadiusScale>k__BackingField",
                "<GroundSnapDistance>k__BackingField",
                "<GroundStickForce>k__BackingField",
                "<UseSupplementaryGroundRays>k__BackingField",
                "<SupplementaryRaySpread>k__BackingField",
                "<GroundProbeLiftOffset>k__BackingField",
                "<GroundProbeEpsilon>k__BackingField",
            }),
            ("Slopes & Steps", false, new[]
            {
                "<MaxSlopeAngle>k__BackingField",
                "<MaxStairsAngle>k__BackingField",
                "<StepHeight>k__BackingField",
                "<StepCheckDistance>k__BackingField",
                "<StepProbeRadiusScale>k__BackingField",
                "<UphillSlopeSpeedMultiplier>k__BackingField",
                "<DownhillSlopeSpeedMultiplier>k__BackingField",
                "<SlideForce>k__BackingField",
                "<AlignToSlopeNormal>k__BackingField",
                "<Alignment>k__BackingField",
            }),
            ("Abilities: Dash", false, new[]
            {
                "<AllowDash>k__BackingField",
                "<DashDuration>k__BackingField",
                "<DashLength>k__BackingField",
                "<DashCooldownDuration>k__BackingField",
                "<AirDashDownwardBoost>k__BackingField",
            }),
            ("Abilities: Slide", false, new[]
            {
                "<AllowSlide>k__BackingField",
                "<SlideDuration>k__BackingField",
                "<SlideStartSpeed>k__BackingField",
                "<SlideEndSpeed>k__BackingField",
                "<SlideSteeringStrength>k__BackingField",
                "<SlideCooldownDuration>k__BackingField",
                "<MinimumSlideInputSpeed>k__BackingField",
                "<MaxSlopeSlideSpeed>k__BackingField",
            }),
            ("Abilities: Vault", false, new[]
            {
                "<AllowVault>k__BackingField",
                "<VaultDuration>k__BackingField",
                "<VaultArcHeight>k__BackingField",
                "<VaultCooldownDuration>k__BackingField",
                "<VaultForwardCheckDistance>k__BackingField",
                "<VaultLandingForwardOffset>k__BackingField",
                "<VaultMinHeight>k__BackingField",
                "<VaultMaxHeight>k__BackingField",
                "<VaultProbeRadiusScale>k__BackingField",
                "<VaultGroundOffset>k__BackingField",
            }),
            ("Camera", false, new[]
            {
                "mainCameraTransform",
                "autoFindMainCamera",
                "mainCameraRefreshInterval",
                "lockCursorOnStart",
            }),
            ("Advanced", false, new[]
            {
                "inputSourceBehaviour",
                "<ExternalForceDrag>k__BackingField",
                "movementEventSpeedThreshold",
                "<AirborneLaunchVelocityThreshold>k__BackingField",
                "<FallDetectionVelocityThreshold>k__BackingField",
                "<ConfigureRigidbodyOnStart>k__BackingField",
                "<RigidbodyInterpolation>k__BackingField",
                "<RigidbodyCollisionDetection>k__BackingField",
            }),
            ("Debug", false, new[]
            {
                "_enableDebugTools",
                "_showDebugOverlay",
                "_stateLabel",
                "_drawGizmosWhenNotSelected",
                "_drawGroundProbeGizmos",
                "_drawStepUpGizmos",
                "_drawVelocityGizmos",
                "_drawMovementGizmos",
                "_drawSurfaceNormalGizmos",
                "_debugVectorScale",
                "_groundHitColor",
                "_groundMissColor",
                "_stepUpColor",
                "_velocityColor",
                "_movementColor",
            }),
        };

        private readonly List<string> _validationErrors = new List<string>();
        private readonly List<string> _validationWarnings = new List<string>();
        private readonly List<string> _validationInfo = new List<string>();
        private readonly HashSet<string> _drawnProperties = new HashSet<string>();

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawValidation();

            _drawnProperties.Clear();
            _drawnProperties.Add("m_Script");

            foreach ((string title, bool expandedByDefault, string[] properties) in Sections)
                DrawSection(title, expandedByDefault, properties);

            DrawRemainingProperties();
            DrawRuntimeState();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawSection(string title, bool expandedByDefault, string[] propertyNames)
        {
            List<SerializedProperty> properties = new List<SerializedProperty>(propertyNames.Length);
            foreach (string propertyName in propertyNames)
            {
                // Properties can be absent behind compile flags (the TextMeshPro state label) or on
                // a future version of the controller. Skipping them keeps the inspector working.
                SerializedProperty property = serializedObject.FindProperty(propertyName);
                if (property == null)
                    continue;

                properties.Add(property);
                _drawnProperties.Add(propertyName);
            }

            if (properties.Count == 0)
                return;

            string prefKey = FoldoutPrefKey + title;
            bool expanded = EditorPrefs.GetBool(prefKey, expandedByDefault);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            bool nextExpanded = EditorGUILayout.Foldout(expanded, title, true, EditorStyles.foldoutHeader);
            if (nextExpanded != expanded)
                EditorPrefs.SetBool(prefKey, nextExpanded);

            if (nextExpanded)
            {
                EditorGUI.indentLevel++;
                foreach (SerializedProperty property in properties)
                    EditorGUILayout.PropertyField(property, true);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawRemainingProperties()
        {
            List<SerializedProperty> remaining = new List<SerializedProperty>();
            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (!_drawnProperties.Contains(iterator.name))
                    remaining.Add(iterator.Copy());
            }

            if (remaining.Count == 0)
                return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Other", EditorStyles.boldLabel);
            EditorGUI.indentLevel++;
            foreach (SerializedProperty property in remaining)
                EditorGUILayout.PropertyField(property, true);
            EditorGUI.indentLevel--;
            EditorGUILayout.EndVertical();
        }

        private void DrawValidation()
        {
            _validationErrors.Clear();
            _validationWarnings.Clear();
            _validationInfo.Clear();

            foreach (UnityEngine.Object targetObject in targets)
            {
                if (targetObject is PlayerController controller)
                    Validate(controller);
            }

            foreach (string message in _validationErrors)
                EditorGUILayout.HelpBox(message, MessageType.Error);
            foreach (string message in _validationWarnings)
                EditorGUILayout.HelpBox(message, MessageType.Warning);
            foreach (string message in _validationInfo)
                EditorGUILayout.HelpBox(message, MessageType.Info);

            if (_validationErrors.Count > 0 || _validationWarnings.Count > 0 || _validationInfo.Count > 0)
                EditorGUILayout.Space(2f);
        }

        private void Validate(PlayerController controller)
        {
            if (controller.GroundLayerMask.value == 0)
            {
                AddWarning("Ground Layer Mask is empty. The character will fall through the world "
                           + "unless it is set; Default is used as a fallback at runtime.");
            }

            if (controller.SprintSpeed < controller.Speed)
                AddWarning("Sprint Speed is lower than Speed, so sprinting will slow the character down.");

            if (controller.WalkSpeed > controller.Speed)
                AddWarning("Walk Speed is higher than Speed, so walking will be faster than running.");

            if (controller.MaxStairsAngle < controller.MaxSlopeAngle)
            {
                AddWarning("Max Stairs Angle is below Max Slope Angle. Stairs are meant to be more "
                           + "forgiving than slopes, so this is usually the wrong way round.");
            }

            CapsuleCollider capsule = controller.CapsuleCollider
                ? controller.CapsuleCollider
                : controller.GetComponent<CapsuleCollider>();

            if (!capsule)
            {
                AddInfo("No CapsuleCollider assigned. One will be added automatically at runtime, but "
                        + "assigning it lets the editor validate heights and clearances.");
            }
            else
            {
                if (controller.CrouchCapsuleHeight >= capsule.height)
                {
                    AddWarning($"Crouch Capsule Height ({controller.CrouchCapsuleHeight:0.##}) is not "
                               + $"lower than the standing height ({capsule.height:0.##}), so crouching "
                               + "will not fit under anything the character cannot already walk under.");
                }

                if (controller.ProneCapsuleHeight > controller.CrouchCapsuleHeight)
                    AddWarning("Prone Capsule Height is taller than Crouch Capsule Height.");

                if (controller.VaultMaxHeight >= capsule.height)
                {
                    AddWarning("Vault Max Height is at or above the standing capsule height. Obstacles "
                               + "that tall should usually be climbed rather than vaulted.");
                }

                if (controller.StepHeight > capsule.height * 0.5f)
                {
                    AddWarning("Step Height is more than half the capsule height, which lets the "
                               + "character climb walls it should have to jump.");
                }
            }

            if (!controller.GetComponent<InputHandler>() && !controller.InputHandler)
            {
                AddInfo("No InputHandler found. One will be added automatically at runtime, or you can "
                        + "assign your own ICharacterInputSource under Advanced.");
            }

            if (!controller.AllowJump && !controller.AllowCrouch && !controller.AllowSprint)
            {
                AddInfo("Sprint, jump and crouch are all disabled. This character can only walk, "
                        + "which is fine for NPCs but is usually a mistake on a player character.");
            }

            if (controller.MotorSettings)
            {
                AddInfo($"A motor preset ('{controller.MotorSettings.name}') is assigned. It drives "
                        + "how movement feels (speeds, acceleration, jump arc, gravity, slopes, "
                        + "ground probing) and overwrites those fields on validate and on start. "
                        + "Edit the preset asset to change the feel, or clear the field to tune "
                        + "this character directly. Ability toggles such as Allow Jump and Allow "
                        + "Dash, and Sprint Activation, are deliberately not part of a preset, so "
                        + "they stay yours to set per character.");
            }
        }

        private void AddError(string message)
        {
            if (!_validationErrors.Contains(message))
                _validationErrors.Add(message);
        }

        private void AddWarning(string message)
        {
            if (!_validationWarnings.Contains(message))
                _validationWarnings.Add(message);
        }

        private void AddInfo(string message)
        {
            if (!_validationInfo.Contains(message))
                _validationInfo.Add(message);
        }

        private void DrawRuntimeState()
        {
            if (!Application.isPlaying || targets.Length != 1)
                return;

            PlayerController controller = target as PlayerController;
            if (!controller)
                return;

            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Live State", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.EnumPopup("Movement State", controller.MovementState);
                EditorGUILayout.EnumPopup("Stance", controller.CurrentStance);
                EditorGUILayout.Toggle("Grounded", controller.IsGrounded());
                EditorGUILayout.FloatField("Ground Angle", controller.GroundAngle);
                EditorGUILayout.FloatField("Planar Speed", controller.GetPlanarSpeed());
                EditorGUILayout.FloatField("Vertical Velocity", controller.VerticalVelocity);
                EditorGUILayout.FloatField("Speed Multiplier", controller.EffectiveSpeedMultiplier);
                EditorGUILayout.IntField("Movement Modifiers", controller.MovementModifierCount);
                EditorGUILayout.TextField(
                    "Blocked",
                    controller.BlockedCapabilities == MovementCapability.None
                        ? "Nothing"
                        : controller.BlockedCapabilities.ToString());
            }

            EditorGUILayout.EndVertical();
            Repaint();
        }
    }
}
