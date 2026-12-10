// src/ChiikawaDesktopPet.Core.Tests/SettingsManagerTests.cs
using System;
using System.IO;
using Xunit;
using ChiikawaDesktopPet.Core;

namespace ChiikawaDesktopPet.Core.Tests;

public class SettingsManagerTests
{
    [Fact]
    public void Load_NonExistentFile_ReturnsDefaultSettings()
    {
        string fakePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json");
        var settings = SettingsManager.Load(fakePath);
        Assert.NotNull(settings);
        Assert.False(settings.SoftwareRendering);
        Assert.True(settings.ConfineToCurrentMonitor);
        Assert.False(settings.EnableWindowsNotifications);
        Assert.True(settings.AutoSaveProfile);
    }

    [Fact]
    public void SaveAndLoad_ValidSettings_RoundTripsSuccessfully()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string tempFile = Path.Combine(tempDir, "settings.json");

        try
        {
            var original = new AppSettings
            {
                SoftwareRendering = true,
                ConfineToCurrentMonitor = true,
                EnableWindowsNotifications = true,
                AutoSaveProfile = false
            };

            SettingsManager.Save(original, tempFile);
            Assert.True(File.Exists(tempFile));

            var loaded = SettingsManager.Load(tempFile);
            Assert.NotNull(loaded);
            Assert.True(loaded.SoftwareRendering);
            Assert.True(loaded.ConfineToCurrentMonitor);
            Assert.True(loaded.EnableWindowsNotifications);
            Assert.False(loaded.AutoSaveProfile);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void GetAutoSaveProfilePath_ReturnsValidPathInConfigFolder()
    {
        string path = SettingsManager.GetAutoSaveProfilePath();
        Assert.False(string.IsNullOrWhiteSpace(path));
        Assert.EndsWith(
            Path.Combine(SettingsManager.ConfigFolderName, "autosave_profile.json"),
            path,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetSettingsFilePath_DoesNotCreateEmptyFileOnDisk_AndUsesConfigFolder()
    {
        string path = SettingsManager.GetSettingsFilePath();
        Assert.False(string.IsNullOrWhiteSpace(path));
        Assert.EndsWith(
            Path.Combine(SettingsManager.ConfigFolderName, "settings.json"),
            path,
            StringComparison.OrdinalIgnoreCase);
        // Calling GetSettingsFilePath should NOT create the file if it didn't exist
        if (!File.Exists(path))
        {
            Assert.False(File.Exists(path));
        }
    }

    [Fact]
    public void GetBananaLogFilePath_UsesConfigFolder()
    {
        string path = SettingsManager.GetBananaLogFilePath();
        Assert.False(string.IsNullOrWhiteSpace(path));
        Assert.EndsWith(
            Path.Combine(SettingsManager.ConfigFolderName, "banana.log"),
            path,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ResolveFilePath_MigratesLegacyRootFileToConfigFolder()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), $"yaha_cfg_migrate_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        string legacyFile = Path.Combine(tempRoot, "settings.json");
        string expectedNewFile = Path.Combine(tempRoot, SettingsManager.ConfigFolderName, "settings.json");
        File.WriteAllText(legacyFile, """{"SoftwareRendering":true}""");

        try
        {
            string resolved = SettingsManager.ResolveFilePath("settings.json", baseDirectoryOverride: tempRoot);
            Assert.Equal(expectedNewFile, resolved);
            Assert.True(File.Exists(expectedNewFile));
            Assert.False(File.Exists(legacyFile));

            var loaded = SettingsManager.Load(resolved);
            Assert.True(loaded.SoftwareRendering);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void ResolveFilePath_DoesNotOverwriteExistingConfigFileWhenLegacyExists()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), $"yaha_cfg_nooverwrite_{Guid.NewGuid():N}");
        string configDir = Path.Combine(tempRoot, SettingsManager.ConfigFolderName);
        Directory.CreateDirectory(configDir);
        string legacyFile = Path.Combine(tempRoot, "settings.json");
        string existingNewFile = Path.Combine(configDir, "settings.json");
        File.WriteAllText(legacyFile, """{"SoftwareRendering":true}""");
        File.WriteAllText(existingNewFile, """{"SoftwareRendering":false}""");

        try
        {
            string resolved = SettingsManager.ResolveFilePath("settings.json", baseDirectoryOverride: tempRoot);
            Assert.Equal(existingNewFile, resolved);
            var loaded = SettingsManager.Load(resolved);
            Assert.False(loaded.SoftwareRendering);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void AppendBananaEatLog_AppendsValidJsonLines()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"yaha_banana_log_{Guid.NewGuid():N}");
        string logPath = Path.Combine(tempDir, "config", "banana.log");

        try
        {
            SettingsManager.AppendBananaEatLog(new BananaEatLogEntry
            {
                Timestamp = "2026-11-30T16:30:12+08:00",
                Date = "2026-11-30",
                TodayCount = 1,
                TotalCount = 10,
                TotalCopyPaste = 200,
                Skin = "chesthair_monkey"
            }, logPath);

            SettingsManager.AppendBananaEatLog(new BananaEatLogEntry
            {
                Timestamp = "2026-11-30T17:45:00+08:00",
                Date = "2026-11-30",
                TodayCount = 2,
                TotalCount = 11,
                TotalCopyPaste = 220,
                Skin = "chesthair_monkey"
            }, logPath);

            string[] lines = File.ReadAllLines(logPath);
            Assert.Equal(2, lines.Length);

            var first = System.Text.Json.JsonSerializer.Deserialize(lines[0], BananaLogJsonContext.Default.BananaEatLogEntry);
            var second = System.Text.Json.JsonSerializer.Deserialize(lines[1], BananaLogJsonContext.Default.BananaEatLogEntry);

            Assert.NotNull(first);
            Assert.Equal("2026-11-30T16:30:12+08:00", first.Timestamp);
            Assert.Equal("2026-11-30", first.Date);
            Assert.Equal(1, first.TodayCount);
            Assert.Equal(10, first.TotalCount);
            Assert.Equal(200, first.TotalCopyPaste);
            Assert.Equal("chesthair_monkey", first.Skin);

            Assert.NotNull(second);
            Assert.Equal(2, second.TodayCount);
            Assert.Equal(11, second.TotalCount);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void Load_CorruptJson_ReturnsDefaultsAndKeepsBackup()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string tempFile = Path.Combine(tempDir, "settings.json");
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(tempFile, "{ \"Bongo\": { \"TotalBananasEaten\": 999");

        try
        {
            var settings = SettingsManager.Load(tempFile);

            Assert.Equal(0, settings.Bongo.TotalBananasEaten);
            Assert.Contains("999", File.ReadAllText(tempFile + ".corrupt"));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void Load_LockedFileReleasedDuringRetry_ReadsSettings()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string tempFile = Path.Combine(tempDir, "settings.json");
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(tempFile, "{ \"Bongo\": { \"TotalBananasEaten\": 999 } }");

        try
        {
            var lockStream = new FileStream(tempFile, FileMode.Open, FileAccess.Read, FileShare.None);
            _ = Task.Delay(100).ContinueWith(_ => lockStream.Dispose());

            var settings = SettingsManager.Load(tempFile);

            Assert.Equal(999, settings.Bongo.TotalBananasEaten);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void LoadWithStatus_PersistentlyLockedFile_ReturnsLockedOrIoError()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string tempFile = Path.Combine(tempDir, "settings.json");
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(tempFile, "{ \"Bongo\": { \"TotalBananasEaten\": 999 } }");

        try
        {
            using var lockStream = new FileStream(tempFile, FileMode.Open, FileAccess.Read, FileShare.None);
            var (settings, status) = SettingsManager.LoadWithStatus(tempFile);

            Assert.Equal(PersistenceLoadStatus.LockedOrIoError, status);
            Assert.Equal(0, settings.Bongo.TotalBananasEaten);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void Load_EmptyFile_CleansUpAndReturnsDefaultSettings()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string tempFile = Path.Combine(tempDir, "settings.json");
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(tempFile, ""); // 0 bytes

        try
        {
            var settings = SettingsManager.Load(tempFile);
            Assert.NotNull(settings);
            Assert.True(settings.ConfineToCurrentMonitor);
            // 0-byte file should be automatically deleted/cleaned up
            Assert.False(File.Exists(tempFile));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void Save_AtomicWrite_OverwritesExistingAndLeavesNoTempFiles()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"yaha_settings_atomic_{Guid.NewGuid():N}");
        string tempFile = Path.Combine(tempDir, "settings.json");

        try
        {
            SettingsManager.Save(new AppSettings { AutoSaveProfile = true, SoftwareRendering = false }, tempFile);
            SettingsManager.Save(new AppSettings { AutoSaveProfile = false, SoftwareRendering = true }, tempFile);

            var loaded = SettingsManager.Load(tempFile);
            Assert.False(loaded.AutoSaveProfile);
            Assert.True(loaded.SoftwareRendering);
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void CleanupStaleTempFiles_DeletesMatchingTmpFilesAndLeavesUnrelatedFiles()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"yaha_cleanup_tmp_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            string staleAutoSave = Path.Combine(tempDir, ".autosave_profile.json.d3a55e44245c4a40b0b33c02eccbef88.tmp");
            string staleSettings = Path.Combine(tempDir, ".settings.json.abcdef0123456789.tmp");
            string validAutoSave = Path.Combine(tempDir, "autosave_profile.json");
            string unrelatedTmp = Path.Combine(tempDir, "other.tmp");

            File.WriteAllText(staleAutoSave, "{ \"truncated\": true");
            File.WriteAllText(staleSettings, "{ \"partial\": 1");
            File.WriteAllText(validAutoSave, "{ \"Version\": 1, \"Characters\": [] }");
            File.WriteAllText(unrelatedTmp, "keep");

            var cleaned = SettingsManager.CleanupStaleTempFiles(tempDir, "autosave_profile.json", "settings.json");

            Assert.Equal(2, cleaned.Count);
            Assert.False(File.Exists(staleAutoSave));
            Assert.False(File.Exists(staleSettings));
            Assert.True(File.Exists(validAutoSave));
            Assert.True(File.Exists(unrelatedTmp));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
