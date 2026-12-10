// src/ChiikawaDesktopPet.Core/ProfileManager.cs
using System;
using System.IO;
using System.Text.Json;

namespace ChiikawaDesktopPet.Core;

public enum PersistenceLoadStatus
{
    Loaded,
    NotFound,
    Empty,
    Corrupt,
    LockedOrIoError
}

public static class ProfileManager
{
    public static string Serialize(PetProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return JsonSerializer.Serialize(profile, ConfigJsonContext.Default.PetProfile);
    }

    public static PetProfile? Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonSerializer.Deserialize(json, ConfigJsonContext.Default.PetProfile);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string GetBackupFilePath(string path) => path + ".bak";

    public static void SaveToFile(string path, PetProfile profile, bool flushToDisk = true, bool createBackup = false)
    {
        ArgumentNullException.ThrowIfNull(profile);
        string json = Serialize(profile);
        SettingsManager.WriteAllTextAtomically(path, json, flushToDisk: flushToDisk, createBackup: createBackup);
    }

    public static PetProfile? LoadFromFile(string path) => LoadFromFileWithStatus(path).Profile;

    public static (PetProfile? Profile, PersistenceLoadStatus Status) LoadFromFileWithStatus(string path)
    {
        if (!File.Exists(path)) return (null, PersistenceLoadStatus.NotFound);
        try
        {
            string json = SettingsManager.ReadAllTextWithRetry(path);
            if (string.IsNullOrWhiteSpace(json)) return (null, PersistenceLoadStatus.Empty);

            var profile = Deserialize(json);
            return profile != null
                ? (profile, PersistenceLoadStatus.Loaded)
                : (null, PersistenceLoadStatus.Corrupt);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (null, PersistenceLoadStatus.LockedOrIoError);
        }
        catch (Exception)
        {
            return (null, PersistenceLoadStatus.Corrupt);
        }
    }

    // 讀不到的存檔先複製保留，之後的自動存檔才不會把唯一一份覆寫掉；若已有非空備份則不以空檔覆蓋，改以時間戳保留
    public static string BackupUnreadableFile(string path)
    {
        string backupPath = path + ".corrupt";
        var sourceInfo = new FileInfo(path);
        bool existingNonEmptyBackup = File.Exists(backupPath) && new FileInfo(backupPath).Length > 0;

        if (existingNonEmptyBackup)
        {
            if (sourceInfo.Exists && sourceInfo.Length == 0)
            {
                return backupPath;
            }

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            backupPath = $"{path}.{timestamp}.corrupt";
        }

        File.Copy(path, backupPath, overwrite: true);
        return backupPath;
    }
}
