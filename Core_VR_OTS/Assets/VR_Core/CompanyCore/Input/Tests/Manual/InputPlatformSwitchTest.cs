using System.Collections.Generic;
using UnityEngine;

namespace CompanyCore.Tests.Manual
{
    /// <summary>
    /// Manual / ContextMenu tests for InputManager.SwitchPlatform between Desktop and VR.
    /// Uses only the InputManager public API obtained through the CoreManager service locator.
    /// Note: SwitchPlatform switches the INPUT PROVIDER only. It does not start or stop the OpenXR runtime.
    /// The optional rig references below are a TEST-ONLY convenience that activates one rig
    /// (camera + AudioListener + locomotion) at a time; it is not a production platform coordinator.
    /// </summary>
    public sealed class InputPlatformSwitchTest : MonoBehaviour
    {
        [Header("Test-only rig toggling (optional)")]
        [SerializeField] private GameObject desktopRig;
        [SerializeField] private GameObject vrRig;

        private InputManager input;
        private readonly List<string> log = new();
        private int platformChangedCount;
        private int interactCount, jumpCount, pauseCount;
        private Vector2 scroll;

        private bool Resolve()
        {
            if (input != null) return true;
            return CoreManager.Instance != null && CoreManager.Instance.TryGetService(out input);
        }

        private void OnEnable()
        {
            if (Resolve())
                Subscribe();
        }

        private bool initialRigsApplied;

        // Initial platform state: activate only the rig matching the platform InputManager started on
        // (retried each frame until Core is ready).
        private void Update()
        {
            if (initialRigsApplied || !Resolve())
                return;

            initialRigsApplied = true;
            ApplyRigs(input.CurrentPlatform);
        }

        private void OnDisable()
        {
            if (input != null)
                Unsubscribe();
        }

        private void Subscribe()
        {
            Unsubscribe(); // guarantee a single subscription
            input.OnInteract += OnInteract;
            input.OnJump += OnJump;
            input.OnPause += OnPause;
            input.OnPlatformChanged += OnPlatformChanged;
        }

        private void Unsubscribe()
        {
            input.OnInteract -= OnInteract;
            input.OnJump -= OnJump;
            input.OnPause -= OnPause;
            input.OnPlatformChanged -= OnPlatformChanged;
        }

        private void OnInteract() => interactCount++;
        private void OnJump() => jumpCount++;
        private void OnPause() => pauseCount++;
        private void OnPlatformChanged(InputPlatform p) => platformChangedCount++;

        public int InteractCount => interactCount;
        public int JumpCount => jumpCount;
        public int PauseCount => pauseCount;

        private void Add(string message)
        {
            log.Add(message);
            if (log.Count > 40) log.RemoveAt(0);
            Debug.Log($"[InputPlatformSwitchTest] {message}", this);
        }

        // Public test API (also bound to ContextMenu)

        [ContextMenu("Switch To Desktop")]
        public void SwitchToDesktop() => Switch(InputPlatform.Desktop);

        [ContextMenu("Switch To VR")]
        public void SwitchToVR() => Switch(InputPlatform.VR);

        private void Switch(InputPlatform platform)
        {
            if (!Resolve()) { Add("InputManager not found."); return; }
            Subscribe();
            bool ok = input.SwitchPlatform(platform);
            if (ok) ApplyRigs(platform);
            Add($"SwitchPlatform({platform}) -> {ok}; current={input.CurrentPlatform}, enabled={input.IsInputEnabled}");
        }

        private void ApplyRigs(InputPlatform platform)
        {
            if (desktopRig != null) desktopRig.SetActive(platform == InputPlatform.Desktop);
            if (vrRig != null) vrRig.SetActive(platform == InputPlatform.VR);
        }

        [ContextMenu("Enable Input")]
        public void EnableInput()
        {
            if (!Resolve()) return;
            input.EnableInput();
            Add($"EnableInput -> enabled={input.IsInputEnabled}");
        }

        [ContextMenu("Disable Input")]
        public void DisableInput()
        {
            if (!Resolve()) return;
            input.DisableInput();
            Add($"DisableInput -> enabled={input.IsInputEnabled}");
        }

        [ContextMenu("Print Platform")]
        public void PrintPlatform()
        {
            if (!Resolve()) { Add("InputManager not found."); return; }
            Add($"Current platform: {input.CurrentPlatform}");
        }

