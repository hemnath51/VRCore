using System;
using UnityEngine;

namespace CompanyCore.Logging
{
    public readonly struct LogEntry
    {
        public LogLevel Level { get; }

        public string Module { get; }

        public string Category { get; }

        public string Message { get; }

        public Exception Exception { get; }

        public float Timestamp { get; }

        public int FrameNumber { get; }

        public LogEntry(
            LogLevel level,
            string module,
            string category,
            string message,
            Exception exception = null,
            float timestamp = 0f,
            int frameNumber = 0)
        {
            Level = level;
            Module = module;
            Category = category;
            Message = message;
            Exception = exception;
            Timestamp = timestamp > 0 ? timestamp : Time.realtimeSinceStartup;
            FrameNumber = frameNumber > 0 ? frameNumber : Time.frameCount;
        }

        public override string ToString()
        {
            string formatted = $"[{Timestamp:F2}] [{Level}] [{Module}:{Category}] {Message}";

            if (Exception != null)
                formatted += $"\n{Exception}";

            return formatted;
        }
    }
}
