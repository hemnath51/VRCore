using UnityEngine;

namespace CompanyCore.Tests.Manual
{
    /// <summary>
    /// Unified Input Debug Dashboard: tabbed GUI consolidating all input test panels.
    /// Tabs: Desktop, VR, Lifecycle, Events
    ///
    /// All test components (InputMovementTest, InputLookTest, VRInputTest, etc.) continue
    /// to exist and function; this dashboard reads their public data and displays it
    /// in a unified tabbed interface. Individual component OnGUI is still active but can
    /// be disabled by setting disableComponentGUI = true.
    /// </summary>
    public sealed class InputDebugDashboard : MonoBehaviour
    {
        [SerializeField] private bool disableComponentGUI = true;
        [SerializeField] private InputMovementTest movementTest;
        [SerializeField] private InputLookTest lookTest;
        [SerializeField] private InputEventTest eventTest;
        [SerializeField] private VRInputTest vrInputTest;
        [SerializeField] private InputPlatformSwitchTest platformSwitchTest;
        [SerializeField] private InputLifecycleTest lifecycleTest;

        // Safety net: if a test scene was never integrated (or the integration was not saved),
        // create the dashboard at runtime so Play Mode shows the unified panel
        // instead of the overlapping legacy panels.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindFirstObjectByType<InputDebugDashboard>() != null) return;
            bool hasTests = FindFirstObjectByType<InputLifecycleTest>() != null ||
                            FindFirstObjectByType<InputMovementTest>() != null ||
                            FindFirstObjectByType<VRInputTest>() != null ||
                            FindFirstObjectByType<InputPlatformSwitchTest>() != null;
            if (!hasTests) return;

            // Lifecycle duplicate-detector tests need an InputEventTest; without one they report "Pending".
            if (FindFirstObjectByType<InputEventTest>() == null)
                new GameObject("InputEventTester (auto)").AddComponent<InputEventTest>();

            new GameObject("InputDebugDashboard (auto)").AddComponent<InputDebugDashboard>();
        }

        private void Awake() => ResolveReferences();

        private void ResolveReferences()
        {
            if (movementTest == null) movementTest = FindFirstObjectByType<InputMovementTest>();
            if (lookTest == null) lookTest = FindFirstObjectByType<InputLookTest>();
            if (eventTest == null) eventTest = FindFirstObjectByType<InputEventTest>();
            if (vrInputTest == null) vrInputTest = FindFirstObjectByType<VRInputTest>();
            if (platformSwitchTest == null) platformSwitchTest = FindFirstObjectByType<InputPlatformSwitchTest>();
            if (lifecycleTest == null) lifecycleTest = FindFirstObjectByType<InputLifecycleTest>();
        }

        private enum Tab { Desktop, VR, Lifecycle, Events }
        private Tab currentTab = Tab.Desktop;

        private const int TabWidth = 80;
        private const int PanelX = 10;
        private const int PanelY = 60;
        private const int PanelWidth = 900;
        private const int PanelHeight = 500;

        private void OnGUI()
        {
            DisableComponentGUIs();

            DrawTabBar();

            GUILayout.BeginArea(new Rect(PanelX, PanelY, PanelWidth, PanelHeight), GUI.skin.box);

            switch (currentTab)
            {
                case Tab.Desktop:
                    DrawDesktopTab();
                    break;
                case Tab.VR:
                    DrawVRTab();
                    break;
                case Tab.Lifecycle:
                    DrawLifecycleTab();
                    break;
                case Tab.Events:
                    DrawEventsTab();
                    break;
            }

            GUILayout.EndArea();
        }

        private void DrawTabBar()
        {
            GUILayout.BeginArea(new Rect(PanelX, 10, 500, 40));
            GUILayout.BeginHorizontal();

            foreach (Tab tab in System.Enum.GetValues(typeof(Tab)))
            {
                bool isActive = currentTab == tab;
                GUI.backgroundColor = isActive ? Color.green : Color.gray;

                if (GUILayout.Button(tab.ToString(), GUILayout.Width(TabWidth)))
                    currentTab = tab;

                GUI.backgroundColor = Color.white;
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawDesktopTab()
        {
            GUILayout.Label("<b>Desktop Input Test</b>", new GUIStyle(GUI.skin.label) { richText = true });

            if (movementTest != null)
            {
                GUILayout.Label("<b>Movement</b>", new GUIStyle(GUI.skin.label) { richText = true });
                GUILayout.Label($"  Service found: {movementTest.ServiceFound}");
                GUILayout.Label($"  W/S/A/D/Diagonal - check InputMovementTest component");
                GUILayout.Space(10);
            }

            if (lookTest != null)
            {
                GUILayout.Label("<b>Look (Camera Rotation)</b>", new GUIStyle(GUI.skin.label) { richText = true });
                GUILayout.Label($"  Horizontal / Vertical - check InputLookTest component");
                GUILayout.Space(10);
            }

            if (platformSwitchTest != null)
            {
                GUILayout.Label("<b>Platform Switching</b>", new GUIStyle(GUI.skin.label) { richText = true });
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Switch to Desktop")) platformSwitchTest.SwitchToDesktop();
                if (GUILayout.Button("Switch to VR")) platformSwitchTest.SwitchToVR();
                GUILayout.EndHorizontal();
                GUILayout.Label($"  Interact: {platformSwitchTest.InteractCount}  Jump: {platformSwitchTest.JumpCount}  Pause: {platformSwitchTest.PauseCount}");
            }
        }

        private void DrawVRTab()
        {
            GUILayout.Label("<b>VR Input Test</b>", new GUIStyle(GUI.skin.label) { richText = true });

            if (vrInputTest != null)
            {
                GUILayout.Label("VR device status and input tracking available via VRInputTest component");
                GUILayout.Space(10);
                if (GUILayout.Button("Enable Input")) { }  // VRInputTest has own buttons
                if (GUILayout.Button("Disable Input")) { }
                GUILayout.Space(10);
                GUILayout.Label("See VRInputTest panel for device availability, controller tracking, and movement/look values");
            }
            else
            {
                GUILayout.Label("VRInputTest component not found in scene");
            }
        }

        private void DrawLifecycleTab()
        {
            GUILayout.Label("<b>Input Lifecycle Test Suite</b>", new GUIStyle(GUI.skin.label) { richText = true });

            if (lifecycleTest != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Run All Tests", GUILayout.Height(30)))
                    lifecycleTest.RunAll();

                if (GUILayout.Button("Reset Test State"))
                    lifecycleTest.ResetTestState();
                GUILayout.EndHorizontal();

                GUILayout.Space(10);
                GUILayout.Label($"<color=green>Passed: {lifecycleTest.PassedCount}</color>   " +
                                $"<color=red>Failed: {lifecycleTest.FailedCount}</color>   " +
                                $"<color=yellow>Pending: {lifecycleTest.PendingCount}</color>",
                                new GUIStyle(GUI.skin.label) { richText = true });

                GUILayout.Space(10);
                var summary = lifecycleTest.GetSummary();
                GUILayout.Label(summary, GUI.skin.box);
            }
            else
            {
                GUILayout.Label("InputLifecycleTest component not found in scene");
            }
        }

        private void DrawEventsTab()
        {
            GUILayout.Label("<b>Event Detection Test</b>", new GUIStyle(GUI.skin.label) { richText = true });

            if (eventTest != null)
            {
                GUILayout.Label($"Subscribed: {eventTest.IsSubscribed}");
                GUILayout.Label($"Interact (E):  {eventTest.InteractCount}");
                GUILayout.Label($"Jump (Space):  {eventTest.JumpCount}");
                GUILayout.Label($"Pause (Esc):   {eventTest.PauseCount}");
                GUILayout.Space(10);
                GUILayout.Label($"Genuine duplicate callbacks: {eventTest.GenuineDuplicates} " +
                                $"({(eventTest.GenuineDuplicates == 0 ? "OK" : "FAIL")})");
                GUILayout.Label($"Same-frame events (info only): {eventTest.SameFrameEvents}");
                GUILayout.Space(10);

                if (GUILayout.Button("Reset Counters"))
                    eventTest.ResetCounters();
            }
            else
            {
                GUILayout.Label("InputEventTest component not found in scene");
            }
        }

        private void DisableComponentGUIs()
        {
            // Components stay enabled (they own event subscriptions and Update logic);
            // only their legacy OnGUI panels are hidden.
            bool show = !disableComponentGUI;
            if (movementTest != null) movementTest.ShowLegacyGui = show;
            if (lookTest != null) lookTest.ShowLegacyGui = show;
            if (eventTest != null) eventTest.ShowLegacyGui = show;
            if (vrInputTest != null) vrInputTest.ShowLegacyGui = show;
            if (platformSwitchTest != null) platformSwitchTest.ShowLegacyGui = show;
            if (lifecycleTest != null) lifecycleTest.ShowLegacyGui = show;
        }
    }
}
