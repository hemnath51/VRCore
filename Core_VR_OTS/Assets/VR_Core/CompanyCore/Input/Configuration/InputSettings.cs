using UnityEngine;
using UnityEngine.InputSystem;

namespace CompanyCore
{
    [CreateAssetMenu(
        fileName = "InputSettings",
        menuName = "CompanyCore/Input/Input Settings",
        order = 0)]
    public sealed class InputSettings : ScriptableObject
    {
        [Header("Platform Settings")]
        [SerializeField]
        private InputPlatform defaultPlatform =
            InputPlatform.Desktop;

        [Header("Input Actions")]
        [SerializeField]
        private InputActionAsset desktopInputActions;

        [SerializeField]
        private InputActionAsset vrInputActions;

        [Header("Startup Settings")]
        [SerializeField]
        private bool enableInputOnInitialize = true;

        [SerializeField]
        private bool allowRuntimePlatformSwitch = true;

        [Header("Debug Settings")]
        [SerializeField]
        private bool enableDebugLogs = false;

        // Public read-only properties

        public InputPlatform DefaultPlatform =>
            defaultPlatform;

        public bool EnableInputOnInitialize =>
            enableInputOnInitialize;

        public bool AllowRuntimePlatformSwitch =>
            allowRuntimePlatformSwitch;

        public bool EnableDebugLogs =>
            enableDebugLogs;

        public InputActionAsset GetInputActions(
            InputPlatform platform)
        {
            return platform switch
            {
                InputPlatform.Desktop =>
                    desktopInputActions,

                InputPlatform.VR =>
                    vrInputActions,

                _ => null
            };
        }

        public bool HasInputActions(
            InputPlatform platform)
        {
            return GetInputActions(platform) != null;
        }
    }
}