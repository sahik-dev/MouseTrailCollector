using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CharacterMovement.Editor
{
    /// <summary>
    /// Builds a correctly configured MotionCore character.
    /// </summary>
    /// <remarks>
    /// One definition, used by both the shipped player prefab and the demo scene generator, so the
    /// two cannot drift apart. The tuning here is the asset's "sounds good out of the box" baseline:
    /// a character built from this should feel right before the user changes anything.
    /// </remarks>
    public static class CoreCharacterFactory
    {
        public const string PlayerPrefabPath = "Assets/Character Controller/Core/prefabs/Player.prefab";
        private const string InputActionsPath = "Assets/Character Controller/Core/Scripts/Input/Controls.inputactions";
        private const string AnimatorParametersPath =
            "Assets/Character Controller/Core/Data/DefaultCharacterAnimatorParameters.asset";

        private const float CapsuleHeight = 1.8f;
        private const float CapsuleRadius = 0.3f;

        [MenuItem("Tools/Character Controller/Rebuild Core Player Prefab")]
        public static void RebuildPlayerPrefab()
        {
            GameObject character = CreateCharacter("MotionCore Character");
            try
            {
                string directory = Path.GetDirectoryName(PlayerPrefabPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                PrefabUtility.SaveAsPrefabAsset(character, PlayerPrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[CharacterController] Rebuilt player prefab at '{PlayerPrefabPath}'.");
            }
            finally
            {
                Object.DestroyImmediate(character);
            }
        }

        /// <summary>Command-line entry point so the prefab can be rebuilt in CI.</summary>
        public static void RebuildPlayerPrefabFromCommandLine()
        {
            RebuildPlayerPrefab();
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// Creates a ready-to-play character in the current scene. The caller owns the result.
        /// </summary>
        public static GameObject CreateCharacter(string characterName)
        {
            GameObject root = new GameObject(characterName)
            {
                layer = 0
            };

            if (InternalEditorTagExists("Player"))
                root.tag = "Player";

            CreateVisual(root.transform);

            Rigidbody rigidbody = root.AddComponent<Rigidbody>();
            rigidbody.mass = 70f;
            rigidbody.freezeRotation = true;
            rigidbody.useGravity = true;
            rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = CapsuleHeight;
            capsule.radius = CapsuleRadius;
            capsule.center = new Vector3(0f, CapsuleHeight * 0.5f, 0f);

            InputHandler inputHandler = root.AddComponent<InputHandler>();
            ConfigureInputHandler(inputHandler);

            PlayerController controller = root.AddComponent<PlayerController>();
            ConfigureController(controller, rigidbody, inputHandler, capsule);

            CharacterAnimatorBridge bridge = root.AddComponent<CharacterAnimatorBridge>();
            ConfigureAnimatorBridge(bridge, controller);

            return root;
        }

        private static void CreateVisual(Transform parent)
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = new Vector3(0f, CapsuleHeight * 0.5f, 0f);
            visual.transform.localScale = new Vector3(CapsuleRadius * 2f, CapsuleHeight * 0.5f, CapsuleRadius * 2f);

            // The visual must not collide: grounding, step and clearance probes all use the capsule
            // on the root, and a second collider here would fight them.
            Object.DestroyImmediate(visual.GetComponent<Collider>());

            GameObject facing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            facing.name = "Forward Marker";
            facing.transform.SetParent(parent, false);
            facing.transform.localPosition = new Vector3(0f, CapsuleHeight * 0.75f, CapsuleRadius);
            facing.transform.localScale = new Vector3(0.12f, 0.12f, 0.2f);
            Object.DestroyImmediate(facing.GetComponent<Collider>());
        }

        private static void ConfigureInputHandler(InputHandler inputHandler)
        {
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (!inputAsset)
            {
                Debug.LogWarning(
                    $"[CharacterController] Input actions not found at '{InputActionsPath}'. "
                    + "Assign an action asset on the InputHandler before playing.");
                return;
            }

            SerializedObject serialized = new SerializedObject(inputHandler);
            serialized.FindProperty("movementActionsAsset").objectReferenceValue = inputAsset;
            serialized.FindProperty("movementActionMapName").stringValue = "Control";
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureController(
            PlayerController controller,
            Rigidbody rigidbody,
            InputHandler inputHandler,
            CapsuleCollider capsule)
        {
            SerializedObject serialized = new SerializedObject(controller);

            SetObject(serialized, "<RigidBody>k__BackingField", rigidbody);
            SetObject(serialized, "<InputHandler>k__BackingField", inputHandler);
            SetObject(serialized, "<CapsuleCollider>k__BackingField", capsule);

            // Movement
            SetFloat(serialized, "<Speed>k__BackingField", 5f);
            SetFloat(serialized, "<WalkSpeed>k__BackingField", 2.2f);
            SetFloat(serialized, "<GroundAcceleration>k__BackingField", 45f);
            SetFloat(serialized, "<GroundDeceleration>k__BackingField", 55f);
            SetFloat(serialized, "<RotationDamping>k__BackingField", 12f);

            // Sprint
            SetEnum(serialized, "<SprintActivation>k__BackingField", (int)SprintActivationMode.Hold);
            SetFloat(serialized, "<SprintSpeed>k__BackingField", 8f);

            // Jump: a ~1.6m jump with forgiving buffers and tap-to-hop height control.
            SetFloat(serialized, "<JumpingForce>k__BackingField", 6.5f);
            SetBool(serialized, "<VariableJumpHeight>k__BackingField", true);
            SetFloat(serialized, "<JumpCutMultiplier>k__BackingField", 0.45f);
            SetBool(serialized, "<CanMoveWhileJumping>k__BackingField", true);
            SetFloat(serialized, "<CoyoteTime>k__BackingField", 0.14f);
            SetFloat(serialized, "<JumpBufferTime>k__BackingField", 0.14f);
            SetFloat(serialized, "<ParkourBufferTime>k__BackingField", 0.14f);
            SetFloat(serialized, "<AirAcceleration>k__BackingField", 14f);
            SetFloat(serialized, "<AirDeceleration>k__BackingField", 2f);

            // Gravity: a slightly heavy rise with a snappier fall reads as responsive rather than floaty.
            SetFloat(serialized, "<GravityScale>k__BackingField", 1.15f);
            SetFloat(serialized, "<FallGravityMultiplier>k__BackingField", 1.4f);
            SetFloat(serialized, "<MaxFallSpeed>k__BackingField", 30f);

            // Stance
            SetFloat(serialized, "<CrouchSpeed>k__BackingField", 2.4f);
            SetFloat(serialized, "<ProneSpeed>k__BackingField", 1.2f);
            SetFloat(serialized, "<CrouchCapsuleHeight>k__BackingField", 1.15f);
            SetFloat(serialized, "<ProneCapsuleHeight>k__BackingField", 0.55f);
            SetFloat(serialized, "<StanceTransitionSpeed>k__BackingField", 14f);
            SetFloat(serialized, "<CeilingCheckDistance>k__BackingField", 0.05f);

            // Ground detection
            SetInt(serialized, "<GroundLayerMask>k__BackingField", ~0);
            SetInt(serialized, "<StairsLayerMask>k__BackingField", ~0);
            SetFloat(serialized, "<GroundCheckDistance>k__BackingField", 0.15f);
            SetFloat(serialized, "<GroundProbeRadiusScale>k__BackingField", 0.95f);
            SetFloat(serialized, "<GroundSnapDistance>k__BackingField", 0.2f);
            SetFloat(serialized, "<GroundStickForce>k__BackingField", 24f);

            // Slopes and steps
            SetFloat(serialized, "<MaxSlopeAngle>k__BackingField", 45f);
            SetFloat(serialized, "<MaxStairsAngle>k__BackingField", 60f);
            SetFloat(serialized, "<StepHeight>k__BackingField", 0.35f);
            SetFloat(serialized, "<StepCheckDistance>k__BackingField", 0.22f);
            SetFloat(serialized, "<StepProbeRadiusScale>k__BackingField", 0.85f);
            SetFloat(serialized, "<UphillSlopeSpeedMultiplier>k__BackingField", 0.9f);
            SetFloat(serialized, "<DownhillSlopeSpeedMultiplier>k__BackingField", 1.05f);
            SetFloat(serialized, "<SlideForce>k__BackingField", 15f);

            // Upright is the neutral choice; turn this on for third-person characters that should
            // lean into slopes.
            SetBool(serialized, "<AlignToSlopeNormal>k__BackingField", false);
            SetFloat(serialized, "<Alignment>k__BackingField", 5f);

            SetFloat(serialized, "<ExternalForceDrag>k__BackingField", 5f);

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureAnimatorBridge(CharacterAnimatorBridge bridge, PlayerController controller)
        {
            SerializedObject serialized = new SerializedObject(bridge);
            SetObject(serialized, "playerController", controller);

            CharacterAnimatorParameters parameters =
                AssetDatabase.LoadAssetAtPath<CharacterAnimatorParameters>(AnimatorParametersPath);
            if (parameters)
                SetObject(serialized, "parameters", parameters);

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool InternalEditorTagExists(string tag)
        {
            foreach (string existing in UnityEditorInternal.InternalEditorUtility.tags)
            {
                if (existing == tag)
                    return true;
            }

            return false;
        }

        private static void SetFloat(SerializedObject serialized, string path, float value)
        {
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
                property.floatValue = value;
        }

        private static void SetInt(SerializedObject serialized, string path, int value)
        {
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
                property.intValue = value;
        }

        private static void SetEnum(SerializedObject serialized, string path, int value)
        {
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
                property.enumValueIndex = value;
        }

        private static void SetBool(SerializedObject serialized, string path, bool value)
        {
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
                property.boolValue = value;
        }

        private static void SetObject(SerializedObject serialized, string path, Object value)
        {
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
                property.objectReferenceValue = value;
        }
    }
}
