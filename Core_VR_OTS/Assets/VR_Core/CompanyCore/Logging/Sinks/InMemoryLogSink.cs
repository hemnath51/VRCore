using System.Collections.Generic;

namespace CompanyCore.Logging
{
    public sealed class InMemoryLogSink : ILogSink
    {
        private readonly Queue<LogEntry> logs;

        private readonly int maxLogs;

        private LogLevel minimumLogLevel;

        public int LogCount => logs.Count;

        public InMemoryLogSink(
            int maxLogs = 500,
            LogLevel minimumLogLevel = LogLevel.Debug)
        {
            this.maxLogs = maxLogs > 0 ? maxLogs : 500;
            this.minimumLogLevel = minimumLogLevel;
            logs = new Queue<LogEntry>();
        }

        public void Write(LogEntry entry)
        {
            if (entry.Level < minimumLogLevel)
                return;

            logs.Enqueue(entry);

            while (logs.Count > maxLogs)
            {
                logs.Dequeue();
            }
        }

        public void Clear()
        {
            logs.Clear();
        }

        public List<LogEntry> GetLogs()
        {
            return new List<LogEntry>(logs);
        }

        public void Flush() { }

        public void Shutdown()
        {
            Clear();
        }
    }
}
