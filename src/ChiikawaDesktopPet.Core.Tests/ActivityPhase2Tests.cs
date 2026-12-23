// src/ChiikawaDesktopPet.Core.Tests/ActivityPhase2Tests.cs
using System;
using System.IO;
using System.Linq;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Core.Stats;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ChiikawaDesktopPet.Core.Tests;

public sealed class ActivityPhase2Tests : IDisposable
{
    private readonly string _tempDir;

    public ActivityPhase2Tests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ChiikawaPhase2Tests_{Guid.NewGuid():N}");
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
    public void ActivityReportBuilder_YearlyReport_AggregatesMonthlyStreakAndMostActiveDate()
    {
        string dbPath = Path.Combine(_tempDir, "yearly.db");
        using var repo = new SqliteStatsRepository(dbPath);
        Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

        var agg = new ActivityStatsAggregator();
        // 3 consecutive days in January, 1 bigger day in June
        agg.RecordForegroundSeconds("code.exe", "VS Code", 1800, new DateTime(2026, 1, 10, 10, 0, 0));
        agg.RecordForegroundSeconds("code.exe", "VS Code", 2400, new DateTime(2026, 1, 11, 10, 0, 0));
        agg.RecordForegroundSeconds("code.exe", "VS Code", 1200, new DateTime(2026, 1, 12, 10, 0, 0));
        agg.RecordForegroundSeconds("chrome.exe", "Chrome", 7200, new DateTime(2026, 6, 15, 14, 0, 0));
        agg.RecordKeyDown(0x41, new DateTime(2026, 6, 15, 14, 0, 0));
        // Previous year data for YoY delta
        agg.RecordForegroundSeconds("code.exe", "VS Code", 6300, new DateTime(2025, 12, 1, 10, 0, 0));
        Assert.True(repo.FlushDelta(agg.DrainDelta()));

        var report = ActivityReportBuilder.Build(repo, ReportPeriodKind.Yearly, new DateOnly(2026, 12, 23));

        Assert.Equal(ReportPeriodKind.Yearly, report.PeriodKind);
        Assert.Equal("2026 年度回顧", report.PeriodTitle);
        Assert.Equal(12600, report.TotalActiveSeconds);
        Assert.Equal(6300, report.PreviousActiveSeconds);
        Assert.Equal(100.0, report.ActiveSecondsChangePercent);
        Assert.Equal(4, report.ActiveDays);
        Assert.Equal(3, report.LongestStreakDays);
        Assert.Equal(new DateOnly(2026, 6, 15), report.MostActiveDate);
        Assert.Equal(7200, report.MostActiveDateSeconds);
        Assert.NotNull(report.MonthlyBreakdown);
        Assert.Equal(12, report.MonthlyBreakdown!.Count);
        Assert.Equal(5400, report.MonthlyBreakdown[0].ActiveSeconds); // Jan
        Assert.Equal(3, report.MonthlyBreakdown[0].ActiveDays);
        Assert.Equal(7200, report.MonthlyBreakdown[5].ActiveSeconds); // Jun
        Assert.Equal(0, report.MonthlyBreakdown[1].ActiveSeconds); // Feb
    }

