using System;
using System.Collections.Generic;
using CharacterMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CharacterMovement.Editor
{
    public sealed partial class CharacterControllerValidationWindow : EditorWindow
    {
        private const string CoreInputPath = "Assets/Character Controller/Core/Scripts/Input/Controls.inputactions";
        private const string AnimatorParametersPath = "Assets/Character Controller/Core/Data/DefaultCharacterAnimatorParameters.asset";

        private static readonly string[] RequiredCoreActions = { "Move", "Jump", "Crouch", "Prone", "Dash", "Walk", "Sprint" };

        [SerializeField] private PlayerController targetController;
        private readonly List<ValidationIssue> _issues = new List<ValidationIssue>();
        private Vector2 _scroll;

        [MenuItem("Tools/Character Controller/Validation Window")]
        public static void Open()
        {
            GetWindow<CharacterControllerValidationWindow>("CC Validator");
        }

        public static void OpenFor(PlayerController controller)
        {
            CharacterControllerValidationWindow window = GetWindow<CharacterControllerValidationWindow>("CC Validator");
            window.targetController = controller;
            window.RebuildIssues();
            window.Repaint();
        }

        private void OnEnable()
        {
            if (!targetController)
                targetController = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<PlayerController>() : null;
            RebuildIssues();
        }

        private void OnSelectionChange()
        {
            if (!targetController && Selection.activeGameObject)
            {
                targetController = Selection.activeGameObject.GetComponentInParent<PlayerController>();
                RebuildIssues();
                Repaint();
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Motion Core Character Controller Validation", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Checks the selected controller for common setup errors. Fix buttons only apply deterministic, reversible scene or prefab edits.", MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                targetController = (PlayerController)EditorGUILayout.ObjectField("Player Controller", targetController, typeof(PlayerController), true);
                if (EditorGUI.EndChangeCheck())
                    RebuildIssues();

                if (GUILayout.Button("Use Selection", GUILayout.Width(110f)))
                {
                    targetController = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<PlayerController>() : null;
                    RebuildIssues();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Scan"))
                    RebuildIssues();

                using (new EditorGUI.DisabledScope(!HasFixableIssues()))
                {
                    if (GUILayout.Button("Apply Safe Fixes"))
                    {
                        ApplySafeFixes();
                        RebuildIssues();
                    }
                }

                if (GUILayout.Button("Copy Report"))
                    CopyValidationReport();
            }

            EditorGUILayout.Space(8f);
            DrawIssues();
        }

        private void DrawIssues()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            if (_issues.Count == 0)
            {
                EditorGUILayout.HelpBox("No issues found for the selected controller.", MessageType.Info);
                EditorGUILayout.EndScrollView();
                return;
            }

            foreach (ValidationIssue issue in _issues)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(issue.Title, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField(issue.Description, EditorStyles.wordWrappedLabel);
                    if (issue.Fix != null && GUILayout.Button(issue.FixLabel))
                    {
                        issue.Fix();
                        RebuildIssues();
                        GUIUtility.ExitGUI();
                    }
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void RebuildIssues()
        {
            _issues.Clear();

            if (!targetController)
            {
                _issues.Add(new ValidationIssue(
                    "No PlayerController selected",
                    "Select a GameObject with PlayerController, or press Use Selection after selecting the player root.",
                    null));
                return;
            }

            ValidateRequiredComponents();
            ValidateRigidbody();
            ValidateCapsule();
            ValidateLayerMasks();
            ValidateCoreInput();
            ValidateFpsInput();
            ValidateFpsCamera();
            ValidateCinemachineAdapters();
            ValidateAnimatorBridge();
            ValidateFpsDemoReferences();
            ValidateFpsParkourSettings();
            ValidateFpsDemoAssets();
        }

        private void ValidateRequiredComponents()
        {
            GameObject gameObject = targetController.gameObject;
            SerializedObject controller = new SerializedObject(targetController);

            if (!targetController.GetComponent<Rigidbody>())
                AddFix("Missing Rigidbody", "PlayerController needs a Rigidbody on the same GameObject.", () => AddComponentAndAssign<Rigidbody>(gameObject, controller, "<RigidBody>k__BackingField"));

            if (!targetController.GetComponent<CapsuleCollider>())
                AddFix("Missing CapsuleCollider", "PlayerController needs a CapsuleCollider on the same GameObject.", () => AddComponentAndAssign<CapsuleCollider>(gameObject, controller, "<CapsuleCollider>k__BackingField"));

            if (!targetController.GetComponent<InputHandler>())
                AddFix("Missing InputHandler", "PlayerController needs an InputHandler on the same GameObject.", () => AddComponentAndAssign<InputHandler>(gameObject, controller, "<InputHandler>k__BackingField"));

            AssignMissingReference<Rigidbody>(controller, "<RigidBody>k__BackingField", targetController.GetComponent<Rigidbody>(), "Rigidbody reference is not assigned.");
            AssignMissingReference<CapsuleCollider>(controller, "<CapsuleCollider>k__BackingField", targetController.GetComponent<CapsuleCollider>(), "CapsuleCollider reference is not assigned.");
            AssignMissingReference<InputHandler>(controller, "<InputHandler>k__BackingField", targetController.GetComponent<InputHandler>(), "InputHandler reference is not assigned.");
        }

        private void ValidateRigidbody()
        {
            Rigidbody body = targetController.GetComponent<Rigidbody>();
            if (!body)
                return;

            if (!body.useGravity || body.isKinematic || !body.freezeRotation || body.interpolation == RigidbodyInterpolation.None)
            {
                AddFix(
                    "Rigidbody settings are not production-safe",
                    "Recommended settings: non-kinematic, Use Gravity on, Freeze Rotation on, Interpolate enabled.",
                    () =>
                    {
                        Undo.RecordObject(body, "Fix Rigidbody Settings");
                        body.isKinematic = false;
                        body.useGravity = true;
                        body.freezeRotation = true;
                        body.interpolation = RigidbodyInterpolation.Interpolate;
                        EditorUtility.SetDirty(body);
                    });
            }

            if (body.collisionDetectionMode == CollisionDetectionMode.Discrete)
            {
                AddFix(
                    "Rigidbody uses Discrete collision detection",
                    "Fast FPS controllers are less stable with Discrete collision detection. Continuous Dynamic is a safer default.",
                    () =>
                    {
                        Undo.RecordObject(body, "Set Continuous Collision Detection");
                        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                        EditorUtility.SetDirty(body);
                    });
            }
        }

        private void ValidateCapsule()
        {
            CapsuleCollider capsule = targetController.GetComponent<CapsuleCollider>();
            if (!capsule)
                return;

            if (capsule.radius <= 0f || capsule.height <= 0f || capsule.height < capsule.radius * 2f)
            {
                AddFix(
                    "Capsule dimensions are invalid",
                    "Capsule height must be at least twice the radius, and both values must be positive.",
                    () =>
                    {
                        Undo.RecordObject(capsule, "Fix Capsule Dimensions");
                        capsule.radius = Mathf.Max(0.25f, capsule.radius);
                        capsule.height = Mathf.Max(1.8f, capsule.radius * 2f);
                        capsule.center = new Vector3(capsule.center.x, capsule.height * 0.5f, capsule.center.z);
                        EditorUtility.SetDirty(capsule);
                    });
            }

            if (targetController.CrouchCapsuleHeight >= capsule.height || targetController.ProneCapsuleHeight >= targetController.CrouchCapsuleHeight)
            {
                _issues.Add(new ValidationIssue(
                    "Stance heights need review",
                    "Expected Standing height > CrouchCapsuleHeight > ProneCapsuleHeight. Adjust the PlayerController stance fields or assign a motor preset.",
                    null));
            }
        }

        private void ValidateLayerMasks()
        {
            SerializedObject controller = new SerializedObject(targetController);
            SerializedProperty ground = controller.FindProperty("<GroundLayerMask>k__BackingField");
            SerializedProperty stairs = controller.FindProperty("<StairsLayerMask>k__BackingField");

            if (ground != null && ground.intValue == 0)
            {
                AddFix(
                    "GroundLayerMask is empty",
                    "Ground probes will not detect any surfaces.",
                    () => SetLayerMask("<GroundLayerMask>k__BackingField", LayerMask.GetMask("Default")));
            }

            if (stairs != null && stairs.intValue == 0)
            {
                AddFix(
                    "StairsLayerMask is empty",
                    "Step-up logic will not detect stair surfaces.",
                    () =>
                    {
                        int mask = targetController.GroundLayerMask.value != 0 ? targetController.GroundLayerMask.value : LayerMask.GetMask("Default");
                        SetLayerMask("<StairsLayerMask>k__BackingField", mask);
                    });
            }
        }

        private void ValidateCoreInput()
        {
            InputHandler inputHandler = targetController.GetComponent<InputHandler>();
            if (!inputHandler)
                return;

            SerializedObject input = new SerializedObject(inputHandler);
            SerializedProperty assetProperty = input.FindProperty("movementActionsAsset");
            SerializedProperty mapProperty = input.FindProperty("movementActionMapName");
            InputActionAsset asset = assetProperty?.objectReferenceValue as InputActionAsset;
            string mapName = string.IsNullOrWhiteSpace(mapProperty?.stringValue) ? "Control" : mapProperty.stringValue;

            if (!asset)
            {
                AddFix(
                    "Core input asset is missing",
                    "InputHandler requires a core movement input asset.",
                    () => AssignInputAsset(inputHandler, "movementActionsAsset", AssetDatabase.LoadAssetAtPath<InputActionAsset>(CoreInputPath)));
                return;
            }

            ValidateActionMap(asset, mapName, RequiredCoreActions, "Core input");
        }

        private void ValidateAnimatorBridge()
        {
            Component bridge = FindComponentByTypeName(targetController.gameObject, "CharacterAnimatorBridge");
            if (!bridge)
                return;

            SerializedObject serializedBridge = new SerializedObject(bridge);
            SerializedProperty parameters = serializedBridge.FindProperty("parameters");
            if (parameters != null && !parameters.objectReferenceValue)
            {
                AddFix(
                    "Animator bridge parameter mapping is missing",
                    "CharacterAnimatorBridge is optional, but when present it should reference a CharacterAnimatorParameters asset so animation integrations work without source edits.",
                    () => AssignSerializedObjectReference(bridge, "parameters", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(AnimatorParametersPath)));
            }
        }

        private void ValidateCinemachineAdapters()
        {
            CharacterCinemachineAdapter[] adapters = FindCinemachineAdaptersInTargetScene();
            for (int i = 0; i < adapters.Length; i++)
            {
                CharacterCinemachineAdapter adapter = adapters[i];
                if (!adapter)
                    continue;

                PlayerController adapterController = adapter.PlayerController;
                if (adapterController && adapterController != targetController)
                    continue;

                if (!adapter.ValidateTargetBindings(out string message))
                {
                    _issues.Add(new ValidationIssue(
                        "Cinemachine adapter target binding needs review",
                        $"{adapter.name}: {message} Assign a supported Cinemachine camera component or disable Follow/LookAt assignment on the adapter.",
                        null));
                }
            }
        }

        private CharacterCinemachineAdapter[] FindCinemachineAdaptersInTargetScene()
        {
            if (!targetController || !targetController.gameObject.scene.IsValid())
                return Array.Empty<CharacterCinemachineAdapter>();

            List<CharacterCinemachineAdapter> adapters = new List<CharacterCinemachineAdapter>();
            GameObject[] roots = targetController.gameObject.scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                roots[i].GetComponentsInChildren(true, adapters);

            return adapters.ToArray();
        }

        private void ValidateActionMap(InputActionAsset asset, string mapName, string[] requiredActions, string label)
        {
            InputActionMap map = asset.FindActionMap(mapName, throwIfNotFound: false);
            if (map == null)
            {
                _issues.Add(new ValidationIssue(label + " map missing", $"Action map '{mapName}' was not found in '{asset.name}'.", null));
                return;
            }

            foreach (string actionName in requiredActions)
            {
                if (map.FindAction(actionName, throwIfNotFound: false) == null)
                    _issues.Add(new ValidationIssue(label + " action missing", $"Action '{actionName}' was not found in map '{mapName}'.", null));
            }
        }

        private InputActionAsset FindActionAssetWithMap(SerializedProperty arrayProperty, string mapName)
        {
            if (arrayProperty == null || !arrayProperty.isArray)
                return null;

            for (int i = 0; i < arrayProperty.arraySize; i++)
            {
                InputActionAsset asset = arrayProperty.GetArrayElementAtIndex(i).objectReferenceValue as InputActionAsset;
                if (!asset)
                    continue;

                InputActionMap map = asset.FindActionMap(mapName, throwIfNotFound: false);
                if (map != null)
                    return asset;
            }

            return null;
        }

        private void AddFix(string title, string description, Action fix)
        {
            _issues.Add(new ValidationIssue(title, description, fix));
        }

        private void AssignMissingReference<T>(SerializedObject controller, string propertyName, T component, string description) where T : Component
        {
            SerializedProperty property = controller.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue || !component)
                return;

            AddFix(typeof(T).Name + " reference is empty", description, () =>
            {
                controller.Update();
                SerializedProperty freshProperty = controller.FindProperty(propertyName);
                freshProperty.objectReferenceValue = component;
                controller.ApplyModifiedProperties();
                EditorUtility.SetDirty(targetController);
            });
        }

        private void AddComponentAndAssign<T>(GameObject gameObject, SerializedObject controller, string propertyName) where T : Component
        {
            Undo.RegisterCompleteObjectUndo(gameObject, "Add " + typeof(T).Name);
            T component = Undo.AddComponent<T>(gameObject);
            controller.Update();
            SerializedProperty property = controller.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = component;
            controller.ApplyModifiedProperties();
            MarkSceneDirty();
        }

        private void SetLayerMask(string propertyName, int mask)
        {
            SerializedObject controller = new SerializedObject(targetController);
            controller.Update();
            SerializedProperty property = controller.FindProperty(propertyName);
            if (property != null)
                property.intValue = mask;
            controller.ApplyModifiedProperties();
            EditorUtility.SetDirty(targetController);
            MarkSceneDirty();
        }

        private void AssignInputAsset(InputHandler inputHandler, string propertyName, InputActionAsset asset)
        {
            if (!asset)
            {
                Debug.LogWarning("[MotionCore Validator] Default input asset was not found at " + CoreInputPath);
                return;
            }

            SerializedObject input = new SerializedObject(inputHandler);
            input.Update();
            SerializedProperty property = input.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = asset;
            input.ApplyModifiedProperties();
            EditorUtility.SetDirty(inputHandler);
            MarkSceneDirty();
        }

        private void AssignSerializedObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            if (!value)
            {
                Debug.LogWarning("[MotionCore Validator] Asset was not found for property '" + propertyName + "'.");
                return;
            }

            SerializedObject serializedObject = new SerializedObject(target);
            serializedObject.Update();
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
            MarkSceneDirty();
        }

        private void ApplySafeFixes()
        {
            ValidationIssue[] fixes = _issues.FindAll(issue => issue.Fix != null).ToArray();
            foreach (ValidationIssue issue in fixes)
                issue.Fix();
        }

        private bool HasFixableIssues()
        {
            foreach (ValidationIssue issue in _issues)
            {
                if (issue.Fix != null)
                    return true;
            }

            return false;
        }

        private void CopyValidationReport()
        {
            string targetName = targetController ? targetController.name : "None";
            int fixableCount = 0;
            for (int i = 0; i < _issues.Count; i++)
            {
                if (_issues[i].Fix != null)
                    fixableCount++;
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            builder.AppendLine("Motion Core Validation Report");
            builder.AppendLine("Target: " + targetName);
            builder.AppendLine("Unity: " + Application.unityVersion);
            builder.AppendLine("Issues: " + _issues.Count);
            builder.AppendLine("Fixable: " + fixableCount);

            for (int i = 0; i < _issues.Count; i++)
            {
                builder.AppendLine();
                builder.AppendLine((i + 1) + ". " + _issues[i].Title);
                builder.AppendLine(_issues[i].Description);
                builder.AppendLine("Fixable: " + (_issues[i].Fix != null ? "Yes" : "No"));
            }

            EditorGUIUtility.systemCopyBuffer = builder.ToString();
        }

        private static Component FindComponentByTypeName(GameObject gameObject, string typeName)
        {
            Component[] components = gameObject.GetComponentsInChildren<Component>(true);
            foreach (Component component in components)
            {
                if (component && component.GetType().Name == typeName)
                    return component;
            }

            return null;
        }

        private void MarkSceneDirty()
        {
            if (targetController && !EditorUtility.IsPersistent(targetController))
                EditorSceneManager.MarkSceneDirty(targetController.gameObject.scene);
        }

        private sealed class ValidationIssue
        {
            public ValidationIssue(string title, string description, Action fix)
            {
                Title = title;
                Description = description;
                Fix = fix;
            }

            public string Title { get; }
            public string Description { get; }
            public Action Fix { get; }
            public string FixLabel => "Fix";
        }
    }
}
