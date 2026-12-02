using System;

namespace CompanyCore.Configuration
{
    public interface IConfigurationService
    {
        T GetValue<T>(string key, T defaultValue = default);

        bool TryGetValue<T>(string key, out T value);

        void SetValue<T>(string key, T value);

        bool HasKey(string key);

        void RemoveKey(string key);

        void ResetToDefaults();

        void RegisterChangeListener<T>(
            string key,
            Action<T> onValueChanged);

        void UnregisterChangeListener<T>(
            string key,
            Action<T> onValueChanged);
    }
}
