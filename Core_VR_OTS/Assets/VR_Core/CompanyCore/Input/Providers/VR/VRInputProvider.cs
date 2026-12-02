using System;
using UnityEngine;
using UnityEngine.XR;

namespace CompanyCore
{
    public sealed class VRInputProvider : InputProviderBase
    {
        [Header("VR Settings")]
        [SerializeField]
        private bool enableDebugLogs = true;

        private InputDevice leftController;
        private InputDevice rightController;
        private InputDevice headset;

        public bool HasLeftController =>
            leftController.isValid;

        public bool HasRightController =>
            rightController.isValid;

        public bool HasHeadset =>
            headset.isValid;

        // Availability aliases (API used by VRInputTest and other consumers).
        public bool IsHeadsetAvailable =>
            HasHeadset;

        public bool IsLeftControllerAvailable =>
            HasLeftController;

        public bool IsRightControllerAvailable =>
            HasRightController;

        /// <summary>
        /// Raised when headset or controller availability changes
        /// (device connected, disconnected or configuration changed).
        /// Not cleared on shutdown; subscribers remove their own handlers.
        /// </summary>
        public event Action OnDeviceStatusChanged;

        private bool callbacksRegistered;

        public bool IsLeftControllerTracked =>
            IsDeviceTracked(leftController);

        public bool IsRightControllerTracked =>
            IsDeviceTracked(rightController);

        public bool IsHeadsetTracked =>
            IsDeviceTracked(headset);

        protected override void OnProviderInitialized()
        {
            RefreshDevices();

            RegisterDeviceCallbacks();

            Log("VR Provider Initialized.");

            PrintDeviceStatus();
        }

        protected override void OnInputEnabled()
        {
            Log("VR Input Enabled.");
        }

        protected override void OnInputDisabled()
        {
            Log("VR Input Disabled.");
        }

        protected override void OnProviderShutdown()
        {
            UnregisterDeviceCallbacks();

            leftController = default;
            rightController = default;
            headset = default;

            Log("VR Provider Shutdown.");
        }

        private void RefreshDevices()
        {
            leftController =
                InputDevices.GetDeviceAtXRNode(
                    XRNode.LeftHand
                );

            rightController =
                InputDevices.GetDeviceAtXRNode(
                    XRNode.RightHand
                );

            headset =
                InputDevices.GetDeviceAtXRNode(
                    XRNode.Head
                );
        }

        // Registration is guarded so callbacks can never be added twice.

        private void RegisterDeviceCallbacks()
        {
            if (callbacksRegistered)
                return;

            InputDevices.deviceConnected +=
                OnDeviceConnected;

            InputDevices.deviceDisconnected +=
                OnDeviceDisconnected;

            InputDevices.deviceConfigChanged +=
                OnDeviceConfigChanged;

            callbacksRegistered = true;
        }

        private void UnregisterDeviceCallbacks()
        {
            if (!callbacksRegistered)
                return;

            InputDevices.deviceConnected -=
                OnDeviceConnected;

            InputDevices.deviceDisconnected -=
                OnDeviceDisconnected;

            InputDevices.deviceConfigChanged -=
                OnDeviceConfigChanged;

            callbacksRegistered = false;
        }

        // Refreshes cached devices and raises OnDeviceStatusChanged
        // only when availability actually changed.
        private void RefreshAndNotify()
        {
            bool hadHeadset = HasHeadset;
            bool hadLeft = HasLeftController;
            bool hadRight = HasRightController;

            RefreshDevices();

            if (hadHeadset != HasHeadset ||
                hadLeft != HasLeftController ||
                hadRight != HasRightController)
            {
                OnDeviceStatusChanged?.Invoke();
            }
        }

        private void OnDeviceConnected(
            InputDevice device)
        {
            RefreshAndNotify();

            Log($"Device Connected: {device.name}");
        }

        private void OnDeviceDisconnected(
            InputDevice device)
        {
            RefreshAndNotify();

            Log($"Device Disconnected: {device.name}");
        }

        private void OnDeviceConfigChanged(
            InputDevice device)
        {
            RefreshAndNotify();

            Log($"Device Config Changed: {device.name}");
        }

        private static bool IsDeviceTracked(
            InputDevice device)
        {
            return device.isValid &&
                   device.TryGetFeatureValue(
                       CommonUsages.isTracked,
                       out bool isTracked
                   ) &&
                   isTracked;
        }

        [ContextMenu("Print VR Device Status")]
        public void PrintDeviceStatus()
        {
            Debug.Log(
                $"[VRInputProvider]\n" +
                $"Headset: {HasHeadset}\n" +
                $"Left Controller: {HasLeftController}\n" +
                $"Right Controller: {HasRightController}\n" +
                $"Headset Tracked: {IsHeadsetTracked}\n" +
                $"Left Tracked: {IsLeftControllerTracked}\n" +
                $"Right Tracked: {IsRightControllerTracked}",
                this
            );
        }

        private void Log(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log(
                    $"[VRInputProvider] {message}",
                    this
                );
            }
        }
    }
}