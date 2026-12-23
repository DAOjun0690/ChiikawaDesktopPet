// src/ChiikawaDesktopPet.Wpf.Tests/ActivityPhase2WpfTests.cs
using System;
using System.IO;
using System.Threading;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Core.Stats;
using ChiikawaDesktopPet.Wpf;
using ChiikawaDesktopPet.Wpf.Stats;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public sealed class ActivityPhase2WpfTests : IDisposable
{
    private readonly string _tempDir;

    public ActivityPhase2WpfTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ChiikawaPhase2WpfTests_{Guid.NewGuid():N}");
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
            // Ignore temp cleanup
        }
    }

    private sealed class FakeSystemActivityProbe : ISystemActivityProbe
    {
        public string ProcessName { get; set; } = "code.exe";
        public string DisplayName { get; set; } = "Visual Studio Code";
        public double IdleSeconds { get; set; }
        public bool Fullscreen { get; set; }
        public bool AudioPlaying { get; set; }

        public bool TryGetForegroundApp(out string processName, out string displayName)
        {
            processName = ProcessName;
            displayName = DisplayName;
            return !string.IsNullOrEmpty(ProcessName);
        }

        public double GetSystemIdleSeconds() => IdleSeconds;
        public bool IsFullscreenActive() => Fullscreen;
        public bool IsMediaAudioPlaying() => AudioPlaying;
    }

    [Fact]
    public void ReportShareCard_YearlyReport_ExportsValidHighDpiPng()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "yearly_png.db");
            using var repo = new SqliteStatsRepository(dbPath);
            Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

            var agg = new ActivityStatsAggregator();
            agg.RecordForegroundSeconds("code.exe", "VS Code", 3600, new DateTime(2026, 3, 12, 10, 0, 0));
            agg.RecordForegroundSeconds("chrome.exe", "Chrome", 5400, new DateTime(2026, 12, 23, 14, 0, 0));
            agg.RecordKeyDown(0x41, new DateTime(2026, 12, 23, 14, 0, 0));
            Assert.True(repo.FlushDelta(agg.DrainDelta()));

            var report = ActivityReportBuilder.Build(repo, ReportPeriodKind.Yearly, new DateOnly(2026, 12, 23));
            string pngPath = Path.Combine(_tempDir, "yearly.png");

            ReportShareCardControl.ExportReportToPng(report, pngPath);

            Assert.True(File.Exists(pngPath));
            byte[] bytes = File.ReadAllBytes(pngPath);
            Assert.True(bytes.Length > 2048);
            Assert.Equal(0x89, bytes[0]);
            Assert.Equal(0x50, bytes[1]);
            Assert.Equal(0x4E, bytes[2]);
            Assert.Equal(0x47, bytes[3]);
        });
    }

    [Fact]
    public void PetNoticeWindow_RendersAndClosesForReminderAchievementAndWrapUp()
    {
        RunOnStaThread(() =>
        {
            var reminder = new ReminderNotification(
                ReminderKind.EyeCare,
                "20-20-20 護眼時間",
                "看看遠方 20 秒放鬆眼睛！",
                null,
                "chiikawa",
                "吉伊卡哇",
                "sparkle");
            var w1 = PetNoticeWindow.CreateForReminder(reminder, () => { }, () => { }, 0);
            w1.Show();
            w1.Close();

            var achievement = AchievementCatalog.All[0];
            var w2 = PetNoticeWindow.CreateForAchievement(achievement, () => { }, 0);
            w2.Show();
            w2.Close();

            var wrapUp = new EveningWrapUpSummary(
                new DateOnly(2026, 12, 25),
                "🎄 聖誕節快樂 · 今日收工！",
                "2026/12/25 · 晚間回顧",
                7200,
                4200,
                900,
                "VS Code",
                15,
                5,
                1,
                "chiikawa",
                "吉伊卡哇",
                "辛苦啦！",
                HolidayCatalog.GetHoliday(new DateOnly(2026, 12, 25)));
            var w3 = PetNoticeWindow.CreateForEveningWrapUp(wrapUp, () => { }, 0);
            w3.Show();
            w3.Close();
        });
    }

    [Fact]
    public void Coordinator_TriggersAppQuotaEveningWrapUpAndAchievement_RespectsBossKey()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "coord_p2.db");
            var settings = new ActivityStatsSettings { IsEnabled = true, IdleThresholdSeconds = 60 };
            settings.HealthReminders.EnableSedentaryReminder = false;
            settings.HealthReminders.EnableEyeCareReminder = false;
            settings.HealthReminders.EnableLateNightReminder = false;
            settings.HealthReminders.EnableEveningWrapUp = true;
            settings.HealthReminders.EveningWrapUpHour = 21;
            settings.HealthReminders.SetAppQuota("code.exe", 1); // 60s daily limit

            var probe = new FakeSystemActivityProbe { ProcessName = "code.exe", DisplayName = "VS Code" };
            var fixedNow = new DateTime(2026, 12, 25, 21, 5, 0); // Christmas evening

            using var kb = new GlobalKeyboardHook();
            using var mouse = new GlobalMouseHook();
            using var coordinator = new ActivityTrackingCoordinator(
                settings, kb, mouse, dbPath, probe, () => fixedNow);

            ReminderNotification? triggeredReminder = null;
            AchievementDefinition? unlockedAchievement = null;
            bool wrapUpFired = false;

            coordinator.ReminderTriggered += r => triggeredReminder = r;
            coordinator.AchievementUnlocked += a => unlockedAchievement = a;
            coordinator.EveningWrapUpDue += () =>
            {
                wrapUpFired = true;
                EveningWrapUpBuilder.MarkShownToday(settings.HealthReminders, DateOnly.FromDateTime(fixedNow));
            };

            Assert.Equal(StatsRepositoryOpenStatus.Ready, coordinator.Initialize());
            coordinator.Start();

            // Accumulate 60 seconds of VS Code -> triggers app quota & evening wrap-up
            for (int i = 0; i < 60; i++)
            {
                coordinator.SampleForegroundTick();
            }

            Assert.NotNull(triggeredReminder);
            Assert.Equal(ReminderKind.AppQuota, triggeredReminder!.Kind);
            Assert.Equal("code.exe", triggeredReminder.ProcessName);
            Assert.True(wrapUpFired);

            // Flushing evaluates achievements -> holiday_visitor unlocks on Christmas with active seconds > 0
            Assert.True(coordinator.Flush());
            Assert.NotNull(unlockedAchievement);
            Assert.Equal("holiday_visitor", unlockedAchievement!.Id);

            // Boss key suppresses reminders and pauses tracking
            triggeredReminder = null;
            coordinator.EnterBossKeyPause();
            coordinator.SampleForegroundTick();
            Assert.Null(triggeredReminder);
        });
    }

    [Fact]
    public void CharacterWindow_TryShowReaction_PreservesCustomTextAndRespectsStateGuards()
    {
        RunOnStaThread(() =>
        {
            var window = new CharacterWindow("chiikawa", 1);
            int profileChangedCount = 0;
            window.ProfileChanged += () => profileChangedCount++;

            try
            {
                window.Opacity = 0;
                window.Show();

                // Save custom text while hidden (do not show persistent bubble)
                window.SetCustomText("我的自訂文字");
                window.HideSpeechBubble();
                profileChangedCount = 0;

                // Show temporary reaction -> must NOT alter custom text or fire ProfileChanged
                Assert.True(window.TryShowReaction("起來喝口水喔！", 5000));
                Assert.True(window.IsShowingTemporaryReaction);
                Assert.Equal("我的自訂文字", window.CurrentDialogueText);
                Assert.Equal(0, profileChangedCount);

                // Boss Key hide clears temporary reaction cleanly
                window.HidePet();
                Assert.False(window.IsShowingTemporaryReaction);
                Assert.False(window.TryShowReaction("隱藏時不該顯示", 5000));

                // AlwaysShowBubble blocks temporary reaction
                window.ShowPet();
                window.SetAlwaysShowBubble(true);
                Assert.False(window.TryShowReaction("不該覆蓋常駐氣泡", 5000));
                Assert.False(window.IsShowingTemporaryReaction);
                Assert.Equal("我的自訂文字", window.CurrentDialogueText);
            }
            finally
            {
                window.Shutdown();
            }
        });
    }

    [Fact]
    public void StatsDashboardWindow_Phase2TabsAndControls_InitializeCleanly()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "dash_p2.db");
            var settings = new ActivityStatsSettings();
            using var kb = new GlobalKeyboardHook();
            using var mouse = new GlobalMouseHook();
            using var coordinator = new ActivityTrackingCoordinator(
                settings, kb, mouse, dbPath, new FakeSystemActivityProbe());
            Assert.Equal(StatsRepositoryOpenStatus.Ready, coordinator.Initialize());

            var window = new StatsDashboardWindow(
                coordinator,
                () => { },
                previewMorningGreeting: () => { },
                previewEveningWrapUp: () => { },
                previewPetReaction: () => { });
            window.SelectTab(4); // Achievements tab
            window.RefreshAllViews();
            window.SelectTab(3); // Reports tab
            window.RefreshAllViews();
            window.Close();
        });
    }

    [Fact]
    public void PetAvatarLoader_LoadsFrozenIconFromPackedZipArchive()
    {
        RunOnStaThread(() =>
        {
            string baseDir = Path.Combine(_tempDir, "avatar_zip_test");
            string assetsDir = Path.Combine(baseDir, "assets");
            Directory.CreateDirectory(assetsDir);

            // Minimal valid 1x1 transparent PNG
            byte[] png1x1 = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

            string zipPath = Path.Combine(assetsDir, "chiikawa.zip");
            using (var fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write))
            using (var archive = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("icons/icon.png");
                using var es = entry.Open();
                es.Write(png1x1, 0, png1x1.Length);
            }

            PetAvatarLoader.ClearThreadCache();
            var bmp = PetAvatarLoader.TryLoad("chiikawa", decodePixelWidth: 64, baseDir: baseDir);
            Assert.NotNull(bmp);
            Assert.True(bmp!.IsFrozen);
            Assert.Equal(64, bmp.PixelWidth);

            // Path traversal attempt should not load
            var invalid = PetAvatarLoader.TryLoad("../chiikawa", decodePixelWidth: 64, baseDir: baseDir);
            Assert.Null(invalid);
        });
    }

    [Fact]
    public void ReportShareCardControl_YearlyDeepReport_ExportsCrispPng()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "yearly_card.db");
            using var repo = new SqliteStatsRepository(dbPath);
            Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

            var agg = new ActivityStatsAggregator();
            agg.RecordForegroundSeconds("code.exe", "VS Code", 7200, new DateTime(2026, 8, 12, 14, 0, 0));
            for (int i = 0; i < 40; i++)
            {
                agg.RecordKeyDown(0x41, new DateTime(2026, 8, 12, 14, 0, 0));
            }
            Assert.True(repo.FlushDelta(agg.DrainDelta()));
            Assert.True(repo.TryUnlockAchievement("keys_1k", new DateTime(2026, 8, 12, 15, 0, 0, DateTimeKind.Utc)));

            var report = ActivityReportBuilder.Build(repo, ReportPeriodKind.Yearly, new DateOnly(2026, 12, 23));
            string pngPath = Path.Combine(_tempDir, "yearly_share.png");
            ReportShareCardControl.ExportReportToPng(report, pngPath);

            Assert.True(File.Exists(pngPath));
            Assert.True(new FileInfo(pngPath).Length > 5_000);
        });
    }

    [Fact]
    public void ActivityTrackingCoordinator_DailyMilestoneReached_FiresOnceAndSeedsOnRestart()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "daily_milestone.db");
            var settings = new ActivityStatsSettings();
            var now = new DateTime(2026, 12, 23, 14, 0, 0);

            using (var kb = new GlobalKeyboardHook())
            using (var mouse = new GlobalMouseHook())
            using (var coordinator = new ActivityTrackingCoordinator(
                settings, kb, mouse, dbPath, new FakeSystemActivityProbe(), () => now))
            {
                Assert.Equal(StatsRepositoryOpenStatus.Ready, coordinator.Initialize());

                var reached = new List<DailyMilestoneNotification>();
                coordinator.DailyMilestoneReached += m => reached.Add(m);

                // Seed 1,000 keys directly into DB and evaluate
                var agg = new ActivityStatsAggregator();
                for (int i = 0; i < 1_000; i++)
                {
                    agg.RecordKeyDown(0x41, now);
                }
                Assert.True(coordinator.Repository.FlushDelta(agg.DrainDelta()));

                coordinator.EvaluateDailyMilestones();
                Assert.Single(reached);
                Assert.Equal("daily_keys_1k", reached[0].Id);

                // Second evaluation does not repeat
                coordinator.EvaluateDailyMilestones();
                Assert.Single(reached);
            }

            // Restarting coordinator on the same DB seeds already-reached milestones -> no replay
            using (var kb2 = new GlobalKeyboardHook())
            using (var mouse2 = new GlobalMouseHook())
            using (var coordinator2 = new ActivityTrackingCoordinator(
                settings, kb2, mouse2, dbPath, new FakeSystemActivityProbe(), () => now.AddMinutes(5)))
            {
                Assert.Equal(StatsRepositoryOpenStatus.Ready, coordinator2.Initialize());
                var reachedAfterRestart = new List<DailyMilestoneNotification>();
                coordinator2.DailyMilestoneReached += m => reachedAfterRestart.Add(m);

                coordinator2.EvaluateDailyMilestones();
                Assert.Empty(reachedAfterRestart);
            }
        });
    }

    [Fact]
    public void TrendLineAndCategoryDonutCharts_RenderWithoutError()
    {
        RunOnStaThread(() =>
        {
            var today = new DateOnly(2026, 12, 23);
            var dailies = new List<DailySummaryRecord>
            {
                new(today.AddDays(-2), 3600, 1200, 400, 50, 10, 0, 80, 1000, 12.5),
                new(today, 5400, 2500, 700, 80, 20, 0, 120, 2000, 25.0)
            };

            var trend = new TrendLineChartControl { Width = 600, Height = 185 };
            trend.SetData(dailies, today.AddDays(-6), today, TrendMetricKind.ActiveMinutes);
            trend.Measure(new System.Windows.Size(600, 185));
            trend.Arrange(new System.Windows.Rect(0, 0, 600, 185));
            trend.UpdateLayout();

            var breakdown = AppCategoryCatalog.AggregateByCategory(new List<AppUsageRecord>
            {
                new("code.exe", "VS Code", 3600),
                new("chrome.exe", "Chrome", 1800)
            });

            var donut = new CategoryDonutChartControl { Width = 600, Height = 165 };
            donut.SetData(breakdown);
            donut.Measure(new System.Windows.Size(600, 165));
            donut.Arrange(new System.Windows.Rect(0, 0, 600, 165));
            donut.UpdateLayout();
        });
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? caught = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                caught = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (caught != null)
        {
            throw new Exception("STA test failed", caught);
        }
    }
}
