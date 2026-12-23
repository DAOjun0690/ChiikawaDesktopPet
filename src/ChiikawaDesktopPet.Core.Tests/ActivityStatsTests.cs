// src/ChiikawaDesktopPet.Core.Tests/ActivityStatsTests.cs
using System;
using System.IO;
using System.Linq;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Core.Stats;
using Xunit;

namespace ChiikawaDesktopPet.Core.Tests;

public sealed class ActivityStatsTests : IDisposable
{
    private readonly string _tempDir;

    public ActivityStatsTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ChiikawaStatsTests_{Guid.NewGuid():N}");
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
            // Ignore temp cleanup issues
        }
    }

    [Fact]
    public void Aggregator_RecordsShortcuts_OnlyWhenCtrlAltOrWinHeld()
    {
        var agg = new ActivityStatsAggregator();
        var now = new DateTime(2026, 12, 23, 14, 30, 0);

        // Shift+A should NOT be treated as a shortcut (normal uppercase typing)
        agg.RecordKeyDown(VirtualKeyCatalog.VkLShift, now);
        agg.RecordKeyDown(0x41, now); // 'A'
        agg.RecordKeyUp(0x41);
        agg.RecordKeyUp(VirtualKeyCatalog.VkLShift);

        // Ctrl+C SHOULD be recorded as Ctrl+C
        agg.RecordKeyDown(VirtualKeyCatalog.VkLControl, now);
        agg.RecordKeyDown(0x43, now); // 'C'
        agg.RecordKeyUp(0x43);
        agg.RecordKeyUp(VirtualKeyCatalog.VkLControl);

        // Ctrl+Shift+P SHOULD be recorded as Ctrl+Shift+P
        agg.RecordKeyDown(VirtualKeyCatalog.VkLControl, now);
        agg.RecordKeyDown(VirtualKeyCatalog.VkLShift, now);
        agg.RecordKeyDown(0x50, now); // 'P'
        agg.RecordKeyUp(0x50);
        agg.RecordKeyUp(VirtualKeyCatalog.VkLShift);
        agg.RecordKeyUp(VirtualKeyCatalog.VkLControl);

        var delta = agg.DrainDelta();
        var date = new DateOnly(2026, 12, 23);

        Assert.Equal(7, delta.Daily[date].KeyPresses);
        Assert.Equal(1, delta.ShortcutCounts[(date, "Ctrl+C")]);
        Assert.Equal(1, delta.ShortcutCounts[(date, "Ctrl+Shift+P")]);
        Assert.DoesNotContain(delta.ShortcutCounts.Keys, k => k.Combo.StartsWith("Shift+", StringComparison.Ordinal));
    }

    [Fact]
    public void Aggregator_FiltersLargeMouseJumps_AndComputesDistance()
    {
        var agg = new ActivityStatsAggregator();
        var now = new DateTime(2026, 12, 23, 10, 0, 0);
        const double mpp = 0.00025;

        agg.RecordMouseMove(100, 100, mpp, now); // anchor point
        agg.RecordMouseMove(130, 140, mpp, now); // 50 px
        agg.RecordMouseMove(3000, 140, mpp, now); // 2870 px jump -> ignored
        agg.RecordMouseMove(3000, 240, mpp, now); // 100 px

        var delta = agg.DrainDelta();
        var date = new DateOnly(2026, 12, 23);

        Assert.Equal(150.0, delta.Daily[date].MouseDistancePx, precision: 4);
        Assert.Equal(150.0 * mpp, delta.Daily[date].MouseDistanceMeters, precision: 6);
    }

    [Fact]
    public void Aggregator_RestoreDelta_PreservesCountsAfterFailedFlush()
    {
        var agg = new ActivityStatsAggregator();
        var now = new DateTime(2026, 12, 23, 9, 15, 0);

        agg.RecordMouseClick(MouseClickKind.Left, now);
        agg.RecordMouseClick(MouseClickKind.Middle, now);
        agg.RecordMouseWheel(3, now);
        agg.RecordForegroundSeconds("code.exe", "Visual Studio Code", 12, now);

        var drained = agg.DrainDelta();
        Assert.True(agg.DrainDelta().IsEmpty);

        agg.RestoreDelta(drained);
        var redrained = agg.DrainDelta();
        var date = new DateOnly(2026, 12, 23);

        Assert.Equal(1, redrained.Daily[date].LeftClicks);
        Assert.Equal(1, redrained.Daily[date].MiddleClicks);
        Assert.Equal(3, redrained.Daily[date].WheelScrolls);
        Assert.Equal(12, redrained.AppUsage[(date, "code.exe")].ActiveSeconds);
    }

    [Fact]
    public void SqliteRepository_FlushesQueriesAndBuildsReports()
    {
        string dbPath = Path.Combine(_tempDir, "stats.db");
        using var repo = new SqliteStatsRepository(dbPath);

        Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

        var agg = new ActivityStatsAggregator();
        var yesterday = new DateTime(2026, 12, 22, 15, 0, 0);
        var today = new DateTime(2026, 12, 23, 14, 0, 0);

        agg.RecordForegroundSeconds("chrome.exe", "Google Chrome", 1000, yesterday);
        agg.RecordForegroundSeconds("code.exe", "Visual Studio Code", 1500, today);
        agg.RecordForegroundSeconds("chrome.exe", "Google Chrome", 500, today);
        agg.RecordKeyDown(VirtualKeyCatalog.VkLControl, today);
        agg.RecordKeyDown(0x43, today);
        agg.RecordKeyUp(0x43);
        agg.RecordKeyUp(VirtualKeyCatalog.VkLControl);
        agg.RecordMouseClick(MouseClickKind.Left, today);
        agg.RecordMouseClick(MouseClickKind.Right, today);
        agg.RecordMouseWheel(4, today);

        Assert.True(repo.FlushDelta(agg.DrainDelta()));

        var report = ActivityReportBuilder.Build(repo, ReportPeriodKind.Daily, new DateOnly(2026, 12, 23));

        Assert.Equal(2000, report.TotalActiveSeconds);
        Assert.Equal(1000, report.PreviousActiveSeconds);
        Assert.Equal(100.0, report.ActiveSecondsChangePercent);
        Assert.Equal(2, report.TotalKeyPresses);
        Assert.Equal(2, report.TotalClicks);
        Assert.Equal(4, report.WheelScrolls);
        Assert.Equal(14, report.PeakHour);
        Assert.Equal("code.exe", report.TopApps.First().ProcessName);
        Assert.Equal("Ctrl+C", report.TopShortcuts.First().Combo);
        Assert.False(string.IsNullOrWhiteSpace(report.PetCommentary));

        // Export & Clear
        string exportPath = Path.Combine(_tempDir, "export.json");
        Assert.True(repo.ExportAllToJson(exportPath));
        Assert.True(File.Exists(exportPath));

        Assert.True(repo.ClearAllData());
        Assert.Empty(repo.GetDailySummaries(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void SqliteRepository_CorruptDatabase_BacksUpAndRecovers()
    {
        string dbPath = Path.Combine(_tempDir, "corrupt_stats.db");
        File.WriteAllText(dbPath, "THIS IS NOT A VALID SQLITE DATABASE HEADER");

        using var repo = new SqliteStatsRepository(dbPath);
        var status = repo.Open();

        Assert.Equal(StatsRepositoryOpenStatus.CorruptRecovered, status);
        Assert.True(repo.IsReady);
        Assert.NotNull(repo.LastCorruptBackupPath);
        Assert.True(File.Exists(repo.LastCorruptBackupPath));
    }

    [Fact]
    public void ActivityStatsSettings_NormalizesExcludedProcessesAndClampsIdle()
    {
        var settings = new ActivityStatsSettings
        {
            IdleThresholdSeconds = 5
        };
        Assert.Equal(ActivityStatsSettings.MinIdleThresholdSeconds, settings.IdleThresholdSeconds);

        Assert.True(settings.AddExcludedProcess("  Keepass  "));
        Assert.False(settings.AddExcludedProcess("keepass.exe"));
        Assert.True(settings.IsProcessExcluded("KeePass.EXE"));
        Assert.True(settings.RemoveExcludedProcess("keepass"));
        Assert.False(settings.IsProcessExcluded("keepass.exe"));
    }

    [Fact]
    public void MorningGreetingBuilder_ShowsOncePerDay_AndSummarizesYesterday()
    {
        var settings = new ActivityStatsSettings { EnableMorningGreeting = true };
        var today = new DateOnly(2026, 12, 23);

        Assert.True(MorningGreetingBuilder.ShouldShowToday(settings, today));
        MorningGreetingBuilder.MarkShownToday(settings, today);
        Assert.False(MorningGreetingBuilder.ShouldShowToday(settings, today));
        Assert.True(MorningGreetingBuilder.ShouldShowToday(settings, today.AddDays(1)));

        settings.EnableMorningGreeting = false;
        Assert.False(MorningGreetingBuilder.ShouldShowToday(settings, today.AddDays(1)));

        string dbPath = Path.Combine(_tempDir, "morning.db");
        using var repo = new SqliteStatsRepository(dbPath);
        Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

        var agg = new ActivityStatsAggregator();
        var yesterday = new DateTime(2026, 12, 22, 15, 0, 0);
        agg.RecordForegroundSeconds("code.exe", "Visual Studio Code", 3600, yesterday);
        agg.RecordKeyDown(0x41, yesterday);
        agg.RecordMouseClick(MouseClickKind.Left, yesterday);
        Assert.True(repo.FlushDelta(agg.DrainDelta()));

        var summary = MorningGreetingBuilder.Build(repo, new DateTime(2026, 12, 23, 9, 0, 0));
        Assert.True(summary.HasYesterdayData);
        Assert.Equal(3600, summary.YesterdayActiveSeconds);
        Assert.Equal(1, summary.YesterdayKeyPresses);
        Assert.Equal(1, summary.YesterdayClicks);
        Assert.Equal("Visual Studio Code", summary.YesterdayTopApp);
        Assert.Contains("早安", summary.GreetingTitle);
    }

    [Fact]
    public void HiddenReminderPolicy_RemindsOnlyInDaytimeAfterDelayAndOncePerDay()
    {
        var settings = new ActivityStatsSettings
        {
            EnableHiddenReminder = true,
            HiddenReminderDelayMinutes = 120,
            HiddenReminderDayStartHour = 8,
            HiddenReminderDayEndHour = 20
        };

        // User hides at 22:30 before closing laptop lid
        DateTime hiddenSince = new(2026, 12, 22, 22, 30, 0);

        // Late night (01:00, hidden 2.5h) -> nighttime, must NOT remind
        Assert.False(HiddenReminderPolicy.ShouldRemind(settings, true, hiddenSince, new DateTime(2026, 12, 23, 1, 0, 0)));

        // Early morning before 08:00 (07:59) -> still nighttime, must NOT remind
        Assert.False(HiddenReminderPolicy.ShouldRemind(settings, true, hiddenSince, new DateTime(2026, 12, 23, 7, 59, 0)));

        // Morning 09:00 (hidden 10.5h, daytime) -> SHOULD remind
        DateTime morningWake = new(2026, 12, 23, 9, 0, 0);
        Assert.True(HiddenReminderPolicy.ShouldRemind(settings, true, hiddenSince, morningWake));

        // After marking reminded today -> must NOT remind again same day
        HiddenReminderPolicy.MarkRemindedToday(settings, DateOnly.FromDateTime(morningWake));
        Assert.False(HiddenReminderPolicy.ShouldRemind(settings, true, hiddenSince, new DateTime(2026, 12, 23, 14, 0, 0)));

        // Next morning -> SHOULD remind again
        Assert.True(HiddenReminderPolicy.ShouldRemind(settings, true, hiddenSince, new DateTime(2026, 12, 24, 9, 0, 0)));

        // Daytime hide for only 45 min (< 120 min) -> must NOT remind
        Assert.False(HiddenReminderPolicy.ShouldRemind(
            settings,
            true,
            new DateTime(2026, 12, 24, 10, 0, 0),
            new DateTime(2026, 12, 24, 10, 45, 0)));

        // Evening 20:00 (boundary) -> nighttime, must NOT remind
        Assert.False(HiddenReminderPolicy.ShouldRemind(settings, true, hiddenSince, new DateTime(2026, 12, 24, 20, 0, 0)));

        // Disabled -> must NOT remind
        settings.EnableHiddenReminder = false;
        Assert.False(HiddenReminderPolicy.ShouldRemind(settings, true, hiddenSince, new DateTime(2026, 12, 24, 11, 0, 0)));
    }
}
