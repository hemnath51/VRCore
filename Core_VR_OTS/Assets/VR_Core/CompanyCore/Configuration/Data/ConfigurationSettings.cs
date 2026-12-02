using UnityEngine;

namespace CompanyCore.Configuration
{
    [CreateAssetMenu(
        fileName = "ConfigurationSettings",
        menuName = "CompanyCore/Configuration/ConfigurationSettings")]
    public class ConfigurationSettings : ScriptableObject
    {
        [Header("Default Configuration")]
        [SerializeField]
        private CoreConfiguration defaultConfiguration;

        [Header("Storage")]
        [SerializeField]
        private bool savePersistentConfiguration = true;

        [SerializeField]
        private string configurationFileName = "config.json";

        [Header("Validation")]
        [SerializeField]
        private bool validateConfigurationOnLoad = true;

        public CoreConfiguration DefaultConfiguration =>
            defaultConfiguration;

        public bool SavePersistentConfiguration =>
            savePersistentConfiguration;

        public string ConfigurationFileName =>
            configurationFileName;

        public bool ValidateConfigurationOnLoad =>
            validateConfigurationOnLoad;
    }
}
