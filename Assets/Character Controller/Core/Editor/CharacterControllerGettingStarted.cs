using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CharacterMovement.Editor
{
    // Auto-opens on first import so buyers always have a clear entry point,
    // then hands off to the Setup Wizard. Editor-only, self-contained.
    [InitializeOnLoad]
    internal static class CharacterControllerStartup
    {
        private const string AutoShowKey = "MotionCore.GettingStarted.AutoShow";

        static CharacterControllerStartup()
        {
            EditorApplication.delayCall += TryAutoShow;
        }

        private static void TryAutoShow()
        {
            if (!EditorPrefs.GetBool(AutoShowKey, true))
                return;

            // Show once per project (keyed by product GUID), not on every recompile.
            string shownKey = "MotionCore.GettingStarted.Shown." + PlayerSettings.productGUID;
            if (EditorPrefs.GetBool(shownKey, false))
                return;

            EditorPrefs.SetBool(shownKey, true);
            CharacterControllerGettingStarted.Open();
        }

        internal static bool AutoShow
        {
            get => EditorPrefs.GetBool(AutoShowKey, true);
            set => EditorPrefs.SetBool(AutoShowKey, value);
        }
    }

    public sealed class CharacterControllerGettingStarted : EditorWindow
    {
        private const string Root = "Assets/Character Controller";
        private const string CoreDemoScene = Root + "/Core/Scenes/DemoScene.unity";
        private const string FpsDemoScene = Root + "/FPSFirstPerson/Scenes/FPSDemoScene.unity";
        private const string PrintableManual = Root + "/Core/Documentation/Character Controller Manual (Printable).html";
        private const string Manual = Root + "/MANUAL.md";
        private const string DocumentationFolder = Root + "/Core/Documentation";

        private Vector2 _scroll;
        private GUIStyle _h1;
        private GUIStyle _step;
        private GUIStyle _body;

        [MenuItem("Tools/Character Controller/Getting Started", false, -100)]
        public static void Open()
        {
            CharacterControllerGettingStarted window = GetWindow<CharacterControllerGettingStarted>(true, "Character Controller");
            window.minSize = new Vector2(460f, 620f);
            window.Show();
        }

        private void BuildStyles()
        {
            if (_h1 != null)
                return;

            _h1 = new GUIStyle(EditorStyles.boldLabel) { fontSize = 17 };
            _step = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
            _body = new GUIStyle(EditorStyles.label) { wordWrap = true };
        }

        private void OnGUI()
        {
            BuildStyles();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Motion Core Character Controller", _h1);
            EditorGUILayout.LabelField("Welcome! Follow the three steps below to get a controller running in a couple of minutes.", _body);
            EditorGUILayout.Space(8f);

            DrawEnvironmentCheck();
            DrawStepTryDemo();
            DrawStepBuildYourOwn();
            DrawDocs();
            DrawFooter();

            EditorGUILayout.EndScrollView();
        }

        // ---- Step 0: Environment health check -------------------------------

        private void DrawEnvironmentCheck()
        {
            EditorGUILayout.LabelField("1.  Check your project is ready", _step);

#if ENABLE_INPUT_SYSTEM
            EditorGUILayout.HelpBox("Input System backend is active. Your project is ready.", MessageType.Info);
#else
            EditorGUILayout.HelpBox(
                "This package needs the Input System backend. Set Edit > Project Settings > Player > " +
                "Active Input Handling to \"Input System Package\" or \"Both\", then let Unity restart. " +
                "Until then the controller will not receive input.",
                MessageType.Error);
            if (GUILayout.Button("Open Player Settings"))
                SettingsService.OpenProjectSettings("Project/Player");
#endif

            EditorGUILayout.Space(10f);
        }

        // ---- Step 1: Try a ready-made demo ----------------------------------

        private void DrawStepTryDemo()
        {
            EditorGUILayout.LabelField("2.  Try a ready-made demo scene", _step);
            EditorGUILayout.LabelField("Open a demo and press Play. Move with WASD, jump with Space, press F1 to toggle the on-screen help.", _body);
            EditorGUILayout.Space(4f);

            using (new EditorGUI.DisabledScope(!SceneExists(CoreDemoScene)))
            {
                if (GUILayout.Button("Open Core Demo Scene", GUILayout.Height(30f)))
                    OpenScene(CoreDemoScene);
            }

            bool hasFps = SceneExists(FpsDemoScene);
            using (new EditorGUI.DisabledScope(!hasFps))
            {
                if (GUILayout.Button(hasFps ? "Open FPS Demo Scene" : "Open FPS Demo Scene (add-on not imported)", GUILayout.Height(30f)))
                    OpenScene(FpsDemoScene);
            }

            EditorGUILayout.Space(10f);
        }

        // ---- Step 2: Build your own controller ------------------------------

        private void DrawStepBuildYourOwn()
        {
            EditorGUILayout.LabelField("3.  Add a controller to your own scene", _step);
            EditorGUILayout.LabelField("The Setup Wizard creates a fully wired player (components, input, camera, presets) in one click. Run Validate afterwards to catch setup mistakes.", _body);
            EditorGUILayout.Space(4f);

            if (GUILayout.Button("Open Setup Wizard", GUILayout.Height(34f)))
                EditorApplication.ExecuteMenuItem("Tools/Character Controller/Setup Wizard");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Validate a Player"))
                    EditorApplication.ExecuteMenuItem("Tools/Character Controller/Validation Window");
            }

            EditorGUILayout.Space(10f);
        }

        // ---- Docs -----------------------------------------------------------

        private void DrawDocs()
        {
            EditorGUILayout.LabelField("Documentation", _step);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open Printable Manual (PDF-ready)"))
                    OpenExternal(PrintableManual, Manual);

                if (GUILayout.Button("Open Manual (text)"))
                    PingAsset(Manual);
            }

            if (GUILayout.Button("Show Documentation Folder"))
                PingAsset(DocumentationFolder);

            EditorGUILayout.Space(10f);
        }

        private void DrawFooter()
        {
            EditorGUILayout.Space(6f);
            using (new EditorGUILayout.HorizontalScope())
            {
                bool auto = EditorGUILayout.ToggleLeft("Show this window on project startup", CharacterControllerStartup.AutoShow);
                if (auto != CharacterControllerStartup.AutoShow)
                    CharacterControllerStartup.AutoShow = auto;
            }
            EditorGUILayout.LabelField("You can reopen this any time from Tools > Character Controller > Getting Started.", EditorStyles.miniLabel);
        }

        // ---- Helpers --------------------------------------------------------

        private static bool SceneExists(string assetPath)
        {
            return !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(assetPath));
        }

        private static void OpenScene(string assetPath)
        {
            if (!SceneExists(assetPath))
            {
                EditorUtility.DisplayDialog("Character Controller", "Demo scene not found:\n" + assetPath, "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(assetPath, OpenSceneMode.Single);
        }

        // Opens an external file (e.g. the printable HTML) in the OS default app,
        // falling back to pinging a second asset if the first is missing.
        private static void OpenExternal(string primaryAssetPath, string fallbackAssetPath)
        {
            string full = ToAbsolute(primaryAssetPath);
            if (File.Exists(full))
            {
                Application.OpenURL(new Uri(full).AbsoluteUri);
                return;
            }

            PingAsset(fallbackAssetPath);
        }

        private static void PingAsset(string assetPath)
        {
            UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (obj == null)
            {
                EditorUtility.DisplayDialog("Character Controller", "Not found:\n" + assetPath, "OK");
                return;
            }

            EditorGUIUtility.PingObject(obj);
            Selection.activeObject = obj;
        }

        private static string ToAbsolute(string assetPath)
        {
            // Application.dataPath ends with "/Assets"; asset paths start with "Assets/".
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        }
    }
}
