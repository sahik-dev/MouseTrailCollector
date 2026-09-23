using System;
using CharacterMovement;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CharacterMovement.Editor
{
    public sealed partial class CharacterControllerValidationWindow
    {
        private const string FpsInputPath = "Assets/Character Controller/FPSFirstPerson/Input/FPSControls.inputactions";
        private const string FpsCameraConfigPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoFpsCamera.asset";
        private const string FpsAdsSettingsPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoAdsSettings.asset";
        private const string FpsParkourSettingsPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoParkourSettings.asset";
        private const string FpsRecoilProfilePath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoRifleRecoil.asset";
        private const string FpsSwayProfilePath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoWeaponSway.asset";
        private const string FpsRifleDefinitionPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoRifle.asset";
        private const string FpsHitmarkerSettingsPath = "Assets/Character Controller/FPSFirstPerson/Examples/Data/DemoHitmarkerSettings.asset";
        private const string FpsAnimationsFolder = "Assets/Character Controller/FPSFirstPerson/Examples/Animations";
        private const string FpsAnimatorControllerPath = FpsAnimationsFolder + "/DemoLocomotion.controller";

        private static readonly string[] RequiredFpsAnimationPaths =
        {
            FpsAnimatorControllerPath,
            FpsAnimationsFolder + "/DemoBody_Idle.anim",
            FpsAnimationsFolder + "/DemoBody_Crouch.anim",
            FpsAnimationsFolder + "/DemoBody_Prone.anim",
            FpsAnimationsFolder + "/DemoBody_GroundSlide.anim"
        };

        private static readonly string[] RequiredFpsActions =
        {
            "Look",
            "Fire",
            "Aim",
            "Reload",
            "Melee",
            "Use",
            "Weapon1",
            "Weapon2",
            "Weapon3",
            "Weapon4"
        };

        private void ValidateFpsInput()
        {
            InputHandler inputHandler = targetController.GetComponent<InputHandler>();
            if (!inputHandler || !HasFpsAddOnComponents(targetController.gameObject))
                return;

            SerializedObject input = new SerializedObject(inputHandler);
            SerializedProperty extensionAssets = input.FindProperty("extensionActionAssets");
            InputActionAsset fpsAsset = FindActionAssetWithMap(extensionAssets, "FPS");
            if (fpsAsset)
            {
                ValidateActionMap(fpsAsset, "FPS", RequiredFpsActions, "FPS input");
                return;
            }

            AddFix(
                "FPS extension input asset is missing",
                "The FPS add-on is present, but InputHandler does not reference an input asset with the FPS action map.",
                () => AppendExtensionInputAsset(inputHandler, AssetDatabase.LoadAssetAtPath<InputActionAsset>(FpsInputPath)));
        }

        private void ValidateFpsDemoAssets()
        {
            if (!HasFpsAddOnComponents(targetController.gameObject) && !AssetDatabase.IsValidFolder("Assets/Character Controller/FPSFirstPerson"))
                return;

            for (int i = 0; i < RequiredFpsAnimationPaths.Length; i++)
            {
                if (!AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(RequiredFpsAnimationPaths[i]))
                {
                    AddFix(
                        "FPS demo animation assets are missing",
                        "The FPS demo expects generated locomotion sample clips and an animator controller. Generate them before shipping or before opening the FPS demo scene.",
                        CreateFpsDemoAnimationAssets);
                    return;
                }
            }
        }

        private void ValidateFpsCamera()
        {
            Component cameraController = FindComponentByTypeName(targetController.gameObject, "FpsCameraController");
            if (!cameraController)
                return;

            SerializedObject camera = new SerializedObject(cameraController);
            SerializedProperty rootProperty = camera.FindProperty("cameraRoot");
            SerializedProperty configProperty = camera.FindProperty("configuration");

            if (configProperty != null && !configProperty.objectReferenceValue)
            {
                AddFix(
                    "FPS camera configuration is missing",
                    "FpsCameraController will create a runtime fallback config. Assign a camera config asset so the camera starts at the intended eye height.",
                    () => AssignSerializedObjectReference(cameraController, "configuration", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(FpsCameraConfigPath)));
            }

            Transform cameraRoot = rootProperty?.objectReferenceValue as Transform;
            if (cameraRoot && cameraRoot.localPosition.y < 1.2f)
            {
                AddFix(
                    "FPS camera root is too low",
                    "The FPS camera root is below eye height and will feel like the camera starts near the player's feet.",
                    () =>
                    {
                        Undo.RecordObject(cameraRoot, "Fix FPS Camera Height");
                        Vector3 position = cameraRoot.localPosition;
                        position.y = 1.55f;
                        if (Mathf.Abs(position.z) < 0.001f)
                            position.z = 0.02f;
                        cameraRoot.localPosition = position;
                        EditorUtility.SetDirty(cameraRoot);
                        MarkSceneDirty();
                    });
            }

            UnityEngine.Object config = configProperty?.objectReferenceValue;
            if (config)
                ValidateFpsCameraConfigHeight(config);
        }

        private void ValidateFpsCameraConfigHeight(UnityEngine.Object config)
        {
            SerializedObject serializedConfig = new SerializedObject(config);
            SerializedProperty cameraLocalPosition = serializedConfig.FindProperty("cameraLocalPosition");
            if (cameraLocalPosition == null || cameraLocalPosition.vector3Value.y >= 1.2f)
                return;

            AddFix(
                "FPS camera config eye height is too low",
                "FpsCameraConfig.CameraLocalPosition is below a normal standing eye height for the included controller capsule.",
                () =>
                {
                    serializedConfig.Update();
                    SerializedProperty freshPosition = serializedConfig.FindProperty("cameraLocalPosition");
                    Vector3 position = freshPosition.vector3Value;
                    position.y = 1.55f;
                    if (Mathf.Abs(position.z) < 0.001f)
                        position.z = 0.02f;
                    freshPosition.vector3Value = position;
                    serializedConfig.ApplyModifiedProperties();
                    EditorUtility.SetDirty(config);
                });
        }

        private void ValidateFpsDemoReferences()
        {
            if (!HasFpsAddOnComponents(targetController.gameObject))
                return;

            ValidateComponentObjectReference(
                "AdsController",
                "settings",
                FpsAdsSettingsPath,
                "FPS ADS settings are missing",
                "AdsController will use runtime fallback values. Assign an ADS settings asset for predictable demo and project behavior.");

            ValidateComponentObjectReference(
                "FpsParkourController",
                "settings",
                FpsParkourSettingsPath,
                "FPS parkour settings are missing",
                "FpsParkourController will use runtime fallback values. Assign parkour settings so wall-run, mantle, vault, and ledge tuning are explicit.");

            ValidateComponentObjectReference(
                "RecoilController",
                "fallbackProfile",
                FpsRecoilProfilePath,
                "FPS recoil profile is missing",
                "RecoilController needs a fallback profile for weapons that do not override recoil.");

            ValidateComponentObjectReference(
                "WeaponSwayController",
                "profile",
                FpsSwayProfilePath,
                "FPS weapon sway profile is missing",
                "WeaponSwayController will use runtime fallback values. Assign a sway profile for predictable weapon presentation.");

            ValidateComponentObjectReference(
                "HitmarkerFeedbackController",
                "settings",
                FpsHitmarkerSettingsPath,
                "FPS hitmarker settings are missing",
                "HitmarkerFeedbackController will dispatch events, but visual/audio receivers need a settings asset for predictable feedback timing and colors.");

            ValidateWeaponManagerLoadout();
        }

        private void ValidateFpsParkourSettings()
        {
            Component parkourController = FindComponentByTypeName(targetController.gameObject, "FpsParkourController");
            if (!parkourController)
                return;

            SerializedObject serializedController = new SerializedObject(parkourController);
            SerializedProperty settingsProperty = serializedController.FindProperty("settings");
            UnityEngine.Object settings = settingsProperty?.objectReferenceValue;
            if (!settings)
                return;

            SerializedObject serializedSettings = new SerializedObject(settings);

            SerializedProperty parkourLayers = serializedSettings.FindProperty("parkourLayers");
            if (parkourLayers != null && parkourLayers.intValue == 0)
            {
                AddFix(
                    "FPS parkour layer mask is empty",
                    "FpsParkourSettings.ParkourLayers is empty, so mantle, vault, ledge, and wall-run detection cannot find world geometry.",
                    () =>
                    {
                        SerializedObject freshSettings = new SerializedObject(settings);
                        SerializedProperty freshMask = freshSettings.FindProperty("parkourLayers");
                        if (freshMask != null)
                        {
                            int fallbackMask = targetController.GroundLayerMask.value != 0 ? targetController.GroundLayerMask.value : LayerMask.GetMask("Default");
                            freshMask.intValue = fallbackMask;
                            freshSettings.ApplyModifiedProperties();
                            EditorUtility.SetDirty(settings);
                        }
                    });
            }

            SerializedProperty controlledDownwardSpeed = serializedSettings.FindProperty("wallRunControlledDownwardSpeed");
            SerializedProperty maximumDownwardSpeed = serializedSettings.FindProperty("maximumWallRunDownwardSpeed");
            if (controlledDownwardSpeed != null
                && maximumDownwardSpeed != null
                && maximumDownwardSpeed.floatValue < controlledDownwardSpeed.floatValue)
            {
                AddFix(
                    "FPS wall-run downward speed limits conflict",
                    "MaximumWallRunDownwardSpeed must be greater than or equal to WallRunControlledDownwardSpeed, otherwise valid wall-runs can fail or end inconsistently.",
                    () => SetFloatProperty(settings, "maximumWallRunDownwardSpeed", Mathf.Max(0f, GetFloatProperty(settings, "wallRunControlledDownwardSpeed"))));
            }

            SerializedProperty startHeight = serializedSettings.FindProperty("minimumWallRunStartHeight");
            SerializedProperty exitDistance = serializedSettings.FindProperty("wallRunGroundExitDistance");
            if (startHeight != null
                && exitDistance != null
                && startHeight.floatValue < exitDistance.floatValue + 0.05f)
            {
                AddFix(
                    "FPS wall-run ground clearance values conflict",
                    "MinimumWallRunStartHeight should stay above WallRunGroundExitDistance so ground-level wall contact cannot become wall-walking.",
                    () => SetFloatProperty(settings, "minimumWallRunStartHeight", GetFloatProperty(settings, "wallRunGroundExitDistance") + 0.05f));
            }

            SerializedProperty minimumWallNormalY = serializedSettings.FindProperty("minimumWallNormalY");
            SerializedProperty maximumWallNormalY = serializedSettings.FindProperty("maximumWallNormalY");
            if (minimumWallNormalY != null
                && maximumWallNormalY != null
                && maximumWallNormalY.floatValue < minimumWallNormalY.floatValue)
            {
                AddFix(
                    "FPS wall-run normal range is invalid",
                    "MaximumWallNormalY must be greater than or equal to MinimumWallNormalY, otherwise no wall can satisfy the configured normal range.",
                    () => SetFloatProperty(settings, "maximumWallNormalY", GetFloatProperty(settings, "minimumWallNormalY")));
            }
        }

        private void ValidateComponentObjectReference(string componentTypeName, string propertyName, string assetPath, string title, string description)
        {
            Component component = FindComponentByTypeName(targetController.gameObject, componentTypeName);
            if (!component)
                return;

            SerializedObject serializedObject = new SerializedObject(component);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue)
                return;

            AddFix(title, description, () => AssignSerializedObjectReference(component, propertyName, AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath)));
        }

        private void ValidateWeaponManagerLoadout()
        {
            Component weaponManager = FindComponentByTypeName(targetController.gameObject, "WeaponManager");
            if (!weaponManager)
                return;

            SerializedObject serializedObject = new SerializedObject(weaponManager);
            SerializedProperty startingWeapons = serializedObject.FindProperty("startingWeapons");
            bool missingFirstWeapon = startingWeapons == null
                || !startingWeapons.isArray
                || startingWeapons.arraySize == 0
                || !startingWeapons.GetArrayElementAtIndex(0).objectReferenceValue;

            if (!missingFirstWeapon)
                return;

            AddFix(
                "FPS starting weapon is missing",
                "WeaponManager has no starting weapon, so the FPS demo starts unarmed.",
                () => AssignFirstArrayObjectReference(weaponManager, "startingWeapons", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(FpsRifleDefinitionPath)));
        }

        private void AppendExtensionInputAsset(InputHandler inputHandler, InputActionAsset asset)
        {
            if (!asset)
            {
                Debug.LogWarning("[MotionCore Validator] FPS input asset was not found at " + FpsInputPath);
                return;
            }

            SerializedObject input = new SerializedObject(inputHandler);
            input.Update();
            SerializedProperty array = input.FindProperty("extensionActionAssets");
            if (array == null || !array.isArray)
                return;

            for (int i = 0; i < array.arraySize; i++)
            {
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == asset)
                    return;
            }

            array.InsertArrayElementAtIndex(array.arraySize);
            array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = asset;
            input.ApplyModifiedProperties();
            EditorUtility.SetDirty(inputHandler);
            MarkSceneDirty();
        }

        private void AssignFirstArrayObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            if (!value)
            {
                Debug.LogWarning("[MotionCore Validator] Asset was not found for array property '" + propertyName + "'.");
                return;
            }

            SerializedObject serializedObject = new SerializedObject(target);
            serializedObject.Update();
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null && property.isArray)
            {
                if (property.arraySize == 0)
                    property.arraySize = 1;
                property.GetArrayElementAtIndex(0).objectReferenceValue = value;
            }
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
            MarkSceneDirty();
        }

        private static float GetFloatProperty(UnityEngine.Object target, string propertyName)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            return property != null ? property.floatValue : 0f;
        }

        private static void SetFloatProperty(UnityEngine.Object target, string propertyName, float value)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            serializedObject.Update();
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null)
                property.floatValue = value;
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }

        private static bool HasFpsAddOnComponents(GameObject gameObject)
        {
            Component[] components = gameObject.GetComponentsInChildren<Component>(true);
            foreach (Component component in components)
            {
                if (!component)
                    continue;

                Type componentType = component.GetType();
                string namespaceName = componentType.Namespace ?? string.Empty;
                if (namespaceName.StartsWith("CharacterMovement.FPS", StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private void CreateFpsDemoAnimationAssets()
        {
            bool executed = EditorApplication.ExecuteMenuItem("Tools/Character Controller/Create FPS Demo Animation Assets");
            if (!executed)
                Debug.LogWarning("[MotionCore Validator] FPS demo animation generator menu item was not found.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
