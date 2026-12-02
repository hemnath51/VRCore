using UnityEngine;

namespace CompanyCore.Logging
{
    public sealed class UnityConsoleLogSink : ILogSink
    {
        private LogLevel minimumLogLevel;

        public UnityConsoleLogSink(LogLevel minimumLogLevel = LogLevel.Debug)
        {
            this.minimumLogLevel = minimumLogLevel;
        }

        public void Write(LogEntry entry)
        {
            if (entry.Level < minimumLogLevel)
                return;

            string message = entry.ToString();

            switch (entry.Level)
            {
                case LogLevel.Trace:
                case LogLevel.Debug:
                case LogLevel.Info:
                    Debug.Log(message);
                    break;

                case LogLevel.Warning:
                    Debug.LogWarning(message);
                    break;

                case LogLevel.Error:
                case LogLevel.Critical:
                    Debug.LogError(message);
                    break;
            }

            if (entry.Exception != null)
            {
                Debug.LogException(entry.Exception);
            }
        }

        public void Flush() { }

        public void Clear() { }

        public void Shutdown() { }
    }
}
