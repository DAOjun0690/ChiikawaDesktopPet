// src/ChiikawaDesktopPet.Core.Tests/ProfileManagerTests.cs
using System;
using System.IO;
using Xunit;
using ChiikawaDesktopPet.Core;

namespace ChiikawaDesktopPet.Core.Tests;

public class ProfileManagerTests
{
    [Fact]
    public void SerializeAndDeserialize_ValidProfile_RoundTripsSuccessfully()
    {
        var original = new PetProfile
        {
            Version = 1,
            Characters =
            [
                new CharacterProfileItem
                {
                    CharacterName = "chiikawa",
                    DialogueText = "わ…！",
                    DialogueAlignment = "Center",
                    DialogueFontSize = 14.5,
                    AlwaysShowBubble = true,
                    ScaleRatio = 1.25,
                    DefaultAnimation = "dance",
                    RandomAnimationsEnabled = false,
                    JumpEnabled = true,
                    WalkEnabled = false,
                    Opacity = 0.6,
                    SyncBubbleOpacity = false,
                    ClickThrough = true
                },
                new CharacterProfileItem
                {
                    CharacterName = "usagi",
                    DialogueText = "ウラ！ヤハ！",
                    DialogueAlignment = "Left",
                    DialogueFontSize = 13.0,
                    AlwaysShowBubble = false,
                    ScaleRatio = 0.8,
                    DefaultAnimation = null,
                    RandomAnimationsEnabled = true,
                    JumpEnabled = false,
                    WalkEnabled = true,
                    Opacity = 1.0,
                    SyncBubbleOpacity = true,
                    ClickThrough = false
                }
            ]
        };

        string json = ProfileManager.Serialize(original);
        Assert.NotNull(json);
        Assert.Contains("chiikawa", json);
        Assert.Contains("usagi", json);

        var restored = ProfileManager.Deserialize(json);
        Assert.NotNull(restored);
        Assert.Equal(1, restored.Version);
        Assert.Equal(2, restored.Characters.Count);

        var c1 = restored.Characters[0];
        Assert.Equal("chiikawa", c1.CharacterName);
        Assert.Equal("わ…！", c1.DialogueText);
        Assert.Equal("Center", c1.DialogueAlignment);
        Assert.Equal(14.5, c1.DialogueFontSize);
        Assert.True(c1.AlwaysShowBubble);
        Assert.Equal(1.25, c1.ScaleRatio);
        Assert.Equal("dance", c1.DefaultAnimation);
        Assert.False(c1.RandomAnimationsEnabled);
        Assert.True(c1.JumpEnabled);
        Assert.False(c1.WalkEnabled);
        Assert.Equal(0.6, c1.Opacity);
        Assert.False(c1.SyncBubbleOpacity);
        Assert.True(c1.ClickThrough);

        var c2 = restored.Characters[1];
        Assert.Equal("usagi", c2.CharacterName);
        Assert.Equal("ウラ！ヤハ！", c2.DialogueText);
        Assert.Equal("Left", c2.DialogueAlignment);
        Assert.Equal(13.0, c2.DialogueFontSize);
        Assert.False(c2.AlwaysShowBubble);
        Assert.Equal(0.8, c2.ScaleRatio);
        Assert.Null(c2.DefaultAnimation);
        Assert.True(c2.RandomAnimationsEnabled);
        Assert.False(c2.JumpEnabled);
        Assert.True(c2.WalkEnabled);
        Assert.Equal(1.0, c2.Opacity);
        Assert.True(c2.SyncBubbleOpacity);
        Assert.False(c2.ClickThrough);
    }

