// src/ChiikawaDesktopPet.Core/SettingsManager.cs
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace ChiikawaDesktopPet.Core;

public sealed class BananaEatLogEntry
{
    public string Timestamp { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public int TodayCount { get; set; }
    public int TotalCount { get; set; }
    public int TotalCopyPaste { get; set; }
    public string Skin { get; set; } = string.Empty;
}

public static class SettingsManager
{
    public const string ConfigFolderName = "config";
    private static readonly object FileLock = new();
    private static readonly object BananaLogLock = new();
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static string GetSettingsFilePath()
    {
        return ResolveFilePath("settings.json");
    }

    public static string GetAutoSaveProfilePath()
    {
        return ResolveFilePath("autosave_profile.json");
    }

    public static string GetBananaLogFilePath()
    {
        return ResolveFilePath("banana.log");
    }

    internal static string ResolveFilePath(
        string fileName,
        string? baseDirectoryOverride = null,
        string? fallbackRootOverride = null)
    {
        string primaryRoot = baseDirectoryOverride ?? AppContext.BaseDirectory;
        try
        {
            string primaryConfigDir = Path.Combine(primaryRoot, ConfigFolderName);
            string primaryPath = Path.Combine(primaryConfigDir, fileName);
            string legacyPath = Path.Combine(primaryRoot, fileName);

            EnsureDirectoryWritable(primaryConfigDir, primaryPath);
            TryMigrateLegacyFile(legacyPath, primaryPath);
            return primaryPath;
        }
        catch
        {
            string fallbackRoot = fallbackRootOverride
                ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ChiikawaDesktopPet");
            string fallbackConfigDir = Path.Combine(fallbackRoot, ConfigFolderName);
            string fallbackPath = Path.Combine(fallbackConfigDir, fileName);
            string legacyFallbackPath = Path.Combine(fallbackRoot, fileName);

            if (!Directory.Exists(fallbackConfigDir))
            {
                Directory.CreateDirectory(fallbackConfigDir);
            }

            TryMigrateLegacyFile(legacyFallbackPath, fallbackPath);
            return fallbackPath;
        }
    }

    private static void EnsureDirectoryWritable(string configDir, string targetPath)
    {
        if (!Directory.Exists(configDir))
        {
            Directory.CreateDirectory(configDir);
        }

        if (File.Exists(targetPath))
        {
            return;
        }

        // Test directory write permission with a probe file, then delete it immediately.
        string probePath = Path.Combine(configDir, $".probe_{Guid.NewGuid():N}.tmp");
        using (var fs = new FileStream(probePath, FileMode.CreateNew, FileAccess.ReadWrite))
        {
        }
        try { File.Delete(probePath); } catch { }
    }

    private static void TryMigrateLegacyFile(string legacyPath, string targetPath)
    {
        try
        {
            lock (FileLock)
            {
                if (File.Exists(targetPath) || !File.Exists(legacyPath))
                {
                    return;
                }

                try
                {
                    File.Move(legacyPath, targetPath);
                }
                catch
                {
                    // Fallback to copy if source file cannot be moved (e.g. cross-volume or handle busy)
                    File.Copy(legacyPath, targetPath, overwrite: false);
                }
            }
        }
        catch
        {
            // Never allow legacy migration failure to block path resolution
        }
    }

    public static void AppendBananaEatLog(BananaEatLogEntry entry, string? customPath = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        string path = customPath ?? GetBananaLogFilePath();
        try
        {
            lock (BananaLogLock)
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string line = JsonSerializer.Serialize(entry, BananaLogJsonContext.Default.BananaEatLogEntry);
                File.AppendAllText(path, line + Environment.NewLine, Utf8NoBom);
            }
        }
        catch
        {
            // Suppress secondary IO exception
        }
    }

    public static AppSettings Load(string? customPath = null)
    {
        string path = customPath ?? GetSettingsFilePath();
        if (!File.Exists(path)) return new AppSettings();

        try
        {
            lock (FileLock)
            {
                var fi = new FileInfo(path);
                if (fi.Length == 0)
                {
                    try { File.Delete(path); } catch { }
                    return new AppSettings();
                }

                string json = ReadAllTextWithRetry(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    try { File.Delete(path); } catch { }
                    return new AppSettings();
                }

                return JsonSerializer.Deserialize(json, ConfigJsonContext.Default.AppSettings) ?? new AppSettings();
            }
        }
        catch
        {
            // 讀不到就沿用預設值，但先保留原檔：之後的 Save 會覆寫它，香蕉累計等統計會歸零
            try { ProfileManager.BackupUnreadableFile(path); } catch { }
            return new AppSettings();
        }
    }

    // 防毒、OneDrive 同步常在開機時短暫鎖檔，重試幾次再判定讀取失敗
    internal static string ReadAllTextWithRetry(string path)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException) when (attempt < 2)
            {
                Thread.Sleep(200);
            }
        }
    }

    internal static void WriteAllTextAtomically(string path, string content)
    {
        string fullPath = Path.GetFullPath(path);
        string? dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string tempDir = string.IsNullOrEmpty(dir) ? Environment.CurrentDirectory : dir;
        string tempPath = Path.Combine(tempDir, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var fs = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(fs, Utf8NoBom))
            {
                writer.Write(content);
                writer.Flush();
                fs.Flush(flushToDisk: true);
            }

            File.Move(tempPath, fullPath, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // Ignore temp cleanup failure
            }
            throw;
        }
    }

    public static void Save(AppSettings settings, string? customPath = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        string path = customPath ?? GetSettingsFilePath();
        try
        {
            lock (FileLock)
            {
                string json = JsonSerializer.Serialize(settings, ConfigJsonContext.Default.AppSettings);
                WriteAllTextAtomically(path, json);
            }
        }
        catch
        {
            // Suppress secondary IO exception
        }
    }
}
