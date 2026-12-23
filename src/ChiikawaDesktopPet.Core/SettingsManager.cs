// src/ChiikawaDesktopPet.Core/SettingsManager.cs
using System;
using System.Collections.Generic;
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

    public static string GetStatsDatabasePath()
    {
        return ResolveFilePath("stats.db");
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

    public static AppSettings Load(string? customPath = null) => LoadWithStatus(customPath).Settings;

    public static (AppSettings Settings, PersistenceLoadStatus Status) LoadWithStatus(string? customPath = null)
    {
        string path = customPath ?? GetSettingsFilePath();
        if (!File.Exists(path)) return (new AppSettings(), PersistenceLoadStatus.NotFound);

        try
        {
            lock (FileLock)
            {
                var fi = new FileInfo(path);
                if (fi.Length == 0)
                {
                    try { File.Delete(path); } catch { }
                    return (new AppSettings(), PersistenceLoadStatus.Empty);
                }

                string json = ReadAllTextWithRetry(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    try { File.Delete(path); } catch { }
                    return (new AppSettings(), PersistenceLoadStatus.Empty);
                }

                var loaded = JsonSerializer.Deserialize(json, ConfigJsonContext.Default.AppSettings);
                if (loaded != null)
                {
                    return (loaded, PersistenceLoadStatus.Loaded);
                }

                try { ProfileManager.BackupUnreadableFile(path); } catch { }
                return (new AppSettings(), PersistenceLoadStatus.Corrupt);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 鎖定不是損壞，不備份成 .corrupt；回報 LockedOrIoError 讓呼叫端整個 session 不寫回
            return (new AppSettings(), PersistenceLoadStatus.LockedOrIoError);
        }
        catch
        {
            // JSON 損壞等非鎖檔錯誤：先備份原檔再沿用預設值
            try { ProfileManager.BackupUnreadableFile(path); } catch { }
            return (new AppSettings(), PersistenceLoadStatus.Corrupt);
        }
    }

    // 防毒、OneDrive 同步常在開機時短暫鎖檔，重試幾次再判定讀取失敗
    internal static string ReadAllTextWithRetry(string path, int maxRetries = 4, int delayMs = 200)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException) when (attempt < maxRetries)
            {
                Thread.Sleep(delayMs);
            }
        }
    }

    internal static void WriteAllTextAtomically(
        string path,
        string content,
        bool flushToDisk = true,
        bool createBackup = false)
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
                if (flushToDisk)
                {
                    fs.Flush(flushToDisk: true);
                }
            }

            if (createBackup)
            {
                TryUpdateRollingBackup(fullPath);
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

    private static void TryUpdateRollingBackup(string fullPath)
    {
        try
        {
            var existingInfo = new FileInfo(fullPath);
            if (existingInfo.Exists && existingInfo.Length > 0)
            {
                File.Copy(fullPath, fullPath + ".bak", overwrite: true);
            }
        }
        catch
        {
            // Rolling backup failure must never block the primary atomic write
        }
    }

    public static List<(string FileName, long Length)> CleanupStaleTempFiles(
        string directoryPath,
        params string[] targetFileNames)
    {
        var cleaned = new List<(string FileName, long Length)>();
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath) || targetFileNames.Length == 0)
        {
            return cleaned;
        }

        foreach (string targetName in targetFileNames)
        {
            if (string.IsNullOrWhiteSpace(targetName)) continue;

            string pattern = $".{targetName}.*.tmp";
            string[] matches;
            try
            {
                matches = Directory.GetFiles(directoryPath, pattern, SearchOption.TopDirectoryOnly);
            }
            catch
            {
                continue;
            }

            foreach (string tmpPath in matches)
            {
                try
                {
                    var fi = new FileInfo(tmpPath);
                    long length = fi.Exists ? fi.Length : 0;
                    File.Delete(tmpPath);
                    cleaned.Add((Path.GetFileName(tmpPath), length));
                }
                catch
                {
                    // Ignore locked/in-use temp file
                }
            }
        }

        return cleaned;
    }

    public static void Save(AppSettings settings, string? customPath = null, bool flushToDisk = true)
    {
        ArgumentNullException.ThrowIfNull(settings);
        string path = customPath ?? GetSettingsFilePath();
        try
        {
            lock (FileLock)
            {
                string json = JsonSerializer.Serialize(settings, ConfigJsonContext.Default.AppSettings);
                WriteAllTextAtomically(path, json, flushToDisk: flushToDisk);
            }
        }
        catch
        {
            // Suppress secondary IO exception
        }
    }
}
