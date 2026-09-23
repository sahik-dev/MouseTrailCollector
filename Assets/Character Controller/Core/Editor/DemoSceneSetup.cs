using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CharacterMovement.Editor
{

    public static class DemoSceneSetup
    {

        private const string MatGround   = "Assets/Character Controller/Core/Materials/GridWhite_01_Mat.mat";
        private const string MatStairs   = "Assets/Character Controller/Core/Materials/GridBlue_01_Mat.mat";
        private const string MatRamp     = "Assets/Character Controller/Core/Materials/GridOrange_01_Mat.mat";
        private const string MatPlatform = "Assets/Character Controller/Core/Materials/GreyBlue_Mat.mat";
        private const string MatJump     = "Assets/Character Controller/Core/Materials/Blue_Mat.mat";
        private const string ScenePath   = "Assets/Character Controller/Core/Scenes/DemoScene.unity";
        private const string CoreInputPath = "Assets/Character Controller/Core/Scripts/Input/Controls.inputactions";
        private const string MotorSettingsPath = "Assets/Character Controller/Core/Data/ParkourLiteMotorSettings.asset";

        private static Material _matGround, _matStairs, _matRamp, _matPlatform, _matJump;

        [MenuItem("Tools/Character Controller/Build Demo Scene")]
        public static void Build()
        {
            BuildInternal(!Application.isBatchMode);
        }

        public static void BuildFromCommandLine()
        {
            BuildInternal(false);
        }

        private static void BuildInternal(bool interactive)
        {
            if (interactive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            LoadMaterials();
            ConfigureLighting();

            var env = new GameObject("Environment");

            CreateGround(env.transform);
            CreateStairs(env.transform);
            CreateWalkableRamp(env.transform);
            CreateSteepSlope(env.transform);
            CreateLandingPlatform(env.transform);
            CreateJumpSection(env.transform);
            CreateMovementGym(env.transform);
            CreateWalls(env.transform);

            var player = CreatePlayer();

            ConfigureCamera(player.transform);

            CreateHUD();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log("[CharacterController] Demo scene saved to: " + ScenePath);
            if (interactive)
            {
                EditorUtility.DisplayDialog("Done", "Demo scene built!\n\n" + ScenePath, "Open it");
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        private static void LoadMaterials()
        {
            _matGround   = AssetDatabase.LoadAssetAtPath<Material>(MatGround);
            _matStairs   = AssetDatabase.LoadAssetAtPath<Material>(MatStairs);
            _matRamp     = AssetDatabase.LoadAssetAtPath<Material>(MatRamp);
            _matPlatform = AssetDatabase.LoadAssetAtPath<Material>(MatPlatform);
            _matJump     = AssetDatabase.LoadAssetAtPath<Material>(MatJump);
        }

        private static void ApplyMaterial(GameObject go, Material mat)
        {
            if (mat && go.TryGetComponent<Renderer>(out var r))
                r.sharedMaterial = mat;
        }

        private static void ConfigureLighting()
        {
            var light = Object.FindAnyObjectByType<Light>();
            if (light)
            {
                light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                light.intensity = 1.2f;
                light.shadows = LightShadows.Soft;
            }

            RenderSettings.ambientMode  = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.28f, 0.35f);
        }

        private static void CreateGround(Transform parent)
        {

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(parent);
            go.transform.position   = new Vector3(0f, -0.25f, 5f);
            go.transform.localScale = new Vector3(30f, 0.5f, 28f);
            ApplyMaterial(go, _matGround);
        }

        private static void CreateStairs(Transform parent)
        {
            const int   steps      = 10;
            const float stepH      = 0.30f;
            const float stepD      = 0.40f;
            const float stepW      = 5.00f;
            const float startZ     = 3.00f;

            var root = new GameObject("Stairs");
            root.transform.SetParent(parent);

            for (int i = 0; i < steps; i++)
            {
                float solidH   = (i + 1) * stepH;
                float centerY  = solidH * 0.5f;
                float centerZ  = startZ + (i + 0.5f) * stepD;

                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = $"Step_{i:00}";
                step.transform.SetParent(root.transform);
                step.transform.position   = new Vector3(0f, centerY, centerZ);
                step.transform.localScale = new Vector3(stepW, solidH, stepD);
                ApplyMaterial(step, _matStairs);
            }
        }

        private static void CreateLandingPlatform(Transform parent)
        {

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "LandingPlatform";
            go.transform.SetParent(parent);
            go.transform.position   = new Vector3(0f, 3.25f, 9.5f);
            go.transform.localScale = new Vector3(7f, 0.5f, 5f);
            ApplyMaterial(go, _matPlatform);
        }

        private static void CreateWalkableRamp(Transform parent)
        {
            const float rise     = 3.0f;
            const float run      = 6.43f;
            const float width    = 5.0f;
            const float thick    = 0.3f;

            float slant = Mathf.Sqrt(rise * rise + run * run);
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ramp_Walkable";
            go.transform.SetParent(parent);
            go.transform.position   = new Vector3(8f, rise * 0.5f, 3f + run * 0.5f);
            go.transform.rotation   = Quaternion.Euler(-angle, 0f, 0f);
            go.transform.localScale = new Vector3(width, thick, slant);
            ApplyMaterial(go, _matRamp);

            CreateSignPost("Sign_WalkableRamp", new Vector3(8f, 4f, 3f),
                "WALKABLE\nRAMP ~25 deg", parent);
        }

        private static void CreateSteepSlope(Transform parent)
        {
            const float rise  = 3.0f;
            const float run   = 2.35f;
            const float width = 5.0f;
            const float thick = 0.3f;

            float slant = Mathf.Sqrt(rise * rise + run * run);
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Slope_Steep";
            go.transform.SetParent(parent);
            go.transform.position   = new Vector3(-8f, rise * 0.5f, 3f + run * 0.5f);
            go.transform.rotation   = Quaternion.Euler(-angle, 0f, 0f);
            go.transform.localScale = new Vector3(width, thick, slant);
            ApplyMaterial(go, _matRamp);

            CreateSignPost("Sign_SteepSlope", new Vector3(-8f, 4f, 3f),
                "STEEP SLOPE\n~52 deg (SLIDES)", parent);
        }

        private static void CreateJumpSection(Transform parent)
        {
            var root = new GameObject("JumpSection");
            root.transform.SetParent(parent);

            var ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledge.name = "Ledge";
            ledge.transform.SetParent(root.transform);
            ledge.transform.position   = new Vector3(0f, 0.5f, -4f);
            ledge.transform.localScale = new Vector3(6f, 1f, 4f);
            ApplyMaterial(ledge, _matPlatform);

            var near = GameObject.CreatePrimitive(PrimitiveType.Cube);
            near.name = "Platform_Jump";
            near.transform.SetParent(root.transform);
            near.transform.position   = new Vector3(0f, 0f, -10f);
            near.transform.localScale = new Vector3(5f, 0.5f, 4f);
            ApplyMaterial(near, _matJump);

            var far = GameObject.CreatePrimitive(PrimitiveType.Cube);
            far.name = "Platform_Dash";
            far.transform.SetParent(root.transform);
            far.transform.position   = new Vector3(0f, 2f, -16f);
            far.transform.localScale = new Vector3(5f, 0.5f, 4f);
            ApplyMaterial(far, _matJump);

            CreateSignPost("Sign_Jump",  new Vector3(0f, 2f,  -4f), "JUMP",           root.transform);
            CreateSignPost("Sign_Dash",  new Vector3(0f, 3f, -16f), "JUMP\n+ DASH",   root.transform);
        }

        private static void CreateMovementGym(Transform parent)
        {
            var root = new GameObject("MovementGym");
            root.transform.SetParent(parent);

            CreateSignPost("Sign_MovementGym", new Vector3(10.5f, 2.2f, -6.5f),
                "MOVEMENT GYM\nUNEVEN / CEILING\nMOVING PLATFORM", root.transform);

            CreateUnevenTerrain(root.transform);
            CreateLowCeiling(root.transform);
            CreateMovingPlatformLane(root.transform);
            CreateTooHighStep(root.transform);
        }

        private static void CreateUnevenTerrain(Transform parent)
        {
            var root = new GameObject("UnevenTerrain");
            root.transform.SetParent(parent);

            for (int i = 0; i < 9; i++)
            {
                float x = 7.6f + (i % 3) * 0.85f;
                float z = -5.4f + (i / 3) * 0.78f;
                float height = 0.06f + (i % 4) * 0.04f;

                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = $"Uneven_Block_{i + 1:00}";
                block.transform.SetParent(root.transform);
                block.transform.position = new Vector3(x, height * 0.5f, z);
                block.transform.localScale = new Vector3(0.72f, height, 0.68f);
                ApplyMaterial(block, _matGround);
            }
        }

        private static void CreateLowCeiling(Transform parent)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "LowCeiling_Floor";
            floor.transform.SetParent(parent);
            floor.transform.position = new Vector3(12.5f, 0.03f, -2.5f);
            floor.transform.localScale = new Vector3(3.2f, 0.06f, 2.4f);
            ApplyMaterial(floor, _matGround);

            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "LowCeiling";
            ceiling.transform.SetParent(parent);
            ceiling.transform.position = new Vector3(12.5f, 1.55f, -2.5f);
            ceiling.transform.localScale = new Vector3(3.2f, 0.16f, 2.4f);
            ApplyMaterial(ceiling, _matPlatform);

            CreateSignPost("Sign_LowCeiling", new Vector3(12.5f, 2.1f, -4.1f),
                "CROUCH / PRONE\nSTAND BLOCKED", parent);
        }

        private static void CreateMovingPlatformLane(Transform parent)
        {
            var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "MovingPlatform_Test";
            platform.transform.SetParent(parent);
            platform.transform.position = new Vector3(10.5f, 0.1f, 2.5f);
            platform.transform.localScale = new Vector3(2.5f, 0.2f, 2f);
            ApplyMaterial(platform, _matPlatform);

            var body = platform.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;

            platform.AddComponent<MovingPlatform>();

            var mover = platform.AddComponent<DemoMovingPlatformMover>();
            mover.LocalOffset = new Vector3(0f, 0f, 3f);
            mover.Duration = 2.5f;

            CreateSignPost("Sign_MovingPlatform", new Vector3(10.5f, 1.8f, 0.7f),
                "MOVING PLATFORM\nCARRY TEST", parent);
        }

        private static void CreateTooHighStep(Transform parent)
        {
            var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = "Step_TooHigh";
            step.transform.SetParent(parent);
            step.transform.position = new Vector3(13.8f, 0.35f, 2.6f);
            step.transform.localScale = new Vector3(1.4f, 0.7f, 1f);
            ApplyMaterial(step, _matStairs);

            CreateSignPost("Sign_TooHighStep", new Vector3(13.8f, 1.5f, 1.3f),
                "TOO HIGH\nSHOULD NOT STEP", parent);
        }

        private static void CreateWalls(Transform parent)
        {
            var root = new GameObject("BoundaryWalls");
            root.transform.SetParent(parent);

            CreateWall(root.transform, "Wall_North", new Vector3( 0f, 2f,  20f), new Vector3(30f, 4f, 0.5f));
            CreateWall(root.transform, "Wall_South", new Vector3( 0f, 2f, -10f), new Vector3(30f, 4f, 0.5f));
            CreateWall(root.transform, "Wall_East",  new Vector3( 16f, 2f,  5f), new Vector3(0.5f, 4f, 32f));
            CreateWall(root.transform, "Wall_West",  new Vector3(-16f, 2f,  5f), new Vector3(0.5f, 4f, 32f));
        }

        private static void CreateWall(Transform parent, string wallName, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = wallName;
            go.transform.SetParent(parent);
            go.transform.position   = pos;
            go.transform.localScale = scale;

            if (go.TryGetComponent<Renderer>(out var r))
                r.enabled = false;
        }

        private static void CreateSignPost(string goName, Vector3 pos, string text, Transform parent)
        {
            var sign = new GameObject(goName);
            sign.transform.SetParent(parent);
            sign.transform.position = pos;

            var textGO = new GameObject("Label");
            textGO.transform.SetParent(sign.transform);
            textGO.transform.localPosition = Vector3.zero;
            textGO.transform.localRotation = Quaternion.identity;

            var label = textGO.AddComponent<TextMesh>();
            label.text = text;
            label.font = ResolveDefaultFont();
            label.fontSize = 64;
            label.characterSize = 0.07f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
        }

        private static GameObject CreatePlayer()
        {
            // Built by the same factory as the shipped prefab, so the demo always demonstrates the
            // configuration users actually get.
            GameObject player = CoreCharacterFactory.CreateCharacter("Player");

            var motorSettings = AssetDatabase.LoadAssetAtPath<CharacterMotorSettings>(MotorSettingsPath);
            if (!motorSettings)
                throw new FileNotFoundException("Core demo motor settings asset is missing.", MotorSettingsPath);

            var controller = player.GetComponent<PlayerController>();
            var so = new SerializedObject(controller);
            so.FindProperty("<MotorSettings>k__BackingField").objectReferenceValue = motorSettings;
            so.FindProperty("<GroundLayerMask>k__BackingField").intValue = LayerMask.GetMask("Default");
            so.FindProperty("<StairsLayerMask>k__BackingField").intValue = LayerMask.GetMask("Default");
            so.ApplyModifiedPropertiesWithoutUndo();

            player.AddComponent<DemoHudToggle>();
            player.transform.position = new Vector3(0f, 0.05f, 0f);

            return player;
        }

        private static void ConfigureCamera(Transform playerTransform)
        {

            var cam = Camera.main;
            if (!cam)
            {
                var camGO = new GameObject("Main Camera");
                camGO.tag = "MainCamera";
                cam = camGO.AddComponent<Camera>();
                camGO.AddComponent<AudioListener>();
            }

            var follow = cam.gameObject.GetComponent<CameraFollow>()
                      ?? cam.gameObject.AddComponent<CameraFollow>();

            var so   = new SerializedObject(follow);
            var prop = so.FindProperty("target");
            if (prop != null)
            {
                prop.objectReferenceValue = playerTransform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            cam.transform.position = new Vector3(0f, 5f, -8f);
            cam.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
        }

        private static void CreateHUD()
        {

            var esSys = new GameObject("EventSystem");
            esSys.AddComponent<EventSystem>();
            if (!esSys.TryGetComponent<InputSystemUIInputModule>(out _))
                esSys.AddComponent<InputSystemUIInputModule>();

            var canvasGO = new GameObject("HUD_Canvas");
            var canvas   = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode       = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight  = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            var labelGO = new GameObject("StateLabel");
            labelGO.transform.SetParent(canvasGO.transform, false);

            var label = labelGO.AddComponent<Text>();
            label.text = "Runtime debug overlay is enabled by default";
            label.font = ResolveDefaultFont();
            label.fontSize = 28;
            label.color = Color.white;

            var rect = label.rectTransform;
            rect.anchorMin       = new Vector2(0f, 1f);
            rect.anchorMax       = new Vector2(0f, 1f);
            rect.pivot           = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(24f, -24f);
            rect.sizeDelta        = new Vector2(620f, 60f);

            var hintGO = new GameObject("ControlsHint");
            hintGO.transform.SetParent(canvasGO.transform, false);

            var hint = hintGO.AddComponent<Text>();
            hint.text = "WASD - Move    Shift - Sprint    Alt - Walk\n" +
                        "Space - Jump   E - Dash          Ctrl - Crouch\n" +
                        "Mouse - Camera";
            hint.font = ResolveDefaultFont();
            hint.fontSize = 18;
            hint.color = new Color(1f, 1f, 1f, 0.7f);

            var hintRect = hint.rectTransform;
            hintRect.anchorMin        = new Vector2(0f, 0f);
            hintRect.anchorMax        = new Vector2(0f, 0f);
            hintRect.pivot            = new Vector2(0f, 0f);
            hintRect.anchoredPosition = new Vector2(24f, 24f);
            hintRect.sizeDelta        = new Vector2(500f, 80f);
        }

        private static Font ResolveDefaultFont()
        {
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
