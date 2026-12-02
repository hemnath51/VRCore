#if UNITY_EDITOR
using System.IO;
using CompanyCore.Tests.Manual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CompanyCore.Tests.EditorTools
{
    /// <summary>
    /// Builds InputTestScene.unity for Phase 06 desktop input testing.
    /// Does not touch any existing scene or production script.
    /// </summary>
    public static class InputTestSceneSetup
    {
        private const string SceneFolder = "Assets/VR_Core/CompanyCore/Input/Tests/Scenes";
        private const string ScenePath = SceneFolder + "/InputTestScene.unity";
        private const string SettingsPath =
            "Assets/VR_Core/CompanyCore/Input/Configuration/DefaultInputSettings.asset";

        [MenuItem("CompanyCore/Testing/Setup Desktop Input Test Scene")]
        public static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[InputTestSceneSetup] Exit Play Mode first.");
                return;
            }

            InputSettings settings = AssetDatabase.LoadAssetAtPath<InputSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"[InputTestSceneSetup] InputSettings not found at {SettingsPath}");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Directory.CreateDirectory(SceneFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Reload after NewScene: switching scenes can unload previously loaded assets,
            // which would leave the Inspector reference null.
            settings = InputTestSettingsFactory.GetOrCreate(InputPlatform.Desktop);

            // ---- CompanyCore ----
            var core = new GameObject("CompanyCore");
            var coreManager = core.AddComponent<CoreManager>();

            var inputSystem = new GameObject("InputSystem");
            inputSystem.transform.SetParent(core.transform, false);
            var inputManager = inputSystem.AddComponent<InputManager>();

            var desktop = new GameObject("DesktopProvider");
            desktop.transform.SetParent(inputSystem.transform, false);
            var desktopProvider = desktop.AddComponent<DesktopInputProvider>();

            var coreSo = new SerializedObject(coreManager);
            coreSo.FindProperty("persistAcrossScenes").boolValue = false;
            SerializedProperty services = coreSo.FindProperty("services");
            services.arraySize = 1;
            services.GetArrayElementAtIndex(0).objectReferenceValue = inputManager;
            coreSo.ApplyModifiedPropertiesWithoutUndo();

            var inputSo = new SerializedObject(inputManager);
            inputSo.FindProperty("settings").objectReferenceValue = settings;
            inputSo.FindProperty("desktopProvider").objectReferenceValue = desktopProvider;
            // vrProvider intentionally left empty: used for the invalid-platform-switch test.
            inputSo.ApplyModifiedPropertiesWithoutUndo();

            // ---- Camera / light / plane ----
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
            cameraGo.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, -6f), Quaternion.identity);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "Plane";
            plane.transform.localScale = new Vector3(2f, 1f, 2f);

            // ---- InputTests ----
            var tests = new GameObject("InputTests");

            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "InputTestPlayer";
            Object.DestroyImmediate(player.GetComponent<Collider>());
            player.transform.SetParent(tests.transform, false);
            player.transform.position = new Vector3(0f, 1f, 0f);
            player.AddComponent<InputMovementTest>();
            var look = player.AddComponent<InputLookTest>();
            var lookSo = new SerializedObject(look);
            lookSo.FindProperty("cameraTransform").objectReferenceValue = cameraGo.transform;
            lookSo.ApplyModifiedPropertiesWithoutUndo();

            var eventGo = new GameObject("InputEventTester");
            eventGo.transform.SetParent(tests.transform, false);
            var eventTest = eventGo.AddComponent<InputEventTest>();

            var lifeGo = new GameObject("InputLifecycleTester");
            lifeGo.transform.SetParent(tests.transform, false);
            var life = lifeGo.AddComponent<InputLifecycleTest>();
            var lifeSo = new SerializedObject(life);
            lifeSo.FindProperty("eventTest").objectReferenceValue = eventTest;
            lifeSo.ApplyModifiedPropertiesWithoutUndo();

            // Dashboard (unified tabbed GUI for all test components)
            var dashboardGo = new GameObject("InputDebugDashboard");
            dashboardGo.transform.SetParent(tests.transform, false);
            var dashboard = dashboardGo.AddComponent<InputDebugDashboard>();
            var dashboardSo = new SerializedObject(dashboard);
            dashboardSo.FindProperty("disableComponentGUI").boolValue = true;
            dashboardSo.FindProperty("movementTest").objectReferenceValue = player.GetComponent<InputMovementTest>();
            dashboardSo.FindProperty("lookTest").objectReferenceValue = player.GetComponent<InputLookTest>();
            dashboardSo.FindProperty("eventTest").objectReferenceValue = eventTest;
            dashboardSo.FindProperty("lifecycleTest").objectReferenceValue = life;
            dashboardSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log(saved
                ? $"[InputTestSceneSetup] Scene created: {ScenePath}"
                : "[InputTestSceneSetup] Failed to save scene.");
        }
    }
}
#endif
