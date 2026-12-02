using System;
using System.Collections.Generic;
using UnityEngine;

namespace CompanyCore.Logging
{
    [DisallowMultipleComponent]
    public sealed class LoggingService : MonoBehaviour,
        ICoreService,
        ICoreServicePriority,
        ILoggerService
    {
        [Header("Configuration")]
        [SerializeField]
        private LoggingSettings settings;

        [Header("Priority")]
        [SerializeField]
        private int initializationPriority = -200;

        private readonly List<ILogSink> sinks = new();

        private InMemoryLogSink inMemorySink;

        private bool isInitialized;

        public int InitializationPriority =>
            initializationPriority;

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            if (settings == null)
            {
                settings = Resources.Load<LoggingSettings>(
                    "LoggingSettings");

                if (settings == null)
                {
                    Debug.LogWarning(
                        "[LoggingService] LoggingSettings not found. Using defaults.");
                }
            }

            LogLevel minimumLevel = settings != null
                ? settings.MinimumLogLevel
                : LogLevel.Debug;

            UnityConsoleLogSink consoleSink = new UnityConsoleLogSink(
                minimumLevel);

            sinks.Add(consoleSink);

            inMemorySink = new InMemoryLogSink(
                settings?.MaxInMemoryLogs ?? 500,
                minimumLevel);

            sinks.Add(inMemorySink);

            if (settings != null && settings.EnableFileLogging)
            {
                try
                {
                    FileLogSink fileSink = new FileLogSink(
                        Application.persistentDataPath,
                        "companycore.log",
                        settings.MaxLogFileSizeBytes,
                        settings.MaxLogFiles,
                        minimumLevel);

                    sinks.Add(fileSink);

                    Debug.Log(
                        $"[LoggingService] File logging enabled: {Application.persistentDataPath}");
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }

            isInitialized = true;

            LogInfo("LoggingService", "Initialization", "Logging service initialized successfully.");
        }

        public void Log(
            LogLevel level,
            string module,
            string category,
            string message)
        {
            if (!isInitialized)
            {
                Debug.Log($"[{module}:{category}] {message}");
                return;
            }

            LogEntry entry = new LogEntry(
                level,
                module,
                category,
                message);

            foreach (ILogSink sink in sinks)
            {
                try
                {
                    sink.Write(entry);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        public void LogException(
            LogLevel level,
            string module,
            string category,
            string message,
            Exception exception)
        {
            if (!isInitialized)
            {
                Debug.LogError($"[{module}:{category}] {message}");
                Debug.LogException(exception);
                return;
            }

            LogEntry entry = new LogEntry(
                level,
                module,
                category,
                message,
                exception);

            foreach (ILogSink sink in sinks)
            {
                try
                {
                    sink.Write(entry);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        public void LogTrace(string module, string category, string message)
            => Log(LogLevel.Trace, module, category, message);

        public void LogDebug(string module, string category, string message)
            => Log(LogLevel.Debug, module, category, message);

        public void LogInfo(string module, string category, string message)
            => Log(LogLevel.Info, module, category, message);

        public void LogWarning(string module, string category, string message)
            => Log(LogLevel.Warning, module, category, message);

        public void LogError(string module, string category, string message)
            => Log(LogLevel.Error, module, category, message);

        public void LogCritical(string module, string category, string message)
            => Log(LogLevel.Critical, module, category, message);

        public List<LogEntry> GetInMemoryLogs()
        {
            if (inMemorySink == null)
                return new List<LogEntry>();

            return inMemorySink.GetLogs();
        }

        public void ClearLogs()
        {
            foreach (ILogSink sink in sinks)
            {
                try
                {
                    sink.Clear();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        public void Shutdown()
        {
            if (!isInitialized)
                return;

            foreach (ILogSink sink in sinks)
            {
                try
                {
                    sink.Shutdown();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }

            sinks.Clear();

            isInitialized = false;

            Debug.Log("[LoggingService] Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
