using UnityEngine;

namespace CompanyCore.Logging
{
    [CreateAssetMenu(
        fileName = "LoggingSettings",
        menuName = "CompanyCore/Logging/LoggingSettings")]
    public class LoggingSettings : ScriptableObject
    {
        [Header("Log Filtering")]
        [SerializeField]
        private LogLevel minimumLogLevel = LogLevel.Debug;

        [Header("Storage")]
        [SerializeField]
        private int maxInMemoryLogs = 500;

        [SerializeField]
        private bool enableFileLogging = false;

        [SerializeField]
        private long maxLogFileSizeBytes = 10 * 1024 * 1024; // 10 MB

        [SerializeField]
        private int maxLogFiles = 5;

        [Header("Output")]
        [SerializeField]
        private bool enableUnityConsoleLogging = true;

        [SerializeField]
        private bool enableDebugLogs = false;

        public LogLevel MinimumLogLevel =>
            minimumLogLevel;

        public int MaxInMemoryLogs =>
            maxInMemoryLogs;

        public bool EnableFileLogging =>
            enableFileLogging;

        public long MaxLogFileSizeBytes =>
            maxLogFileSizeBytes;

        public int MaxLogFiles =>
            maxLogFiles;

        public bool EnableUnityConsoleLogging =>
            enableUnityConsoleLogging;

        public bool EnableDebugLogs =>
            enableDebugLogs;
    }
}
