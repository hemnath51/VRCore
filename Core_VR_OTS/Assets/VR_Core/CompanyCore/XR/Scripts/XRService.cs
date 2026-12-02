using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace CompanyCore.XR
{
    [DisallowMultipleComponent]
    public sealed class XRService : MonoBehaviour,
        ICoreService,
        IXRService
    {
        [Header("Configuration")]
        [SerializeField]
        private XRSettings settings;

        private XRDeviceStatus currentDeviceStatus;

        private List<Action<XRDeviceStatus>> deviceStatusListeners;

        private bool isInitialized;

        public bool IsXRAvailable
        {
            get
            {
                try
                {
                    var xrDisplaySubsystems = new System.Collections.Generic.List<XRDisplaySubsystem>();
                    SubsystemManager.GetSubsystems(xrDisplaySubsystems);
                    return xrDisplaySubsystems.Count > 0;
                }
                catch
                {
                    return false;
                }
            }
        }

        public bool IsXRActive =>
            isInitialized && IsXRAvailable;

        public XRDeviceStatus CurrentDeviceStatus =>
            currentDeviceStatus;

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            deviceStatusListeners = new List<Action<XRDeviceStatus>>();

            if (settings == null)
            {
                settings = Resources.Load<XRSettings>("XRSettings");

                if (settings == null)
                {
                    Debug.LogWarning(
                        "[XRService] XRSettings not found. Using defaults.");
                }
            }

            if (settings == null || !settings.EnableXR)
            {
                Debug.Log("[XRService] XR is disabled in settings.");
                isInitialized = true;
                return;
            }

            if (!IsXRAvailable)
            {
                Debug.LogWarning(
                    "[XRService] XR devices not available. This may be normal in editor.");
            }
            else
            {
                UpdateDeviceStatus();
                Debug.Log($"[XRService] XR initialized. {currentDeviceStatus}");
            }

            if (settings.TargetFrameRate > 0)
            {
                Application.targetFrameRate = settings.TargetFrameRate;
            }

            isInitialized = true;

            Debug.Log("[XRService] Initialized successfully.");
        }

        private void UpdateDeviceStatus()
        {
            InputDevice headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            InputDevice leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            InputDevice rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

            string deviceName = headset.name ?? "Unknown XR Device";

            currentDeviceStatus = new XRDeviceStatus(
                headset.isValid,
                leftController.isValid,
                rightController.isValid,
                deviceName);

            NotifyDeviceStatusChanged();
        }

        public void RegisterDeviceStatusChangedListener(Action<XRDeviceStatus> listener)
        {
            if (listener != null && !deviceStatusListeners.Contains(listener))
            {
                deviceStatusListeners.Add(listener);
            }
        }

        public void UnregisterDeviceStatusChangedListener(Action<XRDeviceStatus> listener)
        {
            if (listener != null)
            {
                deviceStatusListeners.Remove(listener);
            }
        }

        public void Recenter()
        {
            try
            {
                InputTracking.Recenter();
                Debug.Log("[XRService] Recentered XR tracking.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void NotifyDeviceStatusChanged()
        {
            foreach (Action<XRDeviceStatus> listener in deviceStatusListeners)
            {
                try
                {
                    listener?.Invoke(currentDeviceStatus);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        public void Shutdown()
        {
            if (!isInitialized)
                return;

            deviceStatusListeners.Clear();

            isInitialized = false;

            Debug.Log("[XRService] Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
