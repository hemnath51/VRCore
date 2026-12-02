using UnityEngine;

namespace CompanyCore.Configuration
{
    [CreateAssetMenu(
        fileName = "CoreConfiguration",
        menuName = "CompanyCore/Configuration/CoreConfiguration")]
    public class CoreConfiguration : ScriptableObject
    {
        [Header("Framework")]
        [SerializeField]
        private string frameworkVersion = "0.1.0";

        [SerializeField]
        private bool enableDetailedLogging = false;

        [SerializeField]
        private bool persistCoreBetweenScenes = true;

        [Header("Input")]
        [SerializeField]
        private float mouseSensitivity = 1.0f;

        [SerializeField]
        private float gamepadSensitivity = 1.0f;

        [Header("Audio")]
        [SerializeField]
        private float masterVolume = 1.0f;

        [SerializeField]
        private float musicVolume = 0.8f;

        [SerializeField]
        private float sfxVolume = 0.8f;

        [SerializeField]
        private float uiVolume = 0.8f;

        public string FrameworkVersion => frameworkVersion;

        public bool EnableDetailedLogging => enableDetailedLogging;

        public bool PersistCoreBetweenScenes => persistCoreBetweenScenes;

        public float MouseSensitivity => mouseSensitivity;

        public float GamepadSensitivity => gamepadSensitivity;

        public float MasterVolume => masterVolume;

        public float MusicVolume => musicVolume;

        public float SfxVolume => sfxVolume;

        public float UIVolume => uiVolume;
    }
}