    [Fact]
    public void HealthReminderEngine_SedentaryEyeCareLateNightAndAppQuota_WorkWithDndSnoozeAndDismiss()
    {
        var engine = new HealthReminderEngine();
        var settings = new HealthReminderSettings
        {
            EnableSedentaryReminder = true,
            SedentaryIntervalMinutes = 60,
            EnableEyeCareReminder = true,
            EyeCareIntervalMinutes = 20,
            EnableLateNightReminder = true,
            LateNightStartHour = 23,
            LateNightRepeatMinutes = 60,
            SuppressInFullscreen = true
        };
        settings.SetAppQuota("game.exe", 30);

        var t = new DateTime(2026, 12, 23, 22, 0, 0);

        // Fullscreen DND suppresses reminders even after threshold elapsed
        var suppressed = engine.EvaluateTick(settings, new HealthReminderTickInput(
            t, SystemIdleSeconds: 0, IdleThresholdSeconds: 300,
            IsFullscreenActive: true, IsSuppressedByLifecycle: false,
            ForegroundProcessName: "game.exe", ForegroundDisplayName: "My Game",
            ForegroundAppTodaySeconds: 1800, ElapsedSeconds: 1200));
        Assert.Empty(suppressed);

        // Exiting fullscreen releases eye-care + app quota notifications
        var released = engine.EvaluateTick(settings, new HealthReminderTickInput(
            t.AddSeconds(1), SystemIdleSeconds: 0, IdleThresholdSeconds: 300,
            IsFullscreenActive: false, IsSuppressedByLifecycle: false,
            ForegroundProcessName: "game.exe", ForegroundDisplayName: "My Game",
            ForegroundAppTodaySeconds: 1801, ElapsedSeconds: 1));
        Assert.Contains(released, r => r.Kind == ReminderKind.EyeCare);
        Assert.Contains(released, r => r.Kind == ReminderKind.AppQuota && r.ProcessName == "game.exe");

        // App quota should NOT spam again on next tick
        var next = engine.EvaluateTick(settings, new HealthReminderTickInput(
            t.AddSeconds(2), SystemIdleSeconds: 0, IdleThresholdSeconds: 300,
            IsFullscreenActive: false, IsSuppressedByLifecycle: false,
            ForegroundProcessName: "game.exe", ForegroundDisplayName: "My Game",
            ForegroundAppTodaySeconds: 1802, ElapsedSeconds: 1));
        Assert.DoesNotContain(next, r => r.Kind == ReminderKind.AppQuota);

        // Snoozing app quota re-arms it after snooze expires
        engine.Snooze(ReminderKind.AppQuota, "game.exe", t.AddSeconds(2), minutes: 15);
        var duringSnooze = engine.EvaluateTick(settings, new HealthReminderTickInput(
            t.AddMinutes(5), SystemIdleSeconds: 0, IdleThresholdSeconds: 300,
            IsFullscreenActive: false, IsSuppressedByLifecycle: false,
            ForegroundProcessName: "game.exe", ForegroundDisplayName: "My Game",
            ForegroundAppTodaySeconds: 2100, ElapsedSeconds: 1));
        Assert.DoesNotContain(duringSnooze, r => r.Kind == ReminderKind.AppQuota);

        var afterSnooze = engine.EvaluateTick(settings, new HealthReminderTickInput(
            t.AddMinutes(16), SystemIdleSeconds: 0, IdleThresholdSeconds: 300,
            IsFullscreenActive: false, IsSuppressedByLifecycle: false,
            ForegroundProcessName: "game.exe", ForegroundDisplayName: "My Game",
            ForegroundAppTodaySeconds: 2500, ElapsedSeconds: 1));
        Assert.Contains(afterSnooze, r => r.Kind == ReminderKind.AppQuota);

        // Late night fires at 23:05 and stops after DismissForToday
        var lateNightTime = new DateTime(2026, 12, 23, 23, 5, 0);
        var lateAlerts = engine.EvaluateTick(settings, new HealthReminderTickInput(
            lateNightTime, SystemIdleSeconds: 0, IdleThresholdSeconds: 300,
            IsFullscreenActive: false, IsSuppressedByLifecycle: false,
            ForegroundProcessName: "code.exe", ForegroundDisplayName: "VS Code",
            ForegroundAppTodaySeconds: 100, ElapsedSeconds: 1));
        Assert.Contains(lateAlerts, r => r.Kind == ReminderKind.LateNight);

        engine.DismissForToday(ReminderKind.LateNight, null, DateOnly.FromDateTime(lateNightTime));
        var dismissed = engine.EvaluateTick(settings, new HealthReminderTickInput(
            lateNightTime.AddHours(1), SystemIdleSeconds: 0, IdleThresholdSeconds: 300,
            IsFullscreenActive: false, IsSuppressedByLifecycle: false,
            ForegroundProcessName: "code.exe", ForegroundDisplayName: "VS Code",
            ForegroundAppTodaySeconds: 100, ElapsedSeconds: 1));
        Assert.DoesNotContain(dismissed, r => r.Kind == ReminderKind.LateNight);
    }

