using System;

namespace CompanyCore.XR
{
    public interface IXRService
    {
        bool IsXRAvailable { get; }

        bool IsXRActive { get; }

        XRDeviceStatus CurrentDeviceStatus { get; }

        void RegisterDeviceStatusChangedListener(Action<XRDeviceStatus> listener);

        void UnregisterDeviceStatusChangedListener(Action<XRDeviceStatus> listener);

        void Recenter();
    }
}
