namespace CompanyCore.XR
{
    public readonly struct XRDeviceStatus
    {
        public bool HeadsetAvailable { get; }

        public bool LeftControllerAvailable { get; }

        public bool RightControllerAvailable { get; }

        public string DeviceName { get; }

        public XRDeviceStatus(
            bool headsetAvailable = false,
            bool leftControllerAvailable = false,
            bool rightControllerAvailable = false,
            string deviceName = "Unknown")
        {
            HeadsetAvailable = headsetAvailable;
            LeftControllerAvailable = leftControllerAvailable;
            RightControllerAvailable = rightControllerAvailable;
            DeviceName = deviceName;
        }

        public override string ToString()
            => $"Headset: {HeadsetAvailable}, Left: {LeftControllerAvailable}, Right: {RightControllerAvailable}, Device: {DeviceName}";
    }
}
