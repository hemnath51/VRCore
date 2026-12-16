using System;
using System.IO;
using UnityEngine;

namespace CompanyCore.Logging
{
    public sealed class FileLogSink : ILogSink
    {
        private readonly string logDirectory;

        private readonly string logFileName;

        private readonly long maxFileSizeBytes;

        private readonly int maxFileCount;

        private LogLevel minimumLogLevel;

        private StreamWriter currentWriter;

        private string currentFilePath;

        public FileLogSink(
            string logDirectory,
            string logFileName = "application.log",
            long maxFileSizeBytes = 10 * 1024 * 1024,
            int maxFileCount = 5,
            LogLevel minimumLogLevel = LogLevel.Debug)
        {
            this.logDirectory = logDirectory;
            this.logFileName = logFileName;
            this.maxFileSizeBytes = maxFileSizeBytes;
            this.maxFileCount = maxFileCount;
            this.minimumLogLevel = minimumLogLevel;

            InitializeLogFile();
        }

        private void InitializeLogFile()
        {
            try
            {
                if (!Directory.Exists(logDirectory))
                {
                    Directory.CreateDirectory(logDirectory);
                }

                currentFilePath = Path.Combine(logDirectory, logFileName);

                currentWriter = new StreamWriter(
                    new FileStream(
                        currentFilePath,
                        FileMode.Append,
                        FileAccess.Write,
                        FileShare.Read),
                    System.Text.Encoding.UTF8)
                {
                    AutoFlush = true
                };
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        public void Write(LogEntry entry)
        {
            if (entry.Level < minimumLogLevel || currentWriter == null)
                return;

            try
            {
                string message = entry.ToString();
                currentWriter.WriteLine(message);

                if (entry.Exception != null)
                {
                    currentWriter.WriteLine(entry.Exception.ToString());
                }

                CheckAndRotateFileIfNeeded();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void CheckAndRotateFileIfNeeded()
        {
            try
            {
                FileInfo fileInfo = new FileInfo(currentFilePath);

                if (fileInfo.Length >= maxFileSizeBytes)
                {
                    RotateLogFiles();
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void RotateLogFiles()
        {
            try
            {
                currentWriter?.Flush();
                currentWriter?.Dispose();
                currentWriter = null;

                for (int i = maxFileCount - 1; i >= 1; i--)
                {
                    string oldFile = Path.Combine(
                        logDirectory,
                        $"{Path.GetFileNameWithoutExtension(logFileName)}.{i}{Path.GetExtension(logFileName)}");

                    string newFile = Path.Combine(
                        logDirectory,
                        $"{Path.GetFileNameWithoutExtension(logFileName)}.{i + 1}{Path.GetExtension(logFileName)}");

                    if (File.Exists(oldFile))
                    {
                        if (File.Exists(newFile))
                        {
                            File.Delete(newFile);
                        }

                        File.Move(oldFile, newFile);
                    }
                }

                string archivedFile = Path.Combine(
                    logDirectory,
                    $"{Path.GetFileNameWithoutExtension(logFileName)}.1{Path.GetExtension(logFileName)}");

                if (File.Exists(currentFilePath))
                {
                    if (File.Exists(archivedFile))
                    {
                        File.Delete(archivedFile);
                    }
                    File.Move(currentFilePath, archivedFile);   
                }

                InitializeLogFile();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        public void Flush()
        {
            try
            {
                currentWriter?.Flush();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        public void Clear()
        {
            try
            {
                currentWriter?.Flush();
                currentWriter?.Dispose();
                currentWriter = null;

                if (File.Exists(currentFilePath))
                {
                    File.Delete(currentFilePath);
                }

                InitializeLogFile();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        public void Shutdown()
        {
            try
            {
                currentWriter?.Flush();
                currentWriter?.Dispose();
                currentWriter = null;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
