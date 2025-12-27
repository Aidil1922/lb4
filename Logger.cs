using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace l3
{
    internal class Logger
    {
    }
}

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

        protected void WriteLog(string level, string message)
        {
            if (message == null) message = string.Empty;

            var logEntry =
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";

            lock (_lockObject)
            {
                File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);
            }
        }

        public void LogInfo(string message) =>
            WriteLog("INFO", message);

        public void LogWarning(string message) =>
            WriteLog("WARNING", message);

        public void LogError(string message, Exception ex = null)
        {
            string fullMessage;

            if (ex != null)
            {
                fullMessage =
                    $"{message}: {ex.Message}{Environment.NewLine}{ex.StackTrace}";
            }
            else
            {
                fullMessage = message;
            }

            WriteLog("ERROR", fullMessage);
        }

        public void LogDebug(string message) =>
            WriteLog("DEBUG", message);
    }

