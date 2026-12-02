using UnityEngine;

namespace CompanyCore.XR
{
    [CreateAssetMenu(
        fileName = "XRSettings",
        menuName = "CompanyCore/XR/XRSettings")]
    public class XRSettings : ScriptableObject
    {
        [Header("XR Configuration")]
        [SerializeField]
        private bool enableXR = true;

        [SerializeField]
        private bool enableHandTracking = false;

        [SerializeField]
        private bool enableEyeTracking = false;

        [Header("Device")]
        [SerializeField]
        private float recenteredPositionY = 0f;

        [Header("Performance")]
        [SerializeField]
        private int targetFrameRate = 90;

        public bool EnableXR => enableXR;

        public bool EnableHandTracking => enableHandTracking;

        public bool EnableEyeTracking => enableEyeTracking;

        public float RecenteredPositionY => recenteredPositionY;

        public int TargetFrameRate => targetFrameRate;
    }
}