    [Fact]
    public void SerializeAndDeserialize_WithBongoState_RoundTripsSuccessfully()
    {
        var original = new PetProfile
        {
            Version = 1,
            Characters = [],
            BongoState = new BongoProfileState
            {
                IsEnabled = true,
                SkinKey = "hachiware",
                PositionX = 350.5,
                PositionY = 720.0,
                Scale = 1.5,
                IsLocked = true,
                ClickThrough = false
            }
        };

        string json = ProfileManager.Serialize(original);
        Assert.NotNull(json);
        Assert.Contains("hachiware", json);

        var restored = ProfileManager.Deserialize(json);
        Assert.NotNull(restored);
        Assert.NotNull(restored.BongoState);
        Assert.True(restored.BongoState.IsEnabled);
        Assert.Equal("hachiware", restored.BongoState.SkinKey);
        Assert.Equal(350.5, restored.BongoState.PositionX);
        Assert.Equal(720.0, restored.BongoState.PositionY);
        Assert.Equal(1.5, restored.BongoState.Scale);
        Assert.True(restored.BongoState.IsLocked);
        Assert.False(restored.BongoState.ClickThrough);
    }

    [Fact]
    public void Deserialize_InvalidJson_ReturnsNull()
    {
        string invalidJson = "{ this is not valid json }";
        var result = ProfileManager.Deserialize(invalidJson);
        Assert.Null(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Deserialize_NullOrWhitespace_ReturnsNull(string? input)
    {
        var result = ProfileManager.Deserialize(input!);
        Assert.Null(result);
    }

    [Fact]
    public void SaveAndLoadFromFile_RoundTripsCorrectly()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"chiikawadesktoppet_test_{Guid.NewGuid():N}.json");
        try
        {
            var profile = new PetProfile
            {
                Version = 1,
                Characters =
                [
                    new CharacterProfileItem
                    {
                        CharacterName = "capoo",
                        DialogueText = "肉肉！",
                        ScaleRatio = 1.5
                    }
                ]
            };

            ProfileManager.SaveToFile(tempFile, profile);
            Assert.True(File.Exists(tempFile));

            var loaded = ProfileManager.LoadFromFile(tempFile);
            Assert.NotNull(loaded);
            Assert.Single(loaded.Characters);
            Assert.Equal("capoo", loaded.Characters[0].CharacterName);
            Assert.Equal("肉肉！", loaded.Characters[0].DialogueText);
            Assert.Equal(1.5, loaded.Characters[0].ScaleRatio);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void LoadFromFile_NonExistentFile_ReturnsNull()
    {
        string nonExistent = Path.Combine(Path.GetTempPath(), $"non_existent_{Guid.NewGuid():N}.json");
        var result = ProfileManager.LoadFromFile(nonExistent);
        Assert.Null(result);
    }

    [Fact]
    public void BackupUnreadableFile_CorruptJson_KeepsCopyBesideOriginal()
    {
        string path = Path.Combine(Path.GetTempPath(), $"corrupt_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, "{ not json");
            Assert.Null(ProfileManager.LoadFromFile(path));

            string backup = ProfileManager.BackupUnreadableFile(path);

            Assert.Equal("{ not json", File.ReadAllText(backup));
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".corrupt");
        }
    }

    [Fact]
    public void LoadFromFileWithStatus_PersistentlyLockedFile_ReturnsLockedOrIoError()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"locked_profile_{Guid.NewGuid():N}");
        string path = Path.Combine(tempDir, "autosave_profile.json");
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(path, "{ \"Version\": 1, \"Characters\": [] }");

        try
        {
            using var lockStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            var (profile, status) = ProfileManager.LoadFromFileWithStatus(path);

            Assert.Null(profile);
            Assert.Equal(PersistenceLoadStatus.LockedOrIoError, status);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void BackupUnreadableFile_ExistingNonEmptyBackup_PreservesOriginalBackup()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"backup_preserve_{Guid.NewGuid():N}");
        string path = Path.Combine(tempDir, "autosave_profile.json");
        Directory.CreateDirectory(tempDir);

        try
        {
            File.WriteAllText(path, "{ \"important\": true");
            string firstBackup = ProfileManager.BackupUnreadableFile(path);
            Assert.Equal(path + ".corrupt", firstBackup);

            // Second failure with 0-byte file must NOT clobber existing .corrupt
            File.WriteAllText(path, string.Empty);
            string emptyAttempt = ProfileManager.BackupUnreadableFile(path);
            Assert.Equal(firstBackup, emptyAttempt);
            Assert.Contains("important", File.ReadAllText(firstBackup));

            // Second failure with non-empty file writes a separate timestamped backup
            File.WriteAllText(path, "{ \"second\": true");
            string secondBackup = ProfileManager.BackupUnreadableFile(path);
            Assert.NotEqual(firstBackup, secondBackup);
            Assert.Contains("important", File.ReadAllText(firstBackup));
            Assert.Contains("second", File.ReadAllText(secondBackup));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void SerializeAndDeserialize_WithSavedPosition_RoundTripsSuccessfully()
    {
        var original = new PetProfile
        {
            Version = 1,
            Characters =
            [
                new CharacterProfileItem
                {
                    CharacterName = "chiikawa",
                    PositionX = 2450,
                    MonitorDeviceName = @"\\.\DISPLAY2",
                    MonitorRelativeX = 0.425
                }
            ]
        };

        string json = ProfileManager.Serialize(original);
        var restored = ProfileManager.Deserialize(json);

        Assert.NotNull(restored);
        Assert.Single(restored.Characters);
        Assert.Equal(2450, restored.Characters[0].PositionX);
        Assert.Equal(@"\\.\DISPLAY2", restored.Characters[0].MonitorDeviceName);
        Assert.Equal(0.425, restored.Characters[0].MonitorRelativeX);
    }

    [Fact]
    public void Deserialize_LegacyProfileWithoutPositionFields_LeavesPositionNull()
    {
        string legacyJson = """
            {
              "Version": 1,
              "Characters": [
                {
                  "CharacterName": "usagi",
                  "ScaleRatio": 1.0
                }
              ]
            }
            """;

        var restored = ProfileManager.Deserialize(legacyJson);

        Assert.NotNull(restored);
        Assert.Single(restored.Characters);
        Assert.Null(restored.Characters[0].PositionX);
        Assert.Null(restored.Characters[0].MonitorDeviceName);
        Assert.Null(restored.Characters[0].MonitorRelativeX);
    }

    [Fact]
    public void SaveToFile_AtomicWrite_OverwritesExistingAndLeavesNoTempFiles()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"yaha_profile_atomic_{Guid.NewGuid():N}");
        string filePath = Path.Combine(tempDir, "autosave_profile.json");

        try
        {
            var first = new PetProfile
            {
                Version = 1,
                Characters = [new CharacterProfileItem { CharacterName = "chiikawa", DialogueText = "- [ ] 項目一" }]
            };
            ProfileManager.SaveToFile(filePath, first);

            var second = new PetProfile
            {
                Version = 1,
                Characters = [new CharacterProfileItem { CharacterName = "chiikawa", DialogueText = "- [x] 項目一" }]
            };
            ProfileManager.SaveToFile(filePath, second);

            var loaded = ProfileManager.LoadFromFile(filePath);
            Assert.NotNull(loaded);
            Assert.Single(loaded.Characters);
            Assert.Equal("- [x] 項目一", loaded.Characters[0].DialogueText);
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
    public void SaveToFile_WithCreateBackup_PreservesPreviousVersionInBakFile()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"yaha_profile_bak_{Guid.NewGuid():N}");
        string filePath = Path.Combine(tempDir, "autosave_profile.json");
        string backupPath = ProfileManager.GetBackupFilePath(filePath);

        try
        {
            var first = new PetProfile
            {
                Version = 1,
                Characters =
                [
                    new CharacterProfileItem { CharacterName = "chiikawa" },
                    new CharacterProfileItem { CharacterName = "brachio" }
                ]
            };
            ProfileManager.SaveToFile(filePath, first, flushToDisk: true, createBackup: true);
            Assert.False(File.Exists(backupPath));

            var second = new PetProfile
            {
                Version = 1,
                Characters = [new CharacterProfileItem { CharacterName = "brachio" }]
            };
            ProfileManager.SaveToFile(filePath, second, flushToDisk: false, createBackup: true);

            Assert.True(File.Exists(backupPath));
            var primaryLoaded = ProfileManager.LoadFromFile(filePath);
            var backupLoaded = ProfileManager.LoadFromFile(backupPath);

            Assert.NotNull(primaryLoaded);
            Assert.Single(primaryLoaded.Characters);
            Assert.NotNull(backupLoaded);
            Assert.Equal(2, backupLoaded.Characters.Count);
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
}
