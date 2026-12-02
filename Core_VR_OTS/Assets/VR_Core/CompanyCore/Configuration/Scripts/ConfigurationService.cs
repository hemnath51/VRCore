using System;
using System.Collections.Generic;
using UnityEngine;

namespace CompanyCore.Configuration
{
    [DisallowMultipleComponent]
    public sealed class ConfigurationService : MonoBehaviour,
        ICoreService,
        ICoreServicePriority,
        IConfigurationService
    {
        [Header("Configuration")]
        [SerializeField]
        private ConfigurationSettings settings;

        [Header("Priority")]
        [SerializeField]
        private int initializationPriority = -190;

        private Dictionary<string, object> runtimeValues;

        private Dictionary<Type, Dictionary<string, Delegate>> changeListeners;

        private CoreConfiguration defaultConfig;

        private bool isInitialized;

        public int InitializationPriority =>
            initializationPriority;

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            runtimeValues = new Dictionary<string, object>();
            changeListeners = new Dictionary<Type, Dictionary<string, Delegate>>();

            if (settings == null)
            {
                settings = Resources.Load<ConfigurationSettings>(
                    "ConfigurationSettings");

                if (settings == null)
                {
                    Debug.LogWarning(
                        "[ConfigurationService] ConfigurationSettings not found. Using defaults.");
                }
            }

            defaultConfig = settings?.DefaultConfiguration;

            if (defaultConfig == null)
            {
                defaultConfig = ScriptableObject.CreateInstance<CoreConfiguration>();
                Debug.LogWarning(
                    "[ConfigurationService] Default CoreConfiguration not found. Created runtime instance.");
            }

            isInitialized = true;

            Debug.Log("[ConfigurationService] Initialized successfully.");
        }

        public T GetValue<T>(string key, T defaultValue = default)
        {
            if (!isInitialized || string.IsNullOrEmpty(key))
                return defaultValue;

            if (runtimeValues.TryGetValue(key, out object value))
            {
                if (value is T typedValue)
                    return typedValue;
            }

            return defaultValue;
        }

        public bool TryGetValue<T>(string key, out T value)
        {
            value = default;

            if (!isInitialized || string.IsNullOrEmpty(key))
                return false;

            if (runtimeValues.TryGetValue(key, out object storedValue))
            {
                if (storedValue is T typedValue)
                {
                    value = typedValue;
                    return true;
                }
            }

            return false;
        }

        public void SetValue<T>(string key, T value)
        {
            if (!isInitialized || string.IsNullOrEmpty(key))
                return;

            T oldValue = GetValue(key, value);

            runtimeValues[key] = value;

            NotifyChangeListeners(key, oldValue, value);

            Debug.Log($"[ConfigurationService] {key} changed to {value}");
        }

        public bool HasKey(string key)
        {
            if (!isInitialized || string.IsNullOrEmpty(key))
                return false;

            return runtimeValues.ContainsKey(key);
        }

        public void RemoveKey(string key)
        {
            if (!isInitialized || string.IsNullOrEmpty(key))
                return;

            if (runtimeValues.ContainsKey(key))
            {
                runtimeValues.Remove(key);
                Debug.Log($"[ConfigurationService] {key} removed.");
            }
        }

        public void ResetToDefaults()
        {
            runtimeValues.Clear();
            Debug.Log("[ConfigurationService] Reset to defaults.");
        }

        public void RegisterChangeListener<T>(
            string key,
            Action<T> onValueChanged)
        {
            if (!isInitialized || onValueChanged == null)
                return;

            Type valueType = typeof(T);

            if (!changeListeners.ContainsKey(valueType))
            {
                changeListeners[valueType] = new Dictionary<string, Delegate>();
            }

            if (!changeListeners[valueType].ContainsKey(key))
            {
                changeListeners[valueType][key] = onValueChanged;
            }
            else
            {
                changeListeners[valueType][key] = (Action<T>)changeListeners[valueType][key] + onValueChanged;
            }
        }

        public void UnregisterChangeListener<T>(
            string key,
            Action<T> onValueChanged)
        {
            if (!isInitialized || onValueChanged == null)
                return;

            Type valueType = typeof(T);

            if (changeListeners.TryGetValue(valueType, out var listeners))
            {
                if (listeners.TryGetValue(key, out var existingDelegate))
                {
                    if (existingDelegate is Action<T> castedDelegate)
                    {
                        Action<T> newDelegate = castedDelegate - onValueChanged;

                        if (newDelegate == null)
                        {
                            listeners.Remove(key);
                        }
                        else
                        {
                            listeners[key] = newDelegate;
                        }
                    }
                }
            }
        }

        private void NotifyChangeListeners<T>(string key, T oldValue, T newValue)
        {
            Type valueType = typeof(T);

            if (changeListeners.TryGetValue(valueType, out var listeners))
            {
                if (listeners.TryGetValue(key, out var delegateObj))
                {
                    if (delegateObj is Action<T> handler)
                    {
                        try
                        {
                            handler(newValue);
                        }
                        catch (Exception exception)
                        {
                            Debug.LogException(exception);
                        }
                    }
                }
            }
        }

        public void Shutdown()
        {
            if (!isInitialized)
                return;

            runtimeValues.Clear();
            changeListeners.Clear();

            isInitialized = false;

            Debug.Log("[ConfigurationService] Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
