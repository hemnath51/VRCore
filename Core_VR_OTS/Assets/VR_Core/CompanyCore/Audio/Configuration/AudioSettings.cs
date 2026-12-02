using UnityEngine;

namespace CompanyCore.Audio
{
    [CreateAssetMenu(
        fileName = "AudioSettings",
        menuName = "CompanyCore/Audio/AudioSettings")]
    public class AudioSettings : ScriptableObject
    {
        [Header("Audio Source Pooling")]
        [SerializeField]
        private int maxSimultaneousSources = 32;

        [SerializeField]
        private int maxSFXSources = 16;

        [SerializeField]
        private int maxMusicSources = 2;

        [Header("Volume Defaults")]
        [SerializeField]
        private float masterVolumeDefault = 1f;

        [SerializeField]
        private float musicVolumeDefault = 0.8f;

        [SerializeField]
        private float sfxVolumeDefault = 0.8f;

        [SerializeField]
        private float uiVolumeDefault = 0.8f;

        [Header("Settings")]
        [SerializeField]
        private bool persistVolumeSettings = true;

        [SerializeField]
        private float musicCrossfadeDuration = 0.5f;

        public int MaxSimultaneousSources => maxSimultaneousSources;

        public int MaxSFXSources => maxSFXSources;

        public int MaxMusicSources => maxMusicSources;

        public float MasterVolumeDefault => masterVolumeDefault;

        public float MusicVolumeDefault => musicVolumeDefault;

        public float SFXVolumeDefault => sfxVolumeDefault;

        public float UIVolumeDefault => uiVolumeDefault;

        public bool PersistVolumeSettings => persistVolumeSettings;

        public float MusicCrossfadeDuration => musicCrossfadeDuration;
    }
}
