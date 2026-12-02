#if UNITY_EDITOR
using CompanyCore.Tests.Manual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CompanyCore.Tests.EditorTools
{
    /// <summary>
    /// Integrates InputDebugDashboard into existing test scenes.
    /// This modifies the actual scene files to add the dashboard and wire up all components.
    /// </summary>
    public static class IntegrateDashboardToScene
    {
        [MenuItem("CompanyCore/Testing/Integrate Dashboard to Current Scene")]
        public static void IntegrateToCurrent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[IntegrateDashboard] Exit Play Mode first.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            IntegrateIntoScene(scene.name);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[IntegrateDashboard] Scene '{scene.name}' updated with unified dashboard.");
        }

        [MenuItem("CompanyCore/Testing/Integrate Dashboard to Desktop Scene")]
        public static void IntegrateDesktop()
        {
            IntegrateScene("Assets/VR_Core/CompanyCore/Input/Tests/Scenes/InputTestScene.unity", "Desktop");
        }

        [MenuItem("CompanyCore/Testing/Integrate Dashboard to VR Scene")]
        public static void IntegrateVR()
        {
            IntegrateScene("Assets/VR_Core/CompanyCore/Input/Tests/Scenes/VRInputTestScene.unity", "VR");
        }

        private static void IntegrateScene(string scenePath, string sceneType)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[IntegrateDashboard] Exit Play Mode first.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            IntegrateIntoScene(sceneType);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[IntegrateDashboard] {sceneType} scene updated with unified dashboard.");
        }

        private static void IntegrateIntoScene(string sceneType)
        {
            // Find or create InputTests group
            var inputTests = GameObject.Find("InputTests");
            if (inputTests == null)
            {
                Debug.LogError("[IntegrateDashboard] InputTests group not found in scene");
                return;
            }

            // For VR scene: ensure InputEventTest exists
            if (sceneType == "VR")
            {
                var eventTesterTransform = inputTests.transform.Find("InputEventTester");
                if (eventTesterTransform == null)
                {
                    var eventGo = new GameObject("InputEventTester");
                    eventGo.transform.SetParent(inputTests.transform, false);
                    var eventTest = eventGo.AddComponent<InputEventTest>();
                    Debug.Log("[IntegrateDashboard] Added InputEventTest component to VR scene");

                    // Wire to lifecycle test
                    var lifecycleTester = inputTests.transform.Find("InputLifecycleTester");
                    if (lifecycleTester != null)
                    {
                        var lifecycle = lifecycleTester.GetComponent<InputLifecycleTest>();
                        if (lifecycle != null)
                        {
                            var so = new SerializedObject(lifecycle);
                            so.FindProperty("eventTest").objectReferenceValue = eventTest;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            Debug.Log("[IntegrateDashboard] Wired InputEventTest to InputLifecycleTest");
                        }
                    }
                }
            }

            // Find or create dashboard
            var dashboardTransform = inputTests.transform.Find("InputDebugDashboard");
            GameObject dashboardGo;

            if (dashboardTransform != null)
            {
                dashboardGo = dashboardTransform.gameObject;
                Debug.Log("[IntegrateDashboard] Dashboard already exists, updating references...");
            }
            else
            {
                dashboardGo = new GameObject("InputDebugDashboard");
                dashboardGo.transform.SetParent(inputTests.transform, false);
                dashboardGo.AddComponent<InputDebugDashboard>();
                Debug.Log("[IntegrateDashboard] Created InputDebugDashboard GameObject");
            }

            // Get or add dashboard component
            var dashboard = dashboardGo.GetComponent<InputDebugDashboard>();
            if (dashboard == null)
            {
                dashboard = dashboardGo.AddComponent<InputDebugDashboard>();
                Debug.Log("[IntegrateDashboard] Added InputDebugDashboard component");
            }

            // Configure dashboard
            var dashboardSo = new SerializedObject(dashboard);
            dashboardSo.FindProperty("disableComponentGUI").boolValue = true;

            // Wire test components
            var foundEventTest = inputTests.transform.Find("InputEventTester")?.GetComponent<InputEventTest>();
            var foundLifecycleTest = inputTests.transform.Find("InputLifecycleTester")?.GetComponent<InputLifecycleTest>();
            var foundVrInputTest = inputTests.transform.Find("VRInputTester")?.GetComponent<VRInputTest>();
            var foundPlatformSwitchTest = inputTests.transform.Find("PlatformSwitchTester")?.GetComponent<InputPlatformSwitchTest>();

            if (foundEventTest != null)
            {
                dashboardSo.FindProperty("eventTest").objectReferenceValue = foundEventTest;
                Debug.Log("[IntegrateDashboard] Wired eventTest");
            }
            if (foundLifecycleTest != null)
            {
                dashboardSo.FindProperty("lifecycleTest").objectReferenceValue = foundLifecycleTest;
                Debug.Log("[IntegrateDashboard] Wired lifecycleTest");
            }
            if (foundVrInputTest != null)
            {
                dashboardSo.FindProperty("vrInputTest").objectReferenceValue = foundVrInputTest;
                Debug.Log("[IntegrateDashboard] Wired vrInputTest");
            }
            if (foundPlatformSwitchTest != null)
            {
                dashboardSo.FindProperty("platformSwitchTest").objectReferenceValue = foundPlatformSwitchTest;
                Debug.Log("[IntegrateDashboard] Wired platformSwitchTest");
            }

            // Desktop scene specific
            if (sceneType == "Desktop")
            {
                var player = GameObject.Find("InputTestPlayer");
                if (player != null)
                {
                    var movementTest = player.GetComponent<InputMovementTest>();
                    var lookTest = player.GetComponent<InputLookTest>();
                    if (movementTest != null)
                    {
                        dashboardSo.FindProperty("movementTest").objectReferenceValue = movementTest;
                        Debug.Log("[IntegrateDashboard] Wired movementTest");
                    }
                    if (lookTest != null)
                    {
                        dashboardSo.FindProperty("lookTest").objectReferenceValue = lookTest;
                        Debug.Log("[IntegrateDashboard] Wired lookTest");
                    }
                }
            }

            dashboardSo.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[IntegrateDashboard] Dashboard fully configured for {sceneType} scene");
        }
    }
}
#endif
