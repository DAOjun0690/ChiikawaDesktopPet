// src/ChiikawaDesktopPet.Wpf/CrashLogger.cs
using System;
using System.IO;
using System.Text;

namespace ChiikawaDesktopPet.Wpf;

public static class CrashLogger
{
    public const long MaxLogFileBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly object LogLock = new();

    internal static void RotateIfNeeded(string logFile, long maxBytes = MaxLogFileBytes)
    {
        try
        {
            if (File.Exists(logFile) && new FileInfo(logFile).Length >= maxBytes)
            {
                string archivePath = logFile + ".old";
                File.Move(logFile, archivePath, overwrite: true);
            }
        }
        catch
        {
            // Never allow log rotation failure to throw
        }
    }

    public static string GetLogFilePath()
    {
        try
        {
            string appDir = AppContext.BaseDirectory;
            string primaryPath = Path.Combine(appDir, "crash.log");

            // Test if primary path directory is writable
            using (var fs = new FileStream(primaryPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite))
            {
                // Write access confirmed
            }
            return primaryPath;
        }
        catch
        {
            // Fallback to %LOCALAPPDATA%\ChiikawaDesktopPet\crash.log
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appFolder = Path.Combine(localAppData, "ChiikawaDesktopPet");
            if (!Directory.Exists(appFolder))
            {
                Directory.CreateDirectory(appFolder);
            }
            return Path.Combine(appFolder, "crash.log");
        }
    }

    public static void Log(Exception ex, string context = "")
    {
        try
        {
            lock (LogLock)
            {
                string logFile = GetLogFilePath();
                RotateIfNeeded(logFile);
                var sb = new StringBuilder();
                sb.AppendLine("==================================================");
                sb.AppendLine($"[Timestamp] {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
                if (!string.IsNullOrEmpty(context))
                {
                    sb.AppendLine($"[Context] {context}");
                }
                sb.AppendLine($"[Exception Type] {ex.GetType().FullName}");
                sb.AppendLine($"[Message] {ex.Message}");
                sb.AppendLine($"[Source] {ex.Source}");
                sb.AppendLine("[Stack Trace]");
                sb.AppendLine(ex.StackTrace);

                var inner = ex.InnerException;
                while (inner != null)
                {
                    sb.AppendLine("--- Inner Exception ---");
                    sb.AppendLine($"[Exception Type] {inner.GetType().FullName}");
                    sb.AppendLine($"[Message] {inner.Message}");
                    sb.AppendLine(inner.StackTrace);
                    inner = inner.InnerException;
                }
                sb.AppendLine();

                File.AppendAllText(logFile, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Never allow crash logger itself to throw secondary exception
        }
    }

    public static void Info(string message, string context = "") => WriteLine("INFO", message, context);

    public static void Warn(string message, string context = "") => WriteLine("WARN", message, context);

    private static void WriteLine(string level, string message, string context)
    {
        try
        {
            lock (LogLock)
            {
                string logFile = GetLogFilePath();
                RotateIfNeeded(logFile);
                string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {(string.IsNullOrEmpty(context) ? "" : $"[{context}] ")}{message}{Environment.NewLine}";
                File.AppendAllText(logFile, line, Encoding.UTF8);
            }
        }
        catch
        {
            // Never allow crash logger itself to throw secondary exception
        }
    }
}
