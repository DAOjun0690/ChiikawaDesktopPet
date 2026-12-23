// src/ChiikawaDesktopPet.Core.Tests/ActivityPhase3Tests.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChiikawaDesktopPet.Core.Stats;
using Xunit;

namespace ChiikawaDesktopPet.Core.Tests;

public sealed class ActivityPhase3Tests : IDisposable
{
    private readonly string _tempDir;

    public ActivityPhase3Tests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"chiikawa_p3_tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup errors
        }
    }

    [Fact]
    public void AppCategoryCatalog_ResolvesBuiltInsOverridesAndAggregates()
    {
        var settings = new ActivityStatsSettings();
        Assert.Equal(AppCategory.Work, AppCategoryCatalog.ResolveCategory("code.exe", settings.AppCategoryOverrides));
        Assert.Equal(AppCategory.Communication, AppCategoryCatalog.ResolveCategory("discord", settings.AppCategoryOverrides));
        Assert.Equal(AppCategory.Browser, AppCategoryCatalog.ResolveCategory("CHROME.EXE", settings.AppCategoryOverrides));
        Assert.Equal(AppCategory.Entertainment, AppCategoryCatalog.ResolveCategory("spotify.exe", settings.AppCategoryOverrides));
        Assert.Equal(AppCategory.Other, AppCategoryCatalog.ResolveCategory("custom_tool.exe", settings.AppCategoryOverrides));

        // User override takes precedence over built-in default
        Assert.True(settings.SetAppCategoryOverride("chrome", "work"));
        Assert.False(settings.SetAppCategoryOverride("chrome.exe", "work")); // idempotent
        Assert.Equal(AppCategory.Work, AppCategoryCatalog.ResolveCategory("chrome.exe", settings.AppCategoryOverrides));

        var apps = new List<AppUsageRecord>
        {
            new("code.exe", "VS Code", 3000),
            new("chrome.exe", "Chrome", 1000),
            new("spotify.exe", "Spotify", 1000)
        };
        var breakdown = AppCategoryCatalog.AggregateByCategory(apps, settings.AppCategoryOverrides);
        Assert.Equal(2, breakdown.Count);
        Assert.Equal(AppCategory.Work, breakdown[0].Category);
        Assert.Equal(4000, breakdown[0].ActiveSeconds);
        Assert.Equal(80.0, breakdown[0].SharePercent);
        Assert.Equal(2, breakdown[0].AppCount);
        Assert.Equal(AppCategory.Entertainment, breakdown[1].Category);
        Assert.Equal(20.0, breakdown[1].SharePercent);

        Assert.True(settings.RemoveAppCategoryOverride("chrome"));
        Assert.Equal(AppCategory.Browser, AppCategoryCatalog.ResolveCategory("chrome.exe", settings.AppCategoryOverrides));
    }

    [Fact]
    public void SqliteStatsRepository_ExportAndImportJson_SupportsMergeReplaceAndBlocksUnc()
    {
        string sourceDb = Path.Combine(_tempDir, "source.db");
        string targetDb = Path.Combine(_tempDir, "target.db");
        string backupJson = Path.Combine(_tempDir, "backup.json");

        var day1 = new DateTime(2026, 12, 20, 10, 0, 0);
        var day2 = new DateTime(2026, 12, 21, 15, 0, 0);

        using (var src = new SqliteStatsRepository(sourceDb))
        {
            Assert.Equal(StatsRepositoryOpenStatus.Ready, src.Open());
            var agg = new ActivityStatsAggregator();
            agg.RecordForegroundSeconds("code.exe", "VS Code", 3600, day1);
            agg.RecordKeyDown(0x41, day1);
            agg.RecordKeyDown(0x41, day1);
            agg.RecordMouseClick(MouseClickKind.Left, day1);
            Assert.True(src.FlushDelta(agg.DrainDelta()));
            Assert.True(src.TryUnlockAchievement("keys_1k", DateTime.UtcNow));
            Assert.True(src.ExportAllToJson(backupJson));
        }

        using (var dst = new SqliteStatsRepository(targetDb))
        {
            Assert.Equal(StatsRepositoryOpenStatus.Ready, dst.Open());

            // Security invariant: UNC path must be rejected
            var uncResult = dst.ImportFromJson(@"\\server\share\backup.json", replaceExisting: false);
            Assert.False(uncResult.Success);

            // Seed day2 in target before merge
            var agg = new ActivityStatsAggregator();
            agg.RecordForegroundSeconds("chrome.exe", "Chrome", 1800, day2);
            Assert.True(dst.FlushDelta(agg.DrainDelta()));

            // Merge import preserves day2 and brings in day1 + hourly + app + key + achievement
            var mergeRes = dst.ImportFromJson(backupJson, replaceExisting: false);
            Assert.True(mergeRes.Success);
            Assert.Equal(1, mergeRes.DailySummaryCount);
            Assert.Equal(1, mergeRes.AppUsageCount);
            Assert.Equal(1, mergeRes.AchievementCount);

            var mergedDailies = dst.GetDailySummaries(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));
            Assert.Equal(2, mergedDailies.Count);
            Assert.Contains("keys_1k", dst.GetUnlockedAchievementIds());
            var activeHour = Assert.Single(dst.GetHourlyActivity(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 20)).Where(h => h.ActiveSeconds > 0));
            Assert.Equal(10, activeHour.Hour);
            Assert.Equal(3600, activeHour.ActiveSeconds);
            Assert.Single(dst.GetKeyCounts(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 20)));

            // Replace import removes day2 and leaves only day1
            var replaceRes = dst.ImportFromJson(backupJson, replaceExisting: true);
            Assert.True(replaceRes.Success);
            var replacedDailies = dst.GetDailySummaries(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));
            Assert.Single(replacedDailies);
            Assert.Equal(new DateOnly(2026, 12, 20), replacedDailies[0].Date);
        }
    }

    [Fact]
    public void SqliteStatsRepository_CompactAndPruneOldData_KeepsAchievementsAndRecentRows()
    {
        string dbPath = Path.Combine(_tempDir, "maintenance.db");
        using var repo = new SqliteStatsRepository(dbPath);
        Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

        var agg = new ActivityStatsAggregator();
        agg.RecordForegroundSeconds("code.exe", "VS Code", 1200, new DateTime(2024, 5, 1, 10, 0, 0));
        agg.RecordForegroundSeconds("code.exe", "VS Code", 2400, new DateTime(2026, 12, 20, 10, 0, 0));
        Assert.True(repo.FlushDelta(agg.DrainDelta()));
        Assert.True(repo.TryUnlockAchievement("keys_1k", new DateTime(2024, 5, 1, 12, 0, 0, DateTimeKind.Utc)));

        var compact = repo.CompactDatabase();
        Assert.True(compact.Success);
        Assert.True(compact.BytesAfter > 0);

        var prune = repo.PruneDataOlderThan(new DateOnly(2025, 1, 1));
        Assert.True(prune.Success);
        Assert.True(prune.PrunedRowCount >= 3); // daily + hourly + app_usage for 2024-05-01

        // Recent data preserved, old data pruned, achievements untouched
        var remaining = repo.GetDailySummaries(new DateOnly(2020, 1, 1), new DateOnly(2030, 1, 1));
        Assert.Single(remaining);
        Assert.Equal(new DateOnly(2026, 12, 20), remaining[0].Date);
        Assert.Contains("keys_1k", repo.GetUnlockedAchievementIds());
    }

    [Fact]
    public void SqliteStatsRepository_ImportFromJson_HandlesNullCollectionsWithoutThrowing()
    {
        string dbPath = Path.Combine(_tempDir, "null_collections.db");
        string nullJson = Path.Combine(_tempDir, "null_bundle.json");
        File.WriteAllText(nullJson, """{"dailySummaries": null, "unlockedAchievements": null, "dailyAppUsages": null}""");

        using var repo = new SqliteStatsRepository(dbPath);
        Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

        var res = repo.ImportFromJson(nullJson, replaceExisting: false);
        Assert.False(res.Success);
        Assert.Contains("沒有可匯入", res.ErrorMessage);
    }

    [Fact]
    public void ActivityStatsSettings_FilterMode_BlacklistStrictWhitelistAndSerialization()
    {
        var settings = new ActivityStatsSettings();
        Assert.Equal(AppFilterMode.Blacklist, settings.FilterMode);
        Assert.False(settings.IsWhitelistEmpty);
        Assert.True(settings.IsProcessAllowed("code.exe"));

        // Blacklist preserves list independently from whitelist
        Assert.True(settings.AddExcludedProcess("KeePass"));
        Assert.False(settings.IsProcessAllowed("keepass.exe"));
        Assert.True(settings.IsProcessAllowed("code.exe"));

        // Switch to Whitelist with empty list -> strictly blocks everything
        settings.FilterMode = AppFilterMode.Whitelist;
        Assert.True(settings.IsWhitelistEmpty);
        Assert.False(settings.IsProcessAllowed("code.exe"));
        Assert.False(settings.IsProcessAllowed("keepass.exe"));
        Assert.False(settings.IsProcessAllowed(null));
        Assert.Contains("keepass.exe", settings.ExcludedProcesses);

        // Add app to whitelist -> only whitelisted apps allowed
        Assert.True(settings.AddWhitelistProcess("CODE"));
        Assert.False(settings.IsWhitelistEmpty);
        Assert.True(settings.IsProcessAllowed("code.exe"));
        Assert.False(settings.IsProcessAllowed("chrome.exe"));

        // JSON round-trip preserves FilterMode and both lists
        string json = System.Text.Json.JsonSerializer.Serialize(settings);
        var loaded = System.Text.Json.JsonSerializer.Deserialize<ActivityStatsSettings>(json);
        Assert.NotNull(loaded);
        Assert.Equal(AppFilterMode.Whitelist, loaded!.FilterMode);
        Assert.Equal(new[] { "keepass.exe" }, loaded.ExcludedProcesses);
        Assert.Equal(new[] { "code.exe" }, loaded.WhitelistProcesses);

        // Legacy JSON without FilterMode / WhitelistProcesses defaults safely to Blacklist
        var legacy = System.Text.Json.JsonSerializer.Deserialize<ActivityStatsSettings>("""{"IsEnabled":true,"ExcludedProcesses":["keepass.exe"]}""");
        Assert.NotNull(legacy);
        Assert.Equal(AppFilterMode.Blacklist, legacy!.FilterMode);
        Assert.Empty(legacy.WhitelistProcesses);
        Assert.False(legacy.IsProcessAllowed("keepass.exe"));
        Assert.True(legacy.IsProcessAllowed("code.exe"));
    }
}
