using System;
using System.IO;
using System.Text;

namespace ShakeCursor
{
    public static class AppLogger
    {
        private const int MaxLogBytes = 50 * 1024;
        private static readonly object SyncLock = new object();
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private static string _logPath;

        public static string LogPath
        {
            get { return _logPath; }
        }

        public static void Initialize(string logPath)
        {
            lock (SyncLock)
            {
                _logPath = logPath;
            }
        }

        public static void LogInfo(string message)
        {
            WriteEntry("INFO", message);
        }

        public static void LogError(string context, Exception ex)
        {
            string details = ex != null ? (ex.GetType().Name + ": " + ex.Message) : "Unknown error";
            WriteEntry("ERROR", context + " — " + details);
        }

        private static void WriteEntry(string level, string message)
        {
            string path;
            lock (SyncLock)
            {
                path = _logPath;
                if (string.IsNullOrEmpty(path))
                {
                    return;
                }

                try
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    RotateIfNeeded(path);

                    string line = string.Format(
                        "[{0:yyyy-MM-dd HH:mm:ss}] [{1}] {2}{3}",
                        DateTime.Now,
                        level,
                        message ?? string.Empty,
                        Environment.NewLine);

                    using (FileStream fs = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                    {
                        byte[] bytes = Utf8NoBom.GetBytes(line);
                        fs.Write(bytes, 0, bytes.Length);
                    }
                }
                catch
                {
                    // Logging must never crash the utility
                }
            }
        }

        private static void RotateIfNeeded(string path)
        {
            if (!File.Exists(path))
            {
                return;
            }

            FileInfo info = new FileInfo(path);
            if (info.Length < MaxLogBytes)
            {
                return;
            }

            string backupPath = path + ".old";
            if (File.Exists(backupPath))
            {
                File.Delete(backupPath);
            }

            File.Move(path, backupPath);
        }
    }
}
