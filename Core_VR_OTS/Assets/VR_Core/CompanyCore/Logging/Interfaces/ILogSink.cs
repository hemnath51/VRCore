namespace CompanyCore.Logging
{
    public interface ILogSink
    {
        void Write(LogEntry entry);

        void Flush();

        void Clear();

        void Shutdown();
    }
}