    [Fact]
    public void HealthReminderEngine_ResetsContinuousTimersAfterIdleBreak_AndPrioritizesSedentary()
    {
        var engine = new HealthReminderEngine();
        var settings = new HealthReminderSettings
        {
            SedentaryIntervalMinutes = 60,
            EyeCareIntervalMinutes = 20
        };
        var t = new DateTime(2026, 12, 23, 10, 0, 0);

        engine.EvaluateTick(settings, new HealthReminderTickInput(t, 0, 300, false, false, null, null, 0, 1000));
        Assert.Equal(1000, engine.SedentaryActiveSeconds);

        // Idle >= threshold resets both continuous timers
        engine.EvaluateTick(settings, new HealthReminderTickInput(t.AddSeconds(1), 300, 300, false, false, null, null, 0, 1));
        Assert.Equal(0, engine.SedentaryActiveSeconds);
        Assert.Equal(0, engine.EyeCareActiveSeconds);

        // Hitting 3600s in one jump triggers Sedentary and suppresses duplicate EyeCare on the same tick
        var alerts = engine.EvaluateTick(settings, new HealthReminderTickInput(t.AddSeconds(2), 0, 300, false, false, null, null, 0, 3600));
        Assert.Single(alerts);
        Assert.Equal(ReminderKind.Sedentary, alerts[0].Kind);
        Assert.Equal(0, engine.EyeCareActiveSeconds);
    }

