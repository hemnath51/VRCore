#if UNITY_EDITOR
using System.IO;
using CompanyCore.Tests.Manual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace CompanyCore.Tests.EditorTools
{
    /// <summary>
    /// Builds VRInputTestScene.unity (Phase 07). Never touches existing production scenes.
    /// Safe to re-run: asks before overwriting an existing VRInputTestScene.
    /// Requires the XR Interaction Toolkit "Starter Assets" sample (imported under Assets/Samples).
    /// </summary>
    public static class VRInputTestSceneSetup
    {
        private const string SceneFolder = "Assets/VR_Core/CompanyCore/Input/Tests/Scenes";
        private const string ScenePath = SceneFolder + "/VRInputTestScene.unity";
        private const string SettingsPath =
            "Assets/VR_Core/CompanyCore/Input/Configuration/DefaultInputSettings.asset";

        private const string SamplesRoot = "Assets/Samples/XR Interaction Toolkit/3.2.1";
        // Starter Assets live wherever the user imported them (normally under Assets/Samples).
        // Resolved by name so the tool never depends on a hard-coded import location.
        private static string XROriginPrefab => FindAssetPath("XR Origin (XR Rig) t:Prefab", "XR Origin (XR Rig).prefab");
        private static string XRIActionsPath => FindAssetPath("XRI Default Input Actions t:InputActionAsset", "XRI Default Input Actions.inputactions");

        private static string FindAssetPath(string filter, string fileName)
        {
            foreach (string guid in AssetDatabase.FindAssets(filter))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(fileName))
                    return path;
            }

            return "Assets/Samples/XR Interaction Toolkit/3.2.1/Starter Assets/" + fileName;
        }

        // Duplicate Starter Assets imports create duplicate assembly definitions.
        private static bool HasDuplicateStarterAssets()
        {
            int runtimeCount = AssetDatabase.FindAssets("StarterAssets t:AssemblyDefinitionAsset").Length;
            return runtimeCount > 2; // StarterAssets + StarterAssets.Editor = 2 expected
        }
        private const string SimulatorPrefab = SamplesRoot + "/XR Device Simulator/XR Device Simulator.prefab";

        [MenuItem("CompanyCore/Testing/Setup VR Input Test Scene")]
        public static void CreateScene()
        {
            Build(confirmOverwrite: true);
        }

        // Same scene, requested menu name for the locomotion phase.
        [MenuItem("CompanyCore/Testing/Setup VR Locomotion Scene")]
        public static void CreateLocomotionScene()
        {
            Build(confirmOverwrite: true);
        }

        /// <summary>Non-interactive variant (used for automation).</summary>
        public static void CreateSceneOverwrite()
        {
            Build(confirmOverwrite: false);
        }

        private static void Build(bool confirmOverwrite)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[VRInputTestSceneSetup] Exit Play Mode first.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab) == null)
            {
                Debug.LogError("[VRInputTestSceneSetup] XRI Starter Assets sample not found at " + XROriginPrefab +
                               ". Import 'Starter Assets' from Package Manager > XR Interaction Toolkit > Samples.");
                return;
            }

            if (HasDuplicateStarterAssets())
            {
                Debug.LogError("[VRInputTestSceneSetup] More than one Starter Assets copy detected " +
                               "(duplicate assembly definitions). Remove the extra copy before continuing.");
                return;
            }

            if (File.Exists(ScenePath) && confirmOverwrite &&
                !EditorUtility.DisplayDialog("VR Input Test Scene",
                    "VRInputTestScene.unity already exists. Overwrite it?", "Overwrite", "Cancel"))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Directory.CreateDirectory(SceneFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Load after NewScene: switching scenes can unload previously loaded assets.
            var settings = InputTestSettingsFactory.GetOrCreate(InputPlatform.VR);
            var xriActions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(XRIActionsPath);

            if (settings == null)
            {
                Debug.LogError("[VRInputTestSceneSetup] InputSettings not found at " + SettingsPath);
                return;
            }

            // ---------------- CompanyCore ----------------
            var core = new GameObject("CompanyCore");
            var coreManager = core.AddComponent<CoreManager>();

            var inputSystem = new GameObject("InputSystem");
            inputSystem.transform.SetParent(core.transform, false);
            var inputManager = inputSystem.AddComponent<InputManager>();

            var desktopGo = new GameObject("DesktopProvider");
            desktopGo.transform.SetParent(inputSystem.transform, false);
            var desktopProvider = desktopGo.AddComponent<DesktopInputProvider>();

            var vrGo = new GameObject("VRProvider");
            vrGo.transform.SetParent(inputSystem.transform, false);
            var vrProvider = vrGo.AddComponent<VRInputProvider>();

            var coreSo = new SerializedObject(coreManager);
            coreSo.FindProperty("persistAcrossScenes").boolValue = false;
            SerializedProperty services = coreSo.FindProperty("services");
            services.arraySize = 1;
            services.GetArrayElementAtIndex(0).objectReferenceValue = inputManager;
            coreSo.ApplyModifiedPropertiesWithoutUndo();

            var inputSo = new SerializedObject(inputManager);
            inputSo.FindProperty("settings").objectReferenceValue = settings;
            inputSo.FindProperty("desktopProvider").objectReferenceValue = desktopProvider;
            inputSo.FindProperty("vrProvider").objectReferenceValue = vrProvider;
            inputSo.ApplyModifiedPropertiesWithoutUndo();

            // ---------------- Lighting ----------------
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // ---------------- Desktop player (reuses Phase 06 test components) ----------------
            var desktopPlayer = new GameObject("DesktopPlayer");
            desktopPlayer.transform.position = new Vector3(0f, 1f, -3f);
            desktopPlayer.AddComponent<InputMovementTest>();

            var desktopCamGo = new GameObject("DesktopCamera") { tag = "MainCamera" };
            desktopCamGo.transform.SetParent(desktopPlayer.transform, false);
            desktopCamGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            desktopCamGo.AddComponent<Camera>();
            desktopCamGo.AddComponent<AudioListener>();

            var look = desktopPlayer.AddComponent<InputLookTest>();
            var lookSo = new SerializedObject(look);
            lookSo.FindProperty("cameraTransform").objectReferenceValue = desktopCamGo.transform;
            lookSo.ApplyModifiedPropertiesWithoutUndo();

            // ---------------- VR player ----------------
            var vrPlayer = new GameObject("VRPlayer");
            var originPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab);
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(originPrefab, scene);
            origin.name = "XR Origin";
            origin.transform.SetParent(vrPlayer.transform, false);
            origin.transform.position = new Vector3(0f, 0f, -3f);

            var integration = new GameObject("CompanyCore VR Integration");
            integration.transform.SetParent(vrPlayer.transform, false);
            var adapter = integration.AddComponent<VRLocomotionAdapter>();
            WireAdapter(adapter, origin);
            ConfigureSingleLocomotion(origin);

            // Only one rig (camera + AudioListener + locomotion) is active at a time.
            vrPlayer.SetActive(false);

            // ---------------- XR managers ----------------
            var interactionManagerGo = new GameObject("XR Interaction Manager");
            interactionManagerGo.AddComponent<XRInteractionManager>();

            var actionManagerGo = new GameObject("XRI Input Action Manager");
            var actionManager = actionManagerGo.AddComponent<InputActionManager>();
            if (xriActions != null)
            {
                var amSo = new SerializedObject(actionManager);
                SerializedProperty list = amSo.FindProperty("m_ActionAssets");
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = xriActions;
                amSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<XRUIInputModule>();

            var simulator = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefab);
            if (simulator != null)
            {
                var sim = (GameObject)PrefabUtility.InstantiatePrefab(simulator, scene);
                sim.name = "XR Device Simulator (enable for headset-less testing)";
                sim.SetActive(false);
            }

            // ---------------- Environment ----------------
            BuildEnvironment();

            // ---------------- Interaction objects ----------------
            BuildInteractionObjects();

            // ---------------- World-space canvas ----------------
            BuildWorldSpaceCanvas();

            // ---------------- Input tests ----------------
            var tests = new GameObject("InputTests");

            var eventGo = new GameObject("InputEventTester");
            eventGo.transform.SetParent(tests.transform, false);
            var eventTest = eventGo.AddComponent<InputEventTest>();

            var vrTesterGo = new GameObject("VRInputTester");
            vrTesterGo.transform.SetParent(tests.transform, false);
            var vrTest = vrTesterGo.AddComponent<VRInputTest>();
            var vrTestSo = new SerializedObject(vrTest);
            vrTestSo.FindProperty("vrProvider").objectReferenceValue = vrProvider;
            vrTestSo.ApplyModifiedPropertiesWithoutUndo();

            var switchGo = new GameObject("PlatformSwitchTester");
            switchGo.transform.SetParent(tests.transform, false);
            var switchTest = switchGo.AddComponent<InputPlatformSwitchTest>();
            var switchSo = new SerializedObject(switchTest);
            switchSo.FindProperty("desktopRig").objectReferenceValue = desktopPlayer;
            switchSo.FindProperty("vrRig").objectReferenceValue = vrPlayer;
            switchSo.ApplyModifiedPropertiesWithoutUndo();

            var lifecycleGo = new GameObject("InputLifecycleTester");
            lifecycleGo.transform.SetParent(tests.transform, false);
            var lifecycle = lifecycleGo.AddComponent<InputLifecycleTest>();
            var lifecycleSo = new SerializedObject(lifecycle);
            lifecycleSo.FindProperty("eventTest").objectReferenceValue = eventTest;
            lifecycleSo.ApplyModifiedPropertiesWithoutUndo();

            // Dashboard (unified tabbed GUI for all test components)
            var dashboardGo = new GameObject("InputDebugDashboard");
            dashboardGo.transform.SetParent(tests.transform, false);
            var dashboard = dashboardGo.AddComponent<InputDebugDashboard>();
            var dashboardSo = new SerializedObject(dashboard);
            dashboardSo.FindProperty("disableComponentGUI").boolValue = true;
            dashboardSo.FindProperty("eventTest").objectReferenceValue = eventTest;
            dashboardSo.FindProperty("vrInputTest").objectReferenceValue = vrTest;
            dashboardSo.FindProperty("platformSwitchTest").objectReferenceValue = switchTest;
            dashboardSo.FindProperty("lifecycleTest").objectReferenceValue = lifecycle;
            dashboardSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log(saved
                ? $"[VRInputTestSceneSetup] Scene created: {ScenePath}"
                : "[VRInputTestSceneSetup] Failed to save scene.");
        }

        // Phase 07 locomotion test setup: exactly one move provider (continuous, head-relative),
        // exactly one turn provider (snap; smooth is available at runtime via the adapter),
        // and no competing grab-move / climb movement. Teleportation stays available.
        private static void ConfigureSingleLocomotion(GameObject origin)
        {
            var disabled = new System.Collections.Generic.List<string>();

            foreach (var p in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.GrabMoveProvider>(true))
                DisableProvider(p, disabled);
            foreach (var p in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.TwoHandedGrabMoveProvider>(true))
                DisableProvider(p, disabled);
            foreach (var p in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing.ClimbProvider>(true))
                DisableProvider(p, disabled);
            foreach (var p in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.ContinuousTurnProvider>(true))
                DisableProvider(p, disabled);

            // Head-relative movement for both hands (DynamicMoveProvider: 0 = HeadRelative).
            foreach (var move in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider>(true))
            {
                var so = new SerializedObject(move);
                SetEnumIfPresent(so, "m_LeftHandMovementDirection", 0);
                SetEnumIfPresent(so, "m_RightHandMovementDirection", 0);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Debug.Log("[VRInputTestSceneSetup] Locomotion providers disabled for single-implementation setup: " +
                      (disabled.Count == 0 ? "none" : string.Join(", ", disabled)));
        }

        private static void DisableProvider(Behaviour provider, System.Collections.Generic.List<string> log)
        {
            if (provider == null || !provider.enabled)
                return;

            provider.enabled = false;
            log.Add(provider.GetType().Name);
        }

        private static void SetEnumIfPresent(SerializedObject so, string property, int value)
        {
            SerializedProperty p = so.FindProperty(property);
            if (p != null)
                p.enumValueIndex = value;
        }

        // Finds the XRI providers inside the instantiated rig and assigns them to the adapter.
        private static void WireAdapter(VRLocomotionAdapter adapter, GameObject origin)
        {
            var so = new SerializedObject(adapter);

            Assign(so, "moveProvider", origin.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider>(true));
            Assign(so, "snapTurnProvider", origin.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider>(true));
            Assign(so, "smoothTurnProvider", origin.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.ContinuousTurnProvider>(true));
            Assign(so, "jumpProvider", origin.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump.JumpProvider>(true));

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(SerializedObject so, string field, Object value)
        {
            so.FindProperty(field).objectReferenceValue = value;
            if (value == null)
                Debug.LogWarning($"[VRInputTestSceneSetup] '{field}' not found in the XR Origin prefab; adapter field left empty.");
        }

        private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            return go;
        }

        private static void BuildEnvironment()
        {
            var env = new GameObject("Environment");

            Cube("Floor", env.transform, new Vector3(0f, -0.05f, 0f), new Vector3(30f, 0.1f, 30f));

            var walls = new GameObject("Walls");
            walls.transform.SetParent(env.transform, false);
            Cube("Wall_N", walls.transform, new Vector3(0f, 1.5f, 15f), new Vector3(30f, 3f, 0.3f));
            Cube("Wall_S", walls.transform, new Vector3(0f, 1.5f, -15f), new Vector3(30f, 3f, 0.3f));
            Cube("Wall_E", walls.transform, new Vector3(15f, 1.5f, 0f), new Vector3(0.3f, 3f, 30f));
            Cube("Wall_W", walls.transform, new Vector3(-15f, 1.5f, 0f), new Vector3(0.3f, 3f, 30f));

            var obstacles = new GameObject("Obstacles");
            obstacles.transform.SetParent(env.transform, false);
            Cube("Obstacle_Low", obstacles.transform, new Vector3(-3f, 0.25f, 2f), new Vector3(1.5f, 0.5f, 1.5f));
            Cube("Obstacle_Tall", obstacles.transform, new Vector3(3f, 1f, 3f), new Vector3(1f, 2f, 1f));
            Cube("Obstacle_Wall", obstacles.transform, new Vector3(0f, 1f, 6f), new Vector3(4f, 2f, 0.3f));

            var stairs = new GameObject("Stairs");
            stairs.transform.SetParent(env.transform, false);
            for (int i = 0; i < 5; i++)
            {
                float height = 0.15f * (i + 1);
                Cube($"Step_{i + 1}", stairs.transform,
                    new Vector3(6f, height * 0.5f, 1f + i * 0.4f),
                    new Vector3(2f, height, 0.4f));
            }
        }

        private static void BuildInteractionObjects()
        {
            var root = new GameObject("InteractionObjects");

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "GrabbableCube";
            cube.transform.SetParent(root.transform, false);
            cube.transform.position = new Vector3(-0.5f, 1.0f, -1.5f);
            cube.transform.localScale = Vector3.one * 0.2f;
            cube.AddComponent<Rigidbody>();
            cube.AddComponent<XRGrabInteractable>();

            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "GrabbableSphere";
            sphere.transform.SetParent(root.transform, false);
            sphere.transform.position = new Vector3(0.5f, 1.0f, -1.5f);
            sphere.transform.localScale = Vector3.one * 0.2f;
            sphere.AddComponent<Rigidbody>();
            sphere.AddComponent<XRGrabInteractable>();

            GameObject button = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            button.name = "InteractableButton";
            button.transform.SetParent(root.transform, false);
            button.transform.position = new Vector3(0f, 1.0f, -1.0f);
            button.transform.localScale = new Vector3(0.2f, 0.05f, 0.2f);
            button.AddComponent<XRSimpleInteractable>();
        }

        private static void BuildWorldSpaceCanvas()
        {
            var canvasGo = new GameObject("WorldSpaceCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 10f;
            canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();
            canvasGo.AddComponent<GraphicRaycaster>();

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(400f, 200f);
            rect.localScale = Vector3.one * 0.003f;
            rect.position = new Vector3(0f, 1.5f, 0.5f);

            var buttonGo = new GameObject("TestButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(canvasGo.transform, false);
            var btnRect = buttonGo.GetComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(300f, 100f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(buttonGo.transform, false);
            var label = labelGo.GetComponent<Text>();
            label.text = "XR UI Test";
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.black;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 36;
            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        }
    }
}
#endif
