// src/ChiikawaDesktopPet.Core/ProfileManager.cs
using System;
using System.IO;
using System.Text.Json;

namespace ChiikawaDesktopPet.Core;

public static class ProfileManager
{
    private static readonly object FileLock = new();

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

    public static void SaveToFile(string path, PetProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        string json = Serialize(profile);
        lock (FileLock)
        {
            SettingsManager.WriteAllTextAtomically(path, json);
        }
    }

    public static PetProfile? LoadFromFile(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            string json = File.ReadAllText(path);
            return Deserialize(json);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // 讀不到的存檔先複製保留，之後的自動存檔才不會把唯一一份覆寫掉
    public static string BackupUnreadableFile(string path)
    {
        string backupPath = path + ".corrupt";
        File.Copy(path, backupPath, overwrite: true);
        return backupPath;
    }
}
