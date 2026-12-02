#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CompanyCore.Tests.EditorTools
{
    /// <summary>
    /// Creates and applies the dedicated test InputSettings assets:
    ///   DesktopInputTestSettings (default platform Desktop)
    ///   VRInputTestSettings      (default platform VR)
    /// They reuse the Input Action assets referenced by the shared DefaultInputSettings,
    /// which is never modified. Safe to run repeatedly (existing assets are kept).
    /// </summary>
    public static class InputTestSettingsFactory
    {
        public const string Folder = "Assets/VR_Core/CompanyCore/Input/Tests/Configuration";
        public const string DesktopPath = Folder + "/DesktopInputTestSettings.asset";
        public const string VRPath = Folder + "/VRInputTestSettings.asset";

        private const string SharedSettingsPath =
            "Assets/VR_Core/CompanyCore/Input/Configuration/DefaultInputSettings.asset";

        private const string DesktopScene =
            "Assets/VR_Core/CompanyCore/Input/Tests/Scenes/InputTestScene.unity";
        private const string VRScene =
            "Assets/VR_Core/CompanyCore/Input/Tests/Scenes/VRInputTestScene.unity";

        public static InputSettings GetOrCreate(InputPlatform platform)
        {
            string path = platform == InputPlatform.VR ? VRPath : DesktopPath;

            var existing = AssetDatabase.LoadAssetAtPath<InputSettings>(path);
            if (existing != null)
                return existing;

            var shared = AssetDatabase.LoadAssetAtPath<InputSettings>(SharedSettingsPath);
            if (shared == null)
            {
                Debug.LogError("[InputTestSettingsFactory] Shared InputSettings not found at " + SharedSettingsPath);
                return null;
            }

            Directory.CreateDirectory(Folder);

            var asset = ScriptableObject.CreateInstance<InputSettings>();
            AssetDatabase.CreateAsset(asset, path);

            var so = new SerializedObject(asset);
            so.FindProperty("defaultPlatform").enumValueIndex = (int)platform;
            so.FindProperty("desktopInputActions").objectReferenceValue = shared.GetInputActions(InputPlatform.Desktop);
            so.FindProperty("vrInputActions").objectReferenceValue = shared.GetInputActions(InputPlatform.VR);
            so.FindProperty("enableInputOnInitialize").boolValue = true;
            so.FindProperty("allowRuntimePlatformSwitch").boolValue = true;
            so.FindProperty("enableDebugLogs").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            Debug.Log($"[InputTestSettingsFactory] Created {path}");
            return asset;
        }

        [MenuItem("CompanyCore/Testing/Create Input Test Settings")]
        public static void CreateBoth()
        {
            GetOrCreate(InputPlatform.Desktop);
            GetOrCreate(InputPlatform.VR);
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// Points each test scene's InputManager at its own test settings asset.
        /// Only the 'settings' reference is changed; every other reference is preserved.
        /// </summary>
        [MenuItem("CompanyCore/Testing/Apply Input Test Settings To Test Scenes")]
        public static void ApplyToTestScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[InputTestSettingsFactory] Exit Play Mode first.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            CreateBoth();

            Apply(DesktopScene, InputPlatform.Desktop);
            Apply(VRScene, InputPlatform.VR);
        }

        private static void Apply(string scenePath, InputPlatform platform)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[InputTestSettingsFactory] Scene not found, skipped: {scenePath}");
                return;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<InputManager>();

            if (manager == null)
            {
                Debug.LogWarning($"[InputTestSettingsFactory] No InputManager in {scenePath}");
                return;
            }

            // Load after OpenScene (scene switches can unload assets loaded earlier).
            InputSettings settings = GetOrCreate(platform);

            var so = new SerializedObject(manager);
            SerializedProperty property = so.FindProperty("settings");

            bool changed = false;

            if (property.objectReferenceValue != settings)
            {
                property.objectReferenceValue = settings;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
                Debug.Log($"[InputTestSettingsFactory] {scene.name}: InputManager.settings -> {settings.name}");
            }

            // The lifecycle suite supports both providers; make sure each test scene has one.
            if (Object.FindFirstObjectByType<CompanyCore.Tests.Manual.InputLifecycleTest>() == null)
            {
                var parent = GameObject.Find("InputTests");
                var go = new GameObject("InputLifecycleTester");
                if (parent != null)
                    go.transform.SetParent(parent.transform, false);
                go.AddComponent<CompanyCore.Tests.Manual.InputLifecycleTest>();
                changed = true;
                Debug.Log($"[InputTestSettingsFactory] {scene.name}: added InputLifecycleTester.");
            }

            if (!changed)
            {
                Debug.Log($"[InputTestSettingsFactory] {scene.name}: already configured.");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
#endif
