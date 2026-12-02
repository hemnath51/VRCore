using UnityEngine;
using UnityEngine.InputSystem;

namespace CompanyCore
{
    public sealed class DesktopInputProvider :
        InputProviderBase
    {
        [Header("Desktop Settings")]
        [SerializeField]
        private bool enableDebugLogs = false;

        public bool HasKeyboard =>
            Keyboard.current != null;

        public bool HasMouse =>
            Mouse.current != null;

        public bool HasGamepad =>
            Gamepad.current != null;

        protected override void OnProviderInitialized()
        {
            // Allow all configured desktop devices.
            // No exclusive control scheme filtering yet.

            Actions.bindingMask = null;

            Log("Desktop provider initialized.");

            Log($"Keyboard available: {HasKeyboard}");
            Log($"Mouse available: {HasMouse}");
            Log($"Gamepad available: {HasGamepad}");
        }

        protected override void OnInputEnabled()
        {
            Log("Desktop input enabled.");
        }

        protected override void OnInputDisabled()
        {
            Log("Desktop input disabled.");
        }

        protected override void OnProviderShutdown()
        {
            Log("Desktop provider shutdown.");
        }

        private void Log(string message)
        {
            if (!enableDebugLogs)
                return;

            Debug.Log(
                $"[DesktopInputProvider] {message}",
                this
            );
        }
    }
}