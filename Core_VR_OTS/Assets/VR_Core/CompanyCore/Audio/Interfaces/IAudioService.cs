using System;
using UnityEngine;

namespace CompanyCore.Audio
{
    public interface IAudioService
    {
        AudioPlaybackHandle PlayAudio(
            AudioClip clip,
            AudioCategory category = AudioCategory.SoundEffects,
            float volume = 1f,
            bool loop = false);

        void StopAudio(AudioPlaybackHandle handle);

        void StopAllAudio();

        void PauseAudio(AudioPlaybackHandle handle);

        void ResumeAudio(AudioPlaybackHandle handle);

        void SetCategoryVolume(AudioCategory category, float volume);

        float GetCategoryVolume(AudioCategory category);

        void MuteCategory(AudioCategory category);

        void UnmuteCategory(AudioCategory category);

        bool IsCategoryMuted(AudioCategory category);

        void PlayOneShot(
            AudioClip clip,
            AudioCategory category = AudioCategory.SoundEffects,
            float volume = 1f);

        void PlayMusic(AudioClip clip, float volume = 1f, float crossfadeDuration = 0.5f);

        void StopMusic();

        void RegisterAudioCompletedListener(
            AudioPlaybackHandle handle,
            Action onCompleted);

        void UnregisterAudioCompletedListener(
            AudioPlaybackHandle handle,
            Action onCompleted);
    }
}
