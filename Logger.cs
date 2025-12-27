using System;
using System.IO;

namespace l3
{
   //сделан рефакторинг 1.0
    public class Logger
    {
        private readonly string _logFilePath;
        private readonly object _lockObject = new object();

        public Logger(string logFilePath)
        {
            if (string.IsNullOrWhiteSpace(logFilePath))
                throw new ArgumentException("Log file path must be specified", nameof(logFilePath));

            _logFilePath = logFilePath;
            EnsureLogDirectoryExists();
        }

        private void EnsureLogDirectoryExists()
        {
            var dir = Path.GetDirectoryName(_logFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

       
        public void WriteLog(string level, string message, DateTime? timestamp = null)
        {
            var time = timestamp ?? DateTime.Now;
            var logEntry = BuildLogEntry(level, message, time);

            lock (_lockObject)
            {
                
                File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);
            }
        }

        private string BuildLogEntry(string level, string message, DateTime timestamp)
        {
            if (message == null) message = string.Empty;
            return $"[{timestamp:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";
        }

        public void LogInfo(string message) =>
            WriteLog("INFO", message);

        public void LogWarning(string message) =>
            WriteLog("WARNING", message);

        public void LogError(string message, Exception ex = null)
        {
            var fullMessage = BuildErrorMessage(message, ex);
            WriteLog("ERROR", fullMessage);
        }

       
        private string BuildErrorMessage(string message, Exception ex)
        {
            if (ex == null)
                return message ?? string.Empty;

            return $"{message}: {ex.Message}{Environment.NewLine}{ex.StackTrace}";
        }

        public void LogDebug(string message) =>
            WriteLog("DEBUG", message);
    }
}
