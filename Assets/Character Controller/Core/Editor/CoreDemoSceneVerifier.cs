using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CharacterMovement.Editor
{
    public static class CoreDemoSceneVerifier
    {
        private const string ScenePath = "Assets/Character Controller/Core/Scenes/DemoScene.unity";

        [MenuItem("Tools/Character Controller/Verify Core Demo Scene")]
        public static void Verify()
        {
            if (TryVerify(out string report))
            {
                Debug.Log(report);
                return;
            }

            Debug.LogError(report);
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Core Demo Verification Failed", report, "OK");
        }

        public static void VerifyFromCommandLine()
        {
            if (!TryVerify(out string report))
                throw new InvalidOperationException(report);

            Debug.Log(report);
        }

        private static bool TryVerify(out string report)
        {
            List<string> failures = new List<string>();
            if (!File.Exists(ScenePath))
            {
                failures.Add("Core demo scene file does not exist: " + ScenePath);
                report = BuildReport(failures);
                return false;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            DemoSceneVerificationUtility.AddMissingScriptFailures(scene, failures);

            ValidateRequiredObjects(scene, failures);
            ValidatePlayer(scene, failures);
            ValidateCamera(scene, failures);

            report = BuildReport(failures);
            return failures.Count == 0;
        }

        private static void ValidateRequiredObjects(Scene scene, IList<string> failures)
        {
            DemoSceneVerificationUtility.RequireObject(scene, "Environment", failures, out _);
            DemoSceneVerificationUtility.RequireObject(scene, "Stairs", failures, out _);
            DemoSceneVerificationUtility.RequireObject(scene, "Ramp_Walkable", failures, out _);
            DemoSceneVerificationUtility.RequireObject(scene, "Slope_Steep", failures, out _);
            DemoSceneVerificationUtility.RequireObject(scene, "MovementGym", failures, out _);
            DemoSceneVerificationUtility.RequireObject(scene, "UnevenTerrain", failures, out _);
            DemoSceneVerificationUtility.RequireObject(scene, "LowCeiling", failures, out _);
            DemoSceneVerificationUtility.RequireObject(scene, "MovingPlatform_Test", failures, out GameObject movingPlatform);
            DemoSceneVerificationUtility.RequireObject(scene, "Step_TooHigh", failures, out _);
            DemoSceneVerificationUtility.RequireObject(scene, "HUD_Canvas", failures, out _);

            if (movingPlatform)
            {
                DemoSceneVerificationUtility.RequireComponent(movingPlatform, "Core demo moving platform", failures, out MovingPlatform _);
                DemoSceneVerificationUtility.RequireComponent(movingPlatform, "Core demo moving platform", failures, out DemoMovingPlatformMover _);
            }
        }

        private static void ValidatePlayer(Scene scene, IList<string> failures)
        {
            if (!DemoSceneVerificationUtility.RequireObject(scene, "Player", failures, out GameObject player))
                return;

            DemoSceneVerificationUtility.RequireComponent(player, "Core demo player", failures, out Rigidbody rigidbody);
            DemoSceneVerificationUtility.RequireComponent(player, "Core demo player", failures, out CapsuleCollider capsule);
            DemoSceneVerificationUtility.RequireComponent(player, "Core demo player", failures, out InputHandler inputHandler);
            DemoSceneVerificationUtility.RequireComponent(player, "Core demo player", failures, out DemoHudToggle _);

            if (!DemoSceneVerificationUtility.RequireComponent(player, "Core demo player", failures, out PlayerController controller))
                return;

            if (DemoSceneVerificationUtility.GetObjectReference(controller, "<RigidBody>k__BackingField") != rigidbody)
                failures.Add("Core demo PlayerController does not reference the generated Rigidbody.");

            if (DemoSceneVerificationUtility.GetObjectReference(controller, "<InputHandler>k__BackingField") != inputHandler)
                failures.Add("Core demo PlayerController does not reference the generated InputHandler.");

            if (DemoSceneVerificationUtility.GetObjectReference(controller, "<CapsuleCollider>k__BackingField") != capsule)
                failures.Add("Core demo PlayerController does not reference the generated CapsuleCollider.");

            if (!DemoSceneVerificationUtility.GetObjectReference(controller, "<MotorSettings>k__BackingField"))
                failures.Add("Core demo PlayerController does not reference a CharacterMotorSettings preset.");

            if (!DemoSceneVerificationUtility.GetObjectReference(inputHandler, "movementActionsAsset"))
                failures.Add("Core demo InputHandler does not reference Controls.inputactions.");

            if (DemoSceneVerificationUtility.GetString(inputHandler, "movementActionMapName") != "Control")
                failures.Add("Core demo InputHandler is not configured for the Control action map.");
        }

        private static void ValidateCamera(Scene scene, IList<string> failures)
        {
            if (!DemoSceneVerificationUtility.RequireObject(scene, "Main Camera", failures, out GameObject cameraObject))
                return;

            DemoSceneVerificationUtility.RequireComponent(cameraObject, "Core demo camera", failures, out Camera _);
            if (!DemoSceneVerificationUtility.RequireComponent(cameraObject, "Core demo camera", failures, out CameraFollow follow))
                return;

            if (!DemoSceneVerificationUtility.GetObjectReference(follow, "target"))
                failures.Add("Core demo CameraFollow target is not assigned.");
        }

        private static string BuildReport(IReadOnlyList<string> failures)
        {
            if (failures.Count == 0)
                return "[CharacterController] Core demo scene verification passed.";

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("[CharacterController] Core demo scene verification failed:");
            for (int i = 0; i < failures.Count; i++)
                builder.Append("- ").AppendLine(failures[i]);
            return builder.ToString();
        }
    }
}
