using UnityEngine;

namespace CompanyCore.Tests.Manual
{
    /// <summary>
    /// Manual test: WASD / gamepad movement.
    /// Reads InputManager.Move (via CoreManager) and moves this transform.
    /// A direction is marked "observed" the first time the matching Move value is seen.
    /// </summary>
    public sealed class InputMovementTest : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float axisThreshold = 0.5f;

        private InputManager input;

        private bool sawForward, sawBack, sawLeft, sawRight;
        private bool sawDiagonal;
        private bool sawGamepadLikeAnalog; // fractional magnitude => analog stick
        private Vector2 lastMove;

        [Header("Optional CharacterController (collision + gravity)")]
        [Tooltip("If present on this object it is used for movement. It is enabled only while the Desktop platform is active.")]
        [SerializeField] private CharacterController characterController;
        [SerializeField] private float gravityScale = 1f;

        private float verticalVelocity;

        public bool ServiceFound => input != null;

        public CharacterController Controller => characterController;

        private void Awake()
        {
            if (characterController == null)
                TryGetComponent(out characterController);
        }

        // The movement controller follows the active platform no matter who triggered the switch
        // (platform switch test, dashboard, code) and no matter whether this rig was deactivated meanwhile.
        private void OnEnable()
        {
            verticalVelocity = 0f;

            // Re-subscribe on EVERY enable: OnDisable unsubscribes, and the cached InputManager reference survives it.
            if (ResolveInput())
                SubscribeAndSync();
        }

        private void OnDisable()
        {
            if (input != null)
                input.OnPlatformChanged -= HandlePlatformChanged;
        }

        private bool ResolveInput()
        {
            if (input != null)
                return true;

            if (CoreManager.Instance == null ||
                !CoreManager.Instance.TryGetService(out input))
                return false;

            // Core became ready after OnEnable: subscribe and apply the initial platform state now.
            if (isActiveAndEnabled)
                SubscribeAndSync();

            return true;
        }

        private void SubscribeAndSync()
        {
            input.OnPlatformChanged -= HandlePlatformChanged; // guarantee a single subscription
            input.OnPlatformChanged += HandlePlatformChanged;
            SyncController();
        }

        private void HandlePlatformChanged(InputPlatform platform) => SyncController();

        private void SyncController()
        {
            if (characterController == null || input == null)
                return;

            bool desktop = input.CurrentPlatform == InputPlatform.Desktop;
            if (characterController.enabled != desktop)
                characterController.enabled = desktop;

            verticalVelocity = 0f; // no stale gravity/velocity carried across platform switches
        }

        /// <summary>Moves the player instantly (a CharacterController must be disabled while its transform is set).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = characterController != null && characterController.enabled;
            if (wasEnabled) characterController.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (wasEnabled) characterController.enabled = true;
            verticalVelocity = 0f;
        }

        private void Update() => Step(Time.deltaTime);

        /// <summary>One movement step (what Update does each frame); exposed so tests can verify real displacement.</summary>
        public void Step(float deltaTime)
        {
            if (!ResolveInput())
                return;

            Vector2 move = input.Move;
            lastMove = move;

            if (move.y > axisThreshold) sawForward = true;
            if (move.y < -axisThreshold) sawBack = true;
            if (move.x < -axisThreshold) sawLeft = true;
            if (move.x > axisThreshold) sawRight = true;

            if (Mathf.Abs(move.x) > axisThreshold &&
                Mathf.Abs(move.y) > axisThreshold)
            {
                sawDiagonal = true;
            }

            float mag = move.magnitude;
            if (mag > 0.05f && mag < 0.95f)
                sawGamepadLikeAnalog = true;

            if (characterController == null)
            {
                Vector3 delta = new Vector3(move.x, 0f, move.y) * (moveSpeed * deltaTime);
                transform.Translate(delta, Space.Self);
                return;
            }

            // CharacterController path: collision + gravity. A disabled controller (VR platform) never moves.
            if (!characterController.enabled)
                return;

            Vector3 planar = transform.TransformDirection(new Vector3(move.x, 0f, move.y));
            planar.y = 0f;
            if (planar.sqrMagnitude > 0.0001f)
                planar = planar.normalized * move.magnitude;

            if (characterController.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += Physics.gravity.y * gravityScale * deltaTime;

            characterController.Move((planar * moveSpeed + Vector3.up * verticalVelocity) * deltaTime);
        }

        private static string Status(bool ok) => ok ? "PASS" : "PENDING";

        /// <summary>Set false by InputDebugDashboard so the unified dashboard replaces this panel.</summary>

        public bool ShowLegacyGui { get; set; } = true;


        private void OnGUI()
        {
            if (!ShowLegacyGui) return;

            GUILayout.BeginArea(new Rect(10, 10, 380, 260), GUI.skin.box);
            GUILayout.Label("<b>Movement Test</b>");
            GUILayout.Label($"Core service (InputManager): {(ServiceFound ? "FOUND" : "NOT FOUND")}");
            GUILayout.Label($"Move: ({lastMove.x:F2}, {lastMove.y:F2})  |{lastMove.magnitude:F2}|");
            GUILayout.Label($"W (forward):  {Status(sawForward)}");
            GUILayout.Label($"S (back):     {Status(sawBack)}");
            GUILayout.Label($"A (left):     {Status(sawLeft)}");
            GUILayout.Label($"D (right):    {Status(sawRight)}");
            GUILayout.Label($"Diagonal (W+D etc.): {Status(sawDiagonal)}");
            GUILayout.Label($"Gamepad analog (left stick): {(sawGamepadLikeAnalog ? "PASS" : "PENDING / needs hardware")}");
            GUILayout.EndArea();
        }
    }
}
