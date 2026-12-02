namespace CompanyCore.Logging
{
    public interface ILoggerService
    {
        void Log(LogLevel level, string module, string category, string message);

        void LogException(LogLevel level, string module, string category, string message, System.Exception exception);

        void LogTrace(string module, string category, string message);

        void LogDebug(string module, string category, string message);

        void LogInfo(string module, string category, string message);

        void LogWarning(string module, string category, string message);

        void LogError(string module, string category, string message);

        void LogCritical(string module, string category, string message);
    }
}
