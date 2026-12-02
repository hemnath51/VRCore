using UnityEngine;
using UnityEngine.InputSystem;

namespace CompanyCore.Tests.Manual
{
    /// <summary>
    /// Manual test: Interact (E), Jump (Space), Pause (Escape) events.
    ///
    /// Duplicate detection compares DELIVERED events (InputManager.OnInteract/OnJump/OnPause)
    /// against the number of times Input System actually PERFORMED the matching Gameplay action
    /// (InputSystem.onActionChange). One performed action must produce at most one delivered event,
    /// so delivered &gt; performed means a genuine duplicate callback.
    ///
    /// Separate presses that happen to occur in the same frame are legitimate: they raise both
    /// counters equally and are only reported as informational "same-frame events".
    /// Nothing is filtered or suppressed; this class only observes.
    /// </summary>
    public sealed class InputEventTest : MonoBehaviour
    {
        private const string GameplayMapName = "Gameplay";

        private InputManager input;
        private bool subscribed;
        private bool actionChangeSubscribed;

        // Delivered by InputManager
        private int interactCount, jumpCount, pauseCount;

        // Performed by Input System (ground truth)
        private int performedInteract, performedJump, performedPause;

        // Informational only: more than one delivered event in a single Unity frame
        private int lastFrameInteract = -1, lastFrameJump = -1, lastFramePause = -1;
        private int sameFrameEvents;

        public int InteractCount => interactCount;
        public int JumpCount => jumpCount;
        public int PauseCount => pauseCount;
        public bool IsSubscribed => subscribed;

        /// <summary>Events delivered beyond what Input System performed (genuine duplicate callbacks).</summary>
        public int GenuineDuplicates =>
            Mathf.Max(0, interactCount - performedInteract) +
            Mathf.Max(0, jumpCount - performedJump) +
            Mathf.Max(0, pauseCount - performedPause);

        /// <summary>Delivered events that shared a frame with a previous one (legitimate if separate presses).</summary>
        public int SameFrameEvents => sameFrameEvents;

        private void OnEnable()
        {
            SubscribeActionChange();
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            UnsubscribeActionChange();
        }

        private void Update()
        {
            if (!subscribed)
                TrySubscribe();
        }

        /// <summary>Re-subscribe (needed after InputManager shutdown clears events).</summary>
        public void Resubscribe()
        {
            Unsubscribe();
            TrySubscribe();
        }

        public void ResetCounters()
        {
            interactCount = jumpCount = pauseCount = 0;
            performedInteract = performedJump = performedPause = 0;
            lastFrameInteract = lastFrameJump = lastFramePause = -1;
            sameFrameEvents = 0;
        }

        // Ground truth: Input System action callbacks

        private void SubscribeActionChange()
        {
            if (actionChangeSubscribed)
                return;

            InputSystem.onActionChange += HandleActionChange;
            actionChangeSubscribed = true;
        }

        private void UnsubscribeActionChange()
        {
            if (!actionChangeSubscribed)
                return;

            InputSystem.onActionChange -= HandleActionChange;
            actionChangeSubscribed = false;
        }

        private void HandleActionChange(object obj, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed ||
                obj is not InputAction action ||
                action.actionMap == null ||
                action.actionMap.name != GameplayMapName)
            {
                return;
            }

            switch (action.name)
            {
                case "Interact": performedInteract++; break;
                case "Jump": performedJump++; break;
                case "Pause": performedPause++; break;
            }
        }

        // InputManager events

        private void TrySubscribe()
        {
            if (subscribed) return;
            if (CoreManager.Instance == null ||
                !CoreManager.Instance.TryGetService(out input))
                return;

            input.OnInteract += HandleInteract;
            input.OnJump += HandleJump;
            input.OnPause += HandlePause;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || input == null)
            {
                subscribed = false;
                return;
            }

            input.OnInteract -= HandleInteract;
            input.OnJump -= HandleJump;
            input.OnPause -= HandlePause;
            subscribed = false;
        }

        private void HandleInteract()
        {
            interactCount++;
            if (lastFrameInteract == Time.frameCount) sameFrameEvents++;
            lastFrameInteract = Time.frameCount;
            Debug.Log($"[InputEventTest] Interact #{interactCount}");
        }

        private void HandleJump()
        {
            jumpCount++;
            if (lastFrameJump == Time.frameCount) sameFrameEvents++;
            lastFrameJump = Time.frameCount;
            Debug.Log($"[InputEventTest] Jump #{jumpCount}");
        }

        private void HandlePause()
        {
            pauseCount++;
            if (lastFramePause == Time.frameCount) sameFrameEvents++;
            lastFramePause = Time.frameCount;
            Debug.Log($"[InputEventTest] Pause #{pauseCount}");
        }

        private static string Status(int count) => count > 0 ? "PASS" : "PENDING";

        /// <summary>Set false by InputDebugDashboard so the unified dashboard replaces this panel.</summary>

        public bool ShowLegacyGui { get; set; } = true;


        private void OnGUI()
        {
            if (!ShowLegacyGui) return;

            GUILayout.BeginArea(new Rect(Screen.width - 330, 10, 320, 215), GUI.skin.box);
            GUILayout.Label("<b>Event Test</b>");
            GUILayout.Label($"Subscribed: {subscribed}");
            GUILayout.Label($"Interact (E): {interactCount}  {Status(interactCount)}");
            GUILayout.Label($"Jump (Space): {jumpCount}  {Status(jumpCount)}");
            GUILayout.Label($"Pause (Esc):  {pauseCount}  {Status(pauseCount)}");
            GUILayout.Label($"Genuine duplicate callbacks: {GenuineDuplicates} " +
                            $"({(GenuineDuplicates == 0 ? "OK" : "FAIL")})");
            GUILayout.Label($"Same-frame events (info only): {sameFrameEvents}");
            if (GUILayout.Button("Reset counters")) ResetCounters();
            GUILayout.EndArea();
        }
    }
}