        [ContextMenu("Print Input State")]
        public void PrintState()
        {
            if (!Resolve()) { Add("InputManager not found."); return; }
            Add($"Initialized={input.IsInitialized} Enabled={input.IsInputEnabled} Platform={input.CurrentPlatform} " +
                $"Move={input.Move} Look={input.Look} " +
                $"Events I/J/P={interactCount}/{jumpCount}/{pauseCount} PlatformChanged={platformChangedCount}");
        }

        [ContextMenu("Test Repeated Switching")]
        public void TestRepeatedSwitching()
        {
            if (!Resolve()) { Add("InputManager not found."); return; }
            Subscribe();

            bool wasEnabled = input.IsInputEnabled;
            InputPlatform start = input.CurrentPlatform;
            bool allOk = true;
            int changedBefore = platformChangedCount;

            for (int i = 0; i < 10; i++)
            {
                InputPlatform target = i % 2 == 0 ? InputPlatform.VR : InputPlatform.Desktop;
                bool ok = input.SwitchPlatform(target);
                bool stateOk = ok && input.CurrentPlatform == target && input.IsInputEnabled == wasEnabled;
                allOk &= stateOk;
                if (!stateOk) Add($"Iteration {i}: switch to {target} failed or state changed.");
            }

            input.SwitchPlatform(start);
            int expectedChanges = platformChangedCount - changedBefore;
            Add($"Repeated switching x10: {(allOk ? "PASS" : "FAIL")}; OnPlatformChanged raised {expectedChanges} times; " +
                $"input enabled preserved={input.IsInputEnabled == wasEnabled}");
        }

        [ContextMenu("Test Switching Failure")]
        public void TestSwitchingFailure()
        {
            if (!Resolve()) { Add("InputManager not found."); return; }

            InputPlatform before = input.CurrentPlatform;
            bool enabledBefore = input.IsInputEnabled;
            int changedBefore = platformChangedCount;

            bool result = input.SwitchPlatform((InputPlatform)99); // an expected LogError is normal

            bool pass = !result &&
                        input.CurrentPlatform == before &&
                        input.IsInputEnabled == enabledBefore &&
                        input.IsInitialized &&
                        platformChangedCount == changedBefore;

            Add($"Failed switch recovery: {(pass ? "PASS" : "FAIL")} " +
                $"(result={result}, platform={input.CurrentPlatform}, enabled={input.IsInputEnabled})");
        }

        /// <summary>
        /// Duplicate prevention: after repeated switching, press the active platform's
        /// input once and confirm exactly one event arrives. Press the button, then press
        /// the Jump input (Space / right primary button) once, then click "Print Input State".
        /// </summary>
        [ContextMenu("Reset Event Counters")]
        public void ResetCounters()
        {
            interactCount = jumpCount = pauseCount = platformChangedCount = 0;
            Add("Counters reset. Press Jump once; expect JumpCount == 1.");
        }

        /// <summary>Set false by InputDebugDashboard so the unified dashboard replaces this panel.</summary>

        public bool ShowLegacyGui { get; set; } = true;


        private void OnGUI()
        {
            if (!ShowLegacyGui) return;

            GUILayout.BeginArea(new Rect(Screen.width - 450, 10, 440, 420), GUI.skin.box);
            GUILayout.Label("<b>Platform Switch Test</b>");
            GUILayout.Label(Resolve()
                ? $"Platform {input.CurrentPlatform} | enabled {input.IsInputEnabled} | I/J/P {interactCount}/{jumpCount}/{pauseCount}"
                : "InputManager not found.");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-> Desktop")) SwitchToDesktop();
            if (GUILayout.Button("-> VR")) SwitchToVR();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Enable")) EnableInput();
            if (GUILayout.Button("Disable")) DisableInput();
            if (GUILayout.Button("State")) PrintState();
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Repeated switching x10")) TestRepeatedSwitching();
            if (GUILayout.Button("Failed switch recovery")) TestSwitchingFailure();
            if (GUILayout.Button("Reset event counters")) ResetCounters();

            scroll = GUILayout.BeginScrollView(scroll);
            for (int i = 0; i < log.Count; i++) GUILayout.Label(log[i]);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