    [Fact]
    public void SqliteRepository_MigratesV1SchemaToV2AndPersistsAchievements()
    {
        string dbPath = Path.Combine(_tempDir, "legacy_v1.db");
        using (var conn = new SqliteConnection($"Data Source={dbPath};Pooling=False"))
        {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE daily_summary (
                    date TEXT PRIMARY KEY,
                    active_seconds INTEGER NOT NULL DEFAULT 0,
                    key_presses INTEGER NOT NULL DEFAULT 0,
                    left_clicks INTEGER NOT NULL DEFAULT 0,
                    right_clicks INTEGER NOT NULL DEFAULT 0,
                    middle_clicks INTEGER NOT NULL DEFAULT 0,
                    other_clicks INTEGER NOT NULL DEFAULT 0,
                    wheel_scrolls INTEGER NOT NULL DEFAULT 0,
                    mouse_distance_px REAL NOT NULL DEFAULT 0,
                    mouse_distance_m REAL NOT NULL DEFAULT 0
                );
                CREATE TABLE hourly_activity (date TEXT NOT NULL, hour INTEGER NOT NULL, active_seconds INTEGER NOT NULL DEFAULT 0, key_presses INTEGER NOT NULL DEFAULT 0, mouse_clicks INTEGER NOT NULL DEFAULT 0, PRIMARY KEY (date, hour));
                CREATE TABLE app_usage (date TEXT NOT NULL, process_name TEXT NOT NULL, display_name TEXT NOT NULL, active_seconds INTEGER NOT NULL DEFAULT 0, PRIMARY KEY (date, process_name));
                CREATE TABLE key_counts (date TEXT NOT NULL, vk_code INTEGER NOT NULL, press_count INTEGER NOT NULL DEFAULT 0, PRIMARY KEY (date, vk_code));
                CREATE TABLE shortcut_counts (date TEXT NOT NULL, combo TEXT NOT NULL, press_count INTEGER NOT NULL DEFAULT 0, PRIMARY KEY (date, combo));
                CREATE TABLE schema_meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
                INSERT INTO schema_meta (key, value) VALUES ('schema_version', '1');
                INSERT INTO daily_summary (date, active_seconds, key_presses) VALUES ('2026-12-21', 600, 500);
                INSERT INTO daily_summary (date, active_seconds, key_presses) VALUES ('2026-12-22', 600, 400);
                INSERT INTO daily_summary (date, active_seconds, key_presses) VALUES ('2026-12-23', 600, 300);
                INSERT INTO hourly_activity (date, hour, active_seconds) VALUES ('2026-12-23', 2, 120);
                """;
            cmd.ExecuteNonQuery();
        }

        using var repo = new SqliteStatsRepository(dbPath);
        Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

        var totals = repo.GetLifetimeTotals(new DateOnly(2026, 12, 23));
        Assert.Equal(1200, totals.TotalKeyPresses);
        Assert.Equal(3, totals.CurrentStreakDays);
        Assert.Equal(3, totals.LongestStreakDays);
        Assert.True(totals.HasLateNightActivity);

        var unlocked = AchievementCatalog.EvaluateNewlyUnlocked(totals, repo.GetUnlockedAchievementIds(), isHolidayToday: true);
        Assert.Contains(unlocked, a => a.Id == "keys_1k");
        Assert.Contains(unlocked, a => a.Id == "streak_3d");
        Assert.Contains(unlocked, a => a.Id == "night_owl");
        Assert.Contains(unlocked, a => a.Id == "holiday_visitor");

        Assert.True(repo.TryUnlockAchievement("keys_1k", DateTime.UtcNow));
        Assert.False(repo.TryUnlockAchievement("keys_1k", DateTime.UtcNow)); // idempotent
        Assert.Contains("keys_1k", repo.GetUnlockedAchievementIds());
    }

    [Fact]
    public void HolidayCatalog_DetectsSolarAndLunarHolidays()
    {
        Assert.Equal("christmas", HolidayCatalog.GetHoliday(new DateOnly(2026, 12, 25))?.Id);
        Assert.Equal("new_year", HolidayCatalog.GetHoliday(new DateOnly(2026, 1, 1))?.Id);
        // 2026 Lunar New Year (正月初一) is 2026-02-17, Eve (除夕) is 2026-02-16
        Assert.Equal("lunar_new_year_eve", HolidayCatalog.GetHoliday(new DateOnly(2026, 2, 16))?.Id);
        Assert.Equal("lunar_new_year", HolidayCatalog.GetHoliday(new DateOnly(2026, 2, 17))?.Id);
        // Mid-Autumn 2026 (八月十五) is 2026-09-25
        Assert.Equal("mid_autumn", HolidayCatalog.GetHoliday(new DateOnly(2026, 9, 25))?.Id);
    }

    [Fact]
    public void EveningWrapUpBuilder_RespectsHourOncePerDayAndIncludesHoliday()
    {
        var settings = new HealthReminderSettings { EnableEveningWrapUp = true, EveningWrapUpHour = 21 };
        Assert.False(EveningWrapUpBuilder.ShouldShowNow(settings, new DateTime(2026, 12, 25, 20, 59, 0), hasTodayActivity: true));
        Assert.False(EveningWrapUpBuilder.ShouldShowNow(settings, new DateTime(2026, 12, 25, 21, 5, 0), hasTodayActivity: false));
        Assert.True(EveningWrapUpBuilder.ShouldShowNow(settings, new DateTime(2026, 12, 25, 21, 5, 0), hasTodayActivity: true));

        EveningWrapUpBuilder.MarkShownToday(settings, new DateOnly(2026, 12, 25));
        Assert.False(EveningWrapUpBuilder.ShouldShowNow(settings, new DateTime(2026, 12, 25, 22, 0, 0), hasTodayActivity: true));

        string dbPath = Path.Combine(_tempDir, "wrapup.db");
        using var repo = new SqliteStatsRepository(dbPath);
        Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

        var agg = new ActivityStatsAggregator();
        agg.RecordForegroundSeconds("code.exe", "VS Code", 1800, new DateTime(2026, 12, 25, 19, 0, 0));
        agg.RecordKeyDown(0x41, new DateTime(2026, 12, 25, 19, 0, 0));
        Assert.True(repo.FlushDelta(agg.DrainDelta()));

        var summary = EveningWrapUpBuilder.Build(repo, new DateTime(2026, 12, 25, 21, 30, 0), includeHolidays: true, newlyUnlockedCount: 2);
        Assert.NotNull(summary.Holiday);
        Assert.Equal("christmas", summary.Holiday!.Id);
        Assert.Contains("聖誕節", summary.Title);
        Assert.Contains("2 個成就", summary.PetMessage);
    }

    [Fact]
    public void HealthReminderSettings_NormalizesQuotasAndClampsValues()
    {
        var s = new HealthReminderSettings
        {
            SedentaryIntervalMinutes = 1,
            EyeCareIntervalMinutes = 999,
            LateNightStartHour = 10,
            EveningWrapUpHour = 5
        };
        Assert.Equal(15, s.SedentaryIntervalMinutes);
        Assert.Equal(120, s.EyeCareIntervalMinutes);
        Assert.Equal(20, s.LateNightStartHour);
        Assert.Equal(17, s.EveningWrapUpHour);

        Assert.True(s.SetAppQuota("  Chrome  ", 90));
        Assert.False(s.SetAppQuota("chrome.exe", 90));
        Assert.Equal(90, s.FindAppQuota("CHROME.EXE")?.DailyLimitMinutes);
        Assert.True(s.SetAppQuota("chrome", 120));
        Assert.Equal(120, s.FindAppQuota("chrome.exe")?.DailyLimitMinutes);
        Assert.True(s.RemoveAppQuota("chrome"));
        Assert.Null(s.FindAppQuota("chrome.exe"));
    }
}
