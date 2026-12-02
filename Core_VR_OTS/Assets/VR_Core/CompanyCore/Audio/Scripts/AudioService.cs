using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace CompanyCore.Audio
{
    [DisallowMultipleComponent]
    public sealed class AudioService : MonoBehaviour,
        ICoreService,
        IAudioService
    {
        [Header("Configuration")]
        [SerializeField]
        private AudioSettings settings;

        [SerializeField]
        private AudioMixer mixer;

        private List<AudioSource> audioSources;

        private Dictionary<AudioCategory, float> categoryVolumes;

        private Dictionary<AudioCategory, bool> categoryMuted;

        private Dictionary<int, List<Action>> audioCompletionListeners;

        private AudioSource currentMusicSource;

        private int nextSourceId = 0;

        private bool isInitialized;

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            audioSources = new List<AudioSource>();
            categoryVolumes = new Dictionary<AudioCategory, float>();
            categoryMuted = new Dictionary<AudioCategory, bool>();
            audioCompletionListeners = new Dictionary<int, List<Action>>();

            if (settings == null)
            {
                settings = Resources.Load<AudioSettings>("AudioSettings");

                if (settings == null)
                {
                    Debug.LogWarning(
                        "[AudioService] AudioSettings not found. Using defaults.");
                }
            }

            InitializeCategoryVolumes();

            isInitialized = true;

            Debug.Log("[AudioService] Initialized successfully.");
        }

        private void InitializeCategoryVolumes()
        {
            foreach (AudioCategory category in System.Enum.GetValues(typeof(AudioCategory)))
            {
                float defaultVolume = category switch
                {
                    AudioCategory.Master => settings?.MasterVolumeDefault ?? 1f,
                    AudioCategory.Music => settings?.MusicVolumeDefault ?? 0.8f,
                    AudioCategory.SoundEffects => settings?.SFXVolumeDefault ?? 0.8f,
                    AudioCategory.UI => settings?.UIVolumeDefault ?? 0.8f,
                    _ => 0.8f
                };

                categoryVolumes[category] = defaultVolume;
                categoryMuted[category] = false;
            }
        }

        public AudioPlaybackHandle PlayAudio(
            AudioClip clip,
            AudioCategory category = AudioCategory.SoundEffects,
            float volume = 1f,
            bool loop = false)
        {
            if (!isInitialized || clip == null)
            {
                Debug.LogError("[AudioService] Cannot play audio. Service not initialized or clip is null.");
                return new AudioPlaybackHandle(-1);
            }

            AudioSource source = GetOrCreateAudioSource();

            if (source == null)
            {
                Debug.LogError("[AudioService] Failed to get or create AudioSource.");
                return new AudioPlaybackHandle(-1);
            }

            source.clip = clip;
            source.volume = volume * GetCategoryVolume(category);
            source.loop = loop;
            source.Play();

            int sourceId = nextSourceId++;
            AudioPlaybackHandle handle = new AudioPlaybackHandle(sourceId);

            if (!loop && !audioCompletionListeners.ContainsKey(sourceId))
            {
                audioCompletionListeners[sourceId] = new List<Action>();
            }

            Debug.Log($"[AudioService] Playing audio: {clip.name} ({category})");

            return handle;
        }

        public void StopAudio(AudioPlaybackHandle handle)
        {
            if (!handle.IsValid)
                return;

            foreach (AudioSource source in audioSources)
            {
                if (source != null && source.isPlaying)
                {
                    source.Stop();
                    break;
                }
            }

            if (audioCompletionListeners.TryGetValue(handle.SourceId, out var listeners))
            {
                foreach (Action listener in listeners)
                {
                    try
                    {
                        listener?.Invoke();
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }
                }

                audioCompletionListeners.Remove(handle.SourceId);
            }
        }

        public void StopAllAudio()
        {
            foreach (AudioSource source in audioSources)
            {
                if (source != null && source.isPlaying)
                {
                    source.Stop();
                }
            }

            audioCompletionListeners.Clear();
        }

        public void PauseAudio(AudioPlaybackHandle handle)
        {
            if (!handle.IsValid)
                return;

            foreach (AudioSource source in audioSources)
            {
                if (source != null && source.isPlaying)
                {
                    source.Pause();
                    break;
                }
            }
        }

        public void ResumeAudio(AudioPlaybackHandle handle)
        {
            if (!handle.IsValid)
                return;

            foreach (AudioSource source in audioSources)
            {
                if (source != null && !source.isPlaying && source.clip != null)
                {
                    source.Play();
                    break;
                }
            }
        }

        public void SetCategoryVolume(AudioCategory category, float volume)
        {
            if (categoryVolumes.ContainsKey(category))
            {
                categoryVolumes[category] = Mathf.Clamp01(volume);

                ApplyVolumesToAllSources();

                Debug.Log($"[AudioService] Category {category} volume set to {volume}");
            }
        }

        public float GetCategoryVolume(AudioCategory category)
        {
            if (categoryVolumes.TryGetValue(category, out float volume))
            {
                return volume;
            }

            return 0.8f;
        }

        public void MuteCategory(AudioCategory category)
        {
            if (categoryMuted.ContainsKey(category))
            {
                categoryMuted[category] = true;
                ApplyVolumesToAllSources();
            }
        }

        public void UnmuteCategory(AudioCategory category)
        {
            if (categoryMuted.ContainsKey(category))
            {
                categoryMuted[category] = false;
                ApplyVolumesToAllSources();
            }
        }

        public bool IsCategoryMuted(AudioCategory category)
        {
            if (categoryMuted.TryGetValue(category, out bool muted))
            {
                return muted;
            }

            return false;
        }

        public void PlayOneShot(
            AudioClip clip,
            AudioCategory category = AudioCategory.SoundEffects,
            float volume = 1f)
        {
            if (!isInitialized || clip == null)
                return;

            AudioSource source = GetOrCreateAudioSource();

            if (source != null)
            {
                source.PlayOneShot(clip, volume * GetCategoryVolume(category));
                Debug.Log($"[AudioService] Playing one-shot: {clip.name}");
            }
        }

        public void PlayMusic(AudioClip clip, float volume = 1f, float crossfadeDuration = 0.5f)
        {
            if (!isInitialized || clip == null)
                return;

            if (currentMusicSource != null && currentMusicSource.isPlaying)
            {
                currentMusicSource.Stop();
            }

            currentMusicSource = GetOrCreateAudioSource();

            if (currentMusicSource != null)
            {
                currentMusicSource.clip = clip;
                currentMusicSource.volume = volume * GetCategoryVolume(AudioCategory.Music);
                currentMusicSource.loop = true;
                currentMusicSource.Play();

                Debug.Log($"[AudioService] Playing music: {clip.name}");
            }
        }

        public void StopMusic()
        {
            if (currentMusicSource != null && currentMusicSource.isPlaying)
            {
                currentMusicSource.Stop();
                currentMusicSource = null;
            }
        }

        public void RegisterAudioCompletedListener(
            AudioPlaybackHandle handle,
            Action onCompleted)
        {
            if (!handle.IsValid || onCompleted == null)
                return;

            if (!audioCompletionListeners.ContainsKey(handle.SourceId))
            {
                audioCompletionListeners[handle.SourceId] = new List<Action>();
            }

            audioCompletionListeners[handle.SourceId].Add(onCompleted);
        }

        public void UnregisterAudioCompletedListener(
            AudioPlaybackHandle handle,
            Action onCompleted)
        {
            if (!handle.IsValid || onCompleted == null)
                return;

            if (audioCompletionListeners.TryGetValue(handle.SourceId, out var listeners))
            {
                listeners.Remove(onCompleted);
            }
        }

        private AudioSource GetOrCreateAudioSource()
        {
            AudioSource availableSource = audioSources.Find(s => s != null && !s.isPlaying);

            if (availableSource != null)
                return availableSource;

            if (audioSources.Count >= (settings?.MaxSimultaneousSources ?? 32))
            {
                Debug.LogWarning("[AudioService] Maximum audio sources reached.");
                return audioSources[0];
            }

            GameObject sourceGo = new GameObject($"AudioSource_{audioSources.Count}");
            sourceGo.transform.SetParent(transform);

            AudioSource newSource = sourceGo.AddComponent<AudioSource>();

            if (mixer != null)
            {
                newSource.outputAudioMixerGroup = mixer.FindMatchingGroups("Master")[0];
            }

            audioSources.Add(newSource);

            return newSource;
        }

        private void ApplyVolumesToAllSources()
        {
            foreach (AudioSource source in audioSources)
            {
                if (source != null && source.clip != null)
                {
                    AudioCategory category = AudioCategory.SoundEffects;
                    float volume = GetCategoryVolume(category);

                    if (IsCategoryMuted(category))
                        volume = 0f;

                    source.volume = volume;
                }
            }
        }

        public void Shutdown()
        {
            if (!isInitialized)
                return;

            StopAllAudio();

            audioSources.Clear();
            categoryVolumes.Clear();
            categoryMuted.Clear();
            audioCompletionListeners.Clear();

            isInitialized = false;

            Debug.Log("[AudioService] Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
