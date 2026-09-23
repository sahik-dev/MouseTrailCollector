using CharacterMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CharacterMovement.Editor
{
    public sealed class CharacterControllerSetupWizard : EditorWindow
    {
        private const string CoreInputPath = "Assets/Character Controller/Core/Scripts/Input/Controls.inputactions";
        private const string ParkourLiteMotorSettingsPath = "Assets/Character Controller/Core/Data/ParkourLiteMotorSettings.asset";
        private const string TacticalMotorSettingsPath = "Assets/Character Controller/Core/Data/TacticalFPSMotorSettings.asset";
        private const string FpsInputPath = "Assets/Character Controller/FPSFirstPerson/Input/FPSControls.inputactions";
        private const string FpsCameraConfigPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoFpsCamera.asset";
        private const string FpsAdsSettingsPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoAdsSettings.asset";
        private const string FpsParkourSettingsPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoParkourSettings.asset";
        private const string FpsRecoilProfilePath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoRifleRecoil.asset";
        private const string FpsSwayProfilePath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoWeaponSway.asset";
        private const string FpsRifleDefinitionPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoRifle.asset";
        private const string FpsHitmarkerSettingsPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoHitmarkerSettings.asset";

        private static readonly string[] FpsComponentTypeNames =
        {
            "CharacterMovement.FPS.FPSInputHandler",
            "CharacterMovement.FPS.FpsCommandBus",
            "CharacterMovement.FPS.FpsLocalInputCommandSource",
            "CharacterMovement.FPS.FpsStateReplicationController",
            "CharacterMovement.FPS.FpsCameraController",
            "CharacterMovement.FPS.FPSViewMotion",
            "CharacterMovement.FPS.AdsController",
            "CharacterMovement.FPS.WeaponSwayController",
            "CharacterMovement.FPS.RecoilController",
            "CharacterMovement.FPS.WeaponManager",
            "CharacterMovement.FPS.FpsInteractor",
            "CharacterMovement.FPS.FpsInventory",
            "CharacterMovement.FPS.InventoryWeaponLoadoutBinder",
            "CharacterMovement.FPS.SurfaceDetector",
            "CharacterMovement.FPS.FootstepController",
            "CharacterMovement.FPS.HitmarkerFeedbackController",
            "CharacterMovement.FPS.ProjectileImpactEffectSpawner",
            "CharacterMovement.FPS.FpsParkourController",
            "CharacterMovement.FPS.FPSModule"
        };

        [SerializeField] private SetupMode setupMode = SetupMode.FPS;
        [SerializeField] private GameObject targetPlayer;
        [SerializeField] private bool createNewPlayer = true;
        [SerializeField] private bool createCameraRig = true;
        [SerializeField] private bool assignDemoFpsWeapon = true;
        [SerializeField] private LayerMask groundLayerMask = 1;
        [SerializeField] private LayerMask stairsLayerMask = 1;

        private Vector2 _scroll;
        private string _lastResult;

        private enum SetupMode
        {
            Core,
            FPS
        }

        [MenuItem("Tools/Character Controller/Setup Wizard", false, -20)]
        public static void Open()
        {
            CharacterControllerSetupWizard window = GetWindow<CharacterControllerSetupWizard>("CC Setup Wizard");
            window.minSize = new Vector2(440f, 500f);
        }

        private void OnEnable()
        {
            if (!targetPlayer && Selection.activeGameObject)
                targetPlayer = Selection.activeGameObject.GetComponentInParent<PlayerController>()?.gameObject ?? Selection.activeGameObject;
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("Motion Core Setup Wizard", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Use this wizard when you do not want to manually pick scripts from the package. It creates or configures a player with the expected components, input assets, presets, camera references, and FPS add-on wiring.",
                MessageType.Info);

            DrawSetupOptions();
            DrawActions();
            DrawResult();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("What It Creates", EditorStyles.boldLabel);
            DrawModeDescription();

            EditorGUILayout.EndScrollView();
        }

        private void DrawSetupOptions()
        {
            EditorGUILayout.Space(8f);
            setupMode = (SetupMode)EditorGUILayout.EnumPopup("Controller Type", setupMode);
            if (setupMode == SetupMode.FPS && !CharacterControllerSetupWizardUtility.HasFpsAddOn())
            {
                EditorGUILayout.HelpBox(
                    "The FPS add-on is not available in this project. Import FPSFirstPerson or switch Controller Type to Core.",
                    MessageType.Warning);
            }

            createNewPlayer = EditorGUILayout.Toggle("Create New Player", createNewPlayer);

            using (new EditorGUI.DisabledScope(createNewPlayer))
                targetPlayer = (GameObject)EditorGUILayout.ObjectField("Target Player", targetPlayer, typeof(GameObject), true);

            createCameraRig = EditorGUILayout.Toggle(setupMode == SetupMode.FPS ? "Create FPS Camera Rig" : "Create CameraFollow Rig", createCameraRig);
            if (setupMode == SetupMode.FPS)
                assignDemoFpsWeapon = EditorGUILayout.Toggle("Assign Demo Rifle", assignDemoFpsWeapon);

            groundLayerMask = CharacterControllerSetupWizardUtility.LayerMaskField("Ground Layers", groundLayerMask);
            stairsLayerMask = CharacterControllerSetupWizardUtility.LayerMaskField("Stairs Layers", stairsLayerMask);
        }

        private void DrawActions()
        {
            EditorGUILayout.Space(10f);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(setupMode == SetupMode.FPS && !CharacterControllerSetupWizardUtility.HasFpsAddOn()))
                {
                    if (GUILayout.Button(createNewPlayer ? "Create Controller" : "Configure Selected", GUILayout.Height(34f)))
                        RunSetup();
                }

                if (GUILayout.Button("Validate", GUILayout.Height(34f)))
                    OpenValidatorForTarget();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Build Core Demo"))
                    EditorApplication.ExecuteMenuItem("Tools/Character Controller/Build Demo Scene");

                using (new EditorGUI.DisabledScope(!CharacterControllerSetupWizardUtility.HasFpsAddOn()))
                {
                    if (GUILayout.Button("Build FPS Demo"))
                        EditorApplication.ExecuteMenuItem("Tools/Character Controller/Build FPS Demo Scene");
                }
            }
        }

        private void DrawResult()
        {
            if (string.IsNullOrEmpty(_lastResult))
                return;

            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(_lastResult, MessageType.Info);
        }

        private void DrawModeDescription()
        {
            if (setupMode == SetupMode.Core)
            {
                EditorGUILayout.HelpBox(
                    "Core setup adds Rigidbody, CapsuleCollider, InputHandler, PlayerController, the core input asset, a movement preset, walkable layer masks, and an optional third-person CameraFollow rig.",
                    MessageType.None);
                return;
            }

            EditorGUILayout.HelpBox(
                "FPS setup includes the Core setup plus FPS input, command bus, first-person camera, view motion, ADS, recoil, weapon sway, weapon manager, interaction, inventory, footsteps, hitmarker feedback, parkour, and FPSModule. Demo weapon data is optional.",
                MessageType.None);
        }

        private void RunSetup()
        {
            if (setupMode == SetupMode.FPS && !CharacterControllerSetupWizardUtility.HasFpsAddOn())
            {
                EditorUtility.DisplayDialog("Setup Wizard", "The FPS add-on is not imported. Switch to Core setup or import FPSFirstPerson.", "OK");
                return;
            }

            GameObject player = ResolvePlayer();
            if (!player)
                return;

            Undo.SetCurrentGroupName("Character Controller Setup Wizard");
            int undoGroup = Undo.GetCurrentGroup();

            PlayerController controller = ConfigureCore(player);
            if (setupMode == SetupMode.FPS)
                ConfigureFps(player);

            Selection.activeGameObject = player;
            EditorGUIUtility.PingObject(player);
            EditorSceneManager.MarkSceneDirty(player.scene);
            Undo.CollapseUndoOperations(undoGroup);

            _lastResult = $"{setupMode} controller configured on '{player.name}'. Run Validate to review project-specific layer, input, and reference warnings.";
            Repaint();

            if (controller)
                OpenValidatorForTarget();
        }

        private GameObject ResolvePlayer()
        {
            if (createNewPlayer)
            {
                GameObject player = new GameObject(setupMode == SetupMode.FPS ? "FPS Player" : "Motion Core Player");
                Undo.RegisterCreatedObjectUndo(player, "Create Character Controller Player");
                player.tag = CharacterControllerSetupWizardUtility.EnsureTag("Player") ? "Player" : player.tag;
                player.transform.position = Vector3.zero;
                targetPlayer = player;
                return player;
            }

            if (targetPlayer)
                return targetPlayer;

            EditorUtility.DisplayDialog("Setup Wizard", "Assign a Target Player or enable Create New Player.", "OK");
            return null;
        }

        private PlayerController ConfigureCore(GameObject player)
        {
            Rigidbody body = GetOrAddComponent<Rigidbody>(player);
            CapsuleCollider capsule = GetOrAddComponent<CapsuleCollider>(player);
            InputHandler inputHandler = GetOrAddComponent<InputHandler>(player);
            PlayerController controller = GetOrAddComponent<PlayerController>(player);

            ConfigureRigidbody(body);
            ConfigureCapsule(capsule);
            ConfigureInputHandler(inputHandler, setupMode == SetupMode.FPS);
            ConfigurePlayerController(controller, body, inputHandler, capsule);

            if (createCameraRig && setupMode == SetupMode.Core)
                ConfigureThirdPersonCamera(player.transform);

            return controller;
        }

        private void ConfigureRigidbody(Rigidbody body)
        {
            Undo.RecordObject(body, "Configure Character Rigidbody");
            body.isKinematic = false;
            body.useGravity = true;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            EditorUtility.SetDirty(body);
        }

        private void ConfigureCapsule(CapsuleCollider capsule)
        {
            Undo.RecordObject(capsule, "Configure Character Capsule");
            capsule.radius = 0.32f;
            capsule.height = 1.8f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.direction = 1;
            EditorUtility.SetDirty(capsule);
        }

        private void ConfigureInputHandler(InputHandler inputHandler, bool includeFpsInput)
        {
            SerializedObject serializedInput = new SerializedObject(inputHandler);
            serializedInput.FindProperty("movementActionMapName").stringValue = "Control";
            serializedInput.FindProperty("movementActionsAsset").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(CoreInputPath);

            SerializedProperty extensionAssets = serializedInput.FindProperty("extensionActionAssets");
            if (includeFpsInput)
            {
                InputActionAsset fpsInput = AssetDatabase.LoadAssetAtPath<InputActionAsset>(FpsInputPath);
                extensionAssets.arraySize = fpsInput ? 1 : 0;
                if (fpsInput)
                    extensionAssets.GetArrayElementAtIndex(0).objectReferenceValue = fpsInput;
            }
            else
            {
                extensionAssets.arraySize = 0;
            }

            serializedInput.ApplyModifiedProperties();
            EditorUtility.SetDirty(inputHandler);
        }

        private void ConfigurePlayerController(PlayerController controller, Rigidbody body, InputHandler inputHandler, CapsuleCollider capsule)
        {
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("<RigidBody>k__BackingField").objectReferenceValue = body;
            serializedController.FindProperty("<InputHandler>k__BackingField").objectReferenceValue = inputHandler;
            serializedController.FindProperty("<CapsuleCollider>k__BackingField").objectReferenceValue = capsule;
            serializedController.FindProperty("<MotorSettings>k__BackingField").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<CharacterMotorSettings>(setupMode == SetupMode.FPS ? TacticalMotorSettingsPath : ParkourLiteMotorSettingsPath);
            serializedController.FindProperty("<GroundLayerMask>k__BackingField").intValue = groundLayerMask.value != 0 ? groundLayerMask.value : LayerMask.GetMask("Default");
            serializedController.FindProperty("<StairsLayerMask>k__BackingField").intValue = stairsLayerMask.value != 0 ? stairsLayerMask.value : LayerMask.GetMask("Default");
            serializedController.FindProperty("<AlignToSlopeNormal>k__BackingField").boolValue = setupMode != SetupMode.FPS;
            serializedController.ApplyModifiedProperties();
            EditorUtility.SetDirty(controller);
        }

        private void ConfigureThirdPersonCamera(Transform player)
        {
            Camera camera = Camera.main;
            if (!camera)
            {
                GameObject cameraObject = new GameObject("Character Camera");
                Undo.RegisterCreatedObjectUndo(cameraObject, "Create Character Camera");
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = player.position + new Vector3(0f, 2.3f, -5f);
                cameraObject.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
                camera = Undo.AddComponent<Camera>(cameraObject);
                Undo.AddComponent<AudioListener>(cameraObject);
            }

            CameraFollow follow = camera.GetComponent<CameraFollow>() ?? Undo.AddComponent<CameraFollow>(camera.gameObject);
            SerializedObject serializedFollow = new SerializedObject(follow);
            serializedFollow.FindProperty("target").objectReferenceValue = player;
            serializedFollow.FindProperty("autoFindTargetInScene").boolValue = false;
            serializedFollow.ApplyModifiedProperties();
            EditorUtility.SetDirty(follow);
        }

        private void ConfigureFps(GameObject player)
        {
            for (int i = 0; i < FpsComponentTypeNames.Length; i++)
                CharacterControllerSetupWizardUtility.EnsureComponentByTypeName(player, FpsComponentTypeNames[i]);

            Transform cameraRoot = createCameraRig ? EnsureChild(player.transform, "FPS Camera Root", new Vector3(0f, 1.55f, 0f)) : player.transform.Find("FPS Camera Root");
            Camera camera = null;
            if (createCameraRig && cameraRoot)
                camera = EnsureFpsCamera(cameraRoot);

            Transform weaponRoot = cameraRoot ? EnsureChild(cameraRoot, "FPS Weapon Root", new Vector3(0.2f, -0.22f, 0.55f)) : null;

            AssignFpsObjectReference(player, "CharacterMovement.FPS.FpsCameraController", "cameraRoot", cameraRoot);
            AssignFpsObjectReference(player, "CharacterMovement.FPS.FpsCameraController", "playerCamera", camera);
            AssignFpsAssetReference(player, "CharacterMovement.FPS.FpsCameraController", "configuration", FpsCameraConfigPath);
            AssignFpsObjectReference(player, "CharacterMovement.FPS.FPSViewMotion", "weaponRoot", weaponRoot);
            AssignFpsAssetReference(player, "CharacterMovement.FPS.AdsController", "settings", FpsAdsSettingsPath);
            AssignFpsAssetReference(player, "CharacterMovement.FPS.WeaponSwayController", "profile", FpsSwayProfilePath);
            AssignFpsAssetReference(player, "CharacterMovement.FPS.RecoilController", "fallbackProfile", FpsRecoilProfilePath);
            AssignFpsAssetReference(player, "CharacterMovement.FPS.FpsParkourController", "settings", FpsParkourSettingsPath);
            AssignFpsAssetReference(player, "CharacterMovement.FPS.HitmarkerFeedbackController", "settings", FpsHitmarkerSettingsPath);
            AssignFpsObjectReference(player, "CharacterMovement.FPS.WeaponManager", "weaponRoot", weaponRoot);

            if (assignDemoFpsWeapon)
                AssignFpsStartingWeapon(player);
        }

        private Camera EnsureFpsCamera(Transform cameraRoot)
        {
            Transform cameraTransform = cameraRoot.Find("FPS Camera");
            GameObject cameraObject = cameraTransform ? cameraTransform.gameObject : new GameObject("FPS Camera");
            if (!cameraTransform)
            {
                Undo.RegisterCreatedObjectUndo(cameraObject, "Create FPS Camera");
                cameraObject.transform.SetParent(cameraRoot);
                cameraObject.transform.localPosition = Vector3.zero;
                cameraObject.transform.localRotation = Quaternion.identity;
            }

            cameraObject.tag = CharacterControllerSetupWizardUtility.EnsureTag("MainCamera") ? "MainCamera" : cameraObject.tag;
            Camera camera = cameraObject.GetComponent<Camera>() ?? Undo.AddComponent<Camera>(cameraObject);
            camera.fieldOfView = 72f;
            camera.nearClipPlane = 0.03f;

            if (!cameraObject.GetComponent<AudioListener>())
                Undo.AddComponent<AudioListener>(cameraObject);

            return camera;
        }

        private void AssignFpsStartingWeapon(GameObject player)
        {
            Component manager = CharacterControllerSetupWizardUtility.FindComponentByTypeName(player, "CharacterMovement.FPS.WeaponManager");
            if (!manager)
                return;

            UnityEngine.Object rifle = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(FpsRifleDefinitionPath);
            if (!rifle)
                return;

            SerializedObject serializedManager = new SerializedObject(manager);
            SerializedProperty startingWeapons = serializedManager.FindProperty("startingWeapons");
            if (startingWeapons == null || !startingWeapons.isArray)
                return;

            startingWeapons.arraySize = 1;
            startingWeapons.GetArrayElementAtIndex(0).objectReferenceValue = rifle;
            serializedManager.ApplyModifiedProperties();
            EditorUtility.SetDirty(manager);
        }

        private void AssignFpsObjectReference(GameObject player, string typeName, string propertyName, UnityEngine.Object value)
        {
            if (!value)
                return;

            Component component = CharacterControllerSetupWizardUtility.FindComponentByTypeName(player, typeName);
            if (!component)
                return;

            SerializedObject serializedObject = new SerializedObject(component);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
                return;

            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(component);
        }

        private void AssignFpsAssetReference(GameObject player, string typeName, string propertyName, string assetPath)
        {
            UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            AssignFpsObjectReference(player, typeName, propertyName, asset);
        }

        private Transform EnsureChild(Transform parent, string childName, Vector3 localPosition)
        {
            Transform child = parent.Find(childName);
            if (!child)
            {
                GameObject childObject = new GameObject(childName);
                Undo.RegisterCreatedObjectUndo(childObject, "Create " + childName);
                child = childObject.transform;
                child.SetParent(parent);
            }

            child.localPosition = localPosition;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
            return child;
        }

        private T GetOrAddComponent<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component ? component : Undo.AddComponent<T>(gameObject);
        }

        private void OpenValidatorForTarget()
        {
            if (targetPlayer)
                Selection.activeGameObject = targetPlayer;

            PlayerController controller = targetPlayer ? targetPlayer.GetComponentInParent<PlayerController>() : null;
            if (controller)
                CharacterControllerValidationWindow.OpenFor(controller);
            else
                CharacterControllerValidationWindow.Open();
        }

    }
}
