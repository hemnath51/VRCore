using UnityEngine;

namespace CompanyCore.Tests.Manual
{
    /// <summary>
    /// Manual test: mouse / right-stick camera rotation.
    /// Yaw and pitch are applied to the assigned camera transform.
    /// </summary>
    public sealed class InputLookTest : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float sensitivity = 0.1f;
        [SerializeField] private float pitchLimit = 85f;

        private InputManager input;
        private float yaw;
        private float pitch;

        private bool sawHorizontal, sawVertical;
        private Vector2 lastLook;

        private void Start()
        {
            Transform t = cameraTransform != null ? cameraTransform : transform;
            yaw = t.eulerAngles.y;
            pitch = t.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
        }

        private void Update()
        {
            if (input == null)
            {
                if (CoreManager.Instance == null ||
                    !CoreManager.Instance.TryGetService(out input))
                    return;
            }

            Vector2 look = input.Look;
            lastLook = look;

            if (Mathf.Abs(look.x) > 0.01f) sawHorizontal = true;
            if (Mathf.Abs(look.y) > 0.01f) sawVertical = true;

            yaw += look.x * sensitivity;
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, -pitchLimit, pitchLimit);

            Transform t = cameraTransform != null ? cameraTransform : transform;
            t.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        private static string Status(bool ok) => ok ? "PASS" : "PENDING";

        /// <summary>Set false by InputDebugDashboard so the unified dashboard replaces this panel.</summary>

        public bool ShowLegacyGui { get; set; } = true;


        private void OnGUI()
        {
            if (!ShowLegacyGui) return;

            GUILayout.BeginArea(new Rect(10, 280, 380, 130), GUI.skin.box);
            GUILayout.Label("<b>Look Test</b>");
            GUILayout.Label($"Look delta: ({lastLook.x:F2}, {lastLook.y:F2})");
            GUILayout.Label($"Horizontal rotation: {Status(sawHorizontal)}");
            GUILayout.Label($"Vertical rotation:   {Status(sawVertical)}");
            GUILayout.Label($"Yaw {yaw:F1}  Pitch {pitch:F1}");
            GUILayout.EndArea();
        }
    }
}
