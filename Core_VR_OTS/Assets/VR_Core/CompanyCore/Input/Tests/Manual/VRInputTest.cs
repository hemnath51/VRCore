using UnityEngine;

namespace CompanyCore.Tests.Manual
{
    /// <summary>
    /// Manual VR input test. Reads gameplay values through InputManager (service locator)
    /// and device status from the scene's VRInputProvider.
    /// Console output is event-driven (never per frame). A status panel is drawn with OnGUI
    /// (visible in the Game view / Quest Link mirror).
    /// </summary>
    public sealed class VRInputTest : MonoBehaviour
    {
        [SerializeField] private VRInputProvider vrProvider;
        [SerializeField] private bool logEvents = true;

        private InputManager input;
        private bool subscribed;

        private int interactCount, jumpCount, pauseCount;
        private int statusChangeCount;
        private Vector2 maxMove, maxLook;
        private Vector2 lastMove, lastLook;

        private bool subscribedProvider;

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (!subscribed)
                TrySubscribe();

            if (input == null)
                return;

            lastMove = input.Move;
            lastLook = input.Look;

            if (lastMove.sqrMagnitude > maxMove.sqrMagnitude) maxMove = lastMove;
            if (lastLook.sqrMagnitude > maxLook.sqrMagnitude) maxLook = lastLook;
        }

        public void ResetCounters()
        {
            interactCount = jumpCount = pauseCount = statusChangeCount = 0;
            maxMove = maxLook = Vector2.zero;
        }

        private void TrySubscribe()
        {
            if (!subscribed && CoreManager.Instance != null &&
                CoreManager.Instance.TryGetService(out input))
            {
                input.OnInteract += HandleInteract;
                input.OnJump += HandleJump;
                input.OnPause += HandlePause;
                subscribed = true;
            }

            if (!subscribedProvider && vrProvider != null)
            {
                vrProvider.OnDeviceStatusChanged += HandleStatusChanged;
                subscribedProvider = true;
            }
        }

        private void Unsubscribe()
        {
            if (subscribed && input != null)
            {
                input.OnInteract -= HandleInteract;
                input.OnJump -= HandleJump;
                input.OnPause -= HandlePause;
            }

            if (subscribedProvider && vrProvider != null)
                vrProvider.OnDeviceStatusChanged -= HandleStatusChanged;

            subscribed = false;
            subscribedProvider = false;
        }

        private void HandleInteract() { interactCount++; Log($"Interact #{interactCount}"); }
        private void HandleJump() { jumpCount++; Log($"Jump #{jumpCount}"); }
        private void HandlePause() { pauseCount++; Log($"Pause #{pauseCount}"); }

        private void HandleStatusChanged()
        {
            statusChangeCount++;
            Log($"Device status changed (#{statusChangeCount}): " +
                $"HMD={vrProvider.IsHeadsetAvailable}/{vrProvider.IsHeadsetTracked} " +
                $"L={vrProvider.IsLeftControllerAvailable}/{vrProvider.IsLeftControllerTracked} " +
                $"R={vrProvider.IsRightControllerAvailable}/{vrProvider.IsRightControllerTracked}");
        }

        private void Log(string message)
        {
            if (logEvents)
                Debug.Log($"[VRInputTest] {message}", this);
        }

        private static string Flag(bool value) => value ? "yes" : "no";

        private static string Check(int count) => count > 0 ? "PASS" : "PENDING";

        /// <summary>Set false by InputDebugDashboard so the unified dashboard replaces this panel.</summary>

        public bool ShowLegacyGui { get; set; } = true;


        private void OnGUI()
        {
            if (!ShowLegacyGui) return;

            GUILayout.BeginArea(new Rect(10, 10, 430, 360), GUI.skin.box);
            GUILayout.Label("<b>VR Input Test</b>");

            if (input == null)
            {
                GUILayout.Label("InputManager: NOT FOUND (CoreManager service locator)");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"Platform: {input.CurrentPlatform}   Input enabled: {input.IsInputEnabled}");

            if (vrProvider != null)
            {
                GUILayout.Label($"Provider initialized: {vrProvider.IsInitialized}");
                GUILayout.Label($"Headset: available {Flag(vrProvider.IsHeadsetAvailable)}, tracked {Flag(vrProvider.IsHeadsetTracked)}");
                GUILayout.Label($"Left controller: available {Flag(vrProvider.IsLeftControllerAvailable)}, tracked {Flag(vrProvider.IsLeftControllerTracked)}");
                GUILayout.Label($"Right controller: available {Flag(vrProvider.IsRightControllerAvailable)}, tracked {Flag(vrProvider.IsRightControllerTracked)}");
                GUILayout.Label($"Device status changes seen: {statusChangeCount}");
            }
            else
            {
                GUILayout.Label("VRInputProvider reference missing.");
            }

            GUILayout.Label($"Move {lastMove.x:F2},{lastMove.y:F2} (max {maxMove.magnitude:F2})   {(maxMove.sqrMagnitude > 0 ? "PASS" : "PENDING")}");
            GUILayout.Label($"Look {lastLook.x:F2},{lastLook.y:F2} (max {maxLook.magnitude:F2})   {(maxLook.sqrMagnitude > 0 ? "PASS" : "PENDING")}");
            GUILayout.Label($"Interact {interactCount} {Check(interactCount)}   Jump {jumpCount} {Check(jumpCount)}   Pause {pauseCount} {Check(pauseCount)}");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Enable input")) input.EnableInput();
            if (GUILayout.Button("Disable input")) input.DisableInput();
            if (GUILayout.Button("Reset")) ResetCounters();
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }
    }
}
