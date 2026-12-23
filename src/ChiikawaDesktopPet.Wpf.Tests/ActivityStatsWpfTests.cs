// src/ChiikawaDesktopPet.Wpf.Tests/ActivityStatsWpfTests.cs
using System;
using System.IO;
using System.Linq;
using System.Threading;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Core.Stats;
using ChiikawaDesktopPet.Wpf.Stats;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public sealed class ActivityStatsWpfTests : IDisposable
{
    private readonly string _tempDir;

    public ActivityStatsWpfTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ChiikawaStatsWpfTests_{Guid.NewGuid():N}");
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
    public void Coordinator_RespectsIdleFullscreenAudioExcludedAndBossKey()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "coord.db");
            var settings = new ActivityStatsSettings
            {
                IsEnabled = true,
                IdleThresholdSeconds = 60,
                IgnoreIdleOnFullscreen = true,
                IgnoreIdleOnAudioPlayback = true
            };
            settings.AddExcludedProcess("keepass.exe");

            var probe = new FakeSystemActivityProbe();
            var fixedNow = new DateTime(2026, 12, 23, 16, 0, 0);

            using var kb = new GlobalKeyboardHook();
            using var mouse = new GlobalMouseHook();
            using var coordinator = new ActivityTrackingCoordinator(
                settings, kb, mouse, dbPath, probe, () => fixedNow);

            Assert.Equal(StatsRepositoryOpenStatus.Ready, coordinator.Initialize());
            coordinator.Start();

            // 1. Active normal app -> counts 1s
            probe.IdleSeconds = 0;
            coordinator.SampleForegroundTick();

            // 2. Idle with no fullscreen/audio -> does NOT count
            probe.IdleSeconds = 120;
            probe.Fullscreen = false;
            probe.AudioPlaying = false;
            coordinator.SampleForegroundTick();

            // 3. Idle WITH fullscreen -> counts 1s
            probe.Fullscreen = true;
            coordinator.SampleForegroundTick();

            // 4. Idle WITH audio playback -> counts 1s
            probe.Fullscreen = false;
            probe.AudioPlaying = true;
            coordinator.SampleForegroundTick();

            // 5. Excluded app -> does NOT count
            probe.IdleSeconds = 0;
            probe.ProcessName = "keepass.exe";
            probe.DisplayName = "KeePass";
            coordinator.SampleForegroundTick();

            // 6. Boss Key pauses tracking & flushes
            probe.ProcessName = "code.exe";
            probe.DisplayName = "Visual Studio Code";
            coordinator.EnterBossKeyPause();
            Assert.False(coordinator.IsTrackingActive);
            coordinator.SampleForegroundTick(); // ignored while hidden

            // Verify flushed data: exactly 3 seconds for code.exe
            var apps = coordinator.Repository.GetAppUsage(new DateOnly(2026, 12, 23), new DateOnly(2026, 12, 23));
            Assert.Single(apps);
            Assert.Equal("code.exe", apps[0].ProcessName);
            Assert.Equal(3, apps[0].ActiveSeconds);

            // 7. Exit Boss Key resumes tracking
            coordinator.ExitBossKeyPause();
            Assert.True(coordinator.IsTrackingActive);
            coordinator.SampleForegroundTick();
            coordinator.Flush();

            apps = coordinator.Repository.GetAppUsage(new DateOnly(2026, 12, 23), new DateOnly(2026, 12, 23));
            Assert.Equal(4, apps[0].ActiveSeconds);
        });
    }

    [Fact]
    public void ReportShareCard_ExportsValidHighDpiPng()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "png.db");
            using var repo = new SqliteStatsRepository(dbPath);
            Assert.Equal(StatsRepositoryOpenStatus.Ready, repo.Open());

            var agg = new ActivityStatsAggregator();
            var now = new DateTime(2026, 12, 23, 11, 0, 0);
            agg.RecordForegroundSeconds("code.exe", "Visual Studio Code", 3600, now);
            agg.RecordKeyDown(VirtualKeyCatalog.VkLControl, now);
            agg.RecordKeyDown(0x53, now);
            agg.RecordKeyUp(0x53);
            agg.RecordKeyUp(VirtualKeyCatalog.VkLControl);
            agg.RecordMouseClick(MouseClickKind.Left, now);
            Assert.True(repo.FlushDelta(agg.DrainDelta()));

            var report = ActivityReportBuilder.Build(repo, ReportPeriodKind.Daily, new DateOnly(2026, 12, 23));
            string pngPath = Path.Combine(_tempDir, "report.png");

            ReportShareCardControl.ExportReportToPng(report, pngPath);

            Assert.True(File.Exists(pngPath));
            byte[] bytes = File.ReadAllBytes(pngPath);
            Assert.True(bytes.Length > 1024);
            // Verify PNG signature: 89 50 4E 47 0D 0A 1A 0A
            Assert.Equal(0x89, bytes[0]);
            Assert.Equal(0x50, bytes[1]);
            Assert.Equal(0x4E, bytes[2]);
            Assert.Equal(0x47, bytes[3]);
        });
    }

    [Fact]
    public void StatsDashboardWindow_InitializesAndRefreshesCleanly()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "ui.db");
            var settings = new ActivityStatsSettings();
            using var kb = new GlobalKeyboardHook();
            using var mouse = new GlobalMouseHook();
            using var coordinator = new ActivityTrackingCoordinator(
                settings, kb, mouse, dbPath, new FakeSystemActivityProbe());
            Assert.Equal(StatsRepositoryOpenStatus.Ready, coordinator.Initialize());

            var window = new StatsDashboardWindow(coordinator, () => { });
            window.RefreshAllViews();
            window.Close();
        });
    }

    private sealed class InMemoryStartupRegistryStore : IStartupRegistryStore
    {
        public string? StoredValue { get; private set; }
        public string? GetValue(string name) => StoredValue;
        public void SetValue(string name, string value) => StoredValue = value;
        public void DeleteValue(string name) => StoredValue = null;
    }

    [Fact]
    public void WindowsStartupManager_WritesRemovesAndSyncsMovedExecutablePath()
    {
        var store = new InMemoryStartupRegistryStore();
        string currentExe = @"D:\Apps\ChiikawaDesktopPet\ChiikawaDesktopPet.exe";
        var manager = new WindowsStartupManager(store, () => currentExe);

        Assert.False(manager.IsEnabled());
        Assert.True(manager.SetEnabled(true, out string? err));
        Assert.Null(err);
        Assert.True(manager.IsEnabled());
        Assert.Equal($"\"{currentExe}\" --autostart", store.StoredValue);
        Assert.True(WindowsStartupManager.IsLaunchedFromAutoStart(new[] { "--autostart" }));
        Assert.False(WindowsStartupManager.IsLaunchedFromAutoStart(Array.Empty<string>()));

        // Simulate portable folder moved
        currentExe = @"E:\Portable\ChiikawaDesktopPet.exe";
        manager.SyncExecutablePathIfEnabled();
        Assert.Equal($"\"{currentExe}\" --autostart", store.StoredValue);

        Assert.True(manager.SetEnabled(false, out err));
        Assert.Null(err);
        Assert.False(manager.IsEnabled());
        Assert.Null(store.StoredValue);
    }

    [Fact]
    public void MorningGreetingWindow_RendersAndClosesCleanlyOnStaThread()
    {
        RunOnStaThread(() =>
        {
            var summary = new MorningGreetingSummary(
                new DateOnly(2026, 12, 23),
                new DateOnly(2026, 12, 22),
                "早安！新的一天開始了",
                "昨日（12/22）活動回顧",
                HasYesterdayData: true,
                YesterdayActiveSeconds: 5400,
                YesterdayKeyPresses: 3200,
                YesterdayClicks: 850,
                YesterdayTopApp: "Visual Studio Code",
                PetSpeakerId: "chiikawa",
                PetSpeakerName: "吉伊卡哇",
                PetMessage: "今天也加油喔！");

            var window = new MorningGreetingWindow(summary, () => { });
            window.Show();
            window.Close();
        });
    }

    [Fact]
    public void Coordinator_WhitelistAndBlacklist_FilterScreenTimeAndInputWhileKeepingHealthReminders()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "whitelist_coord.db");
            var settings = new ActivityStatsSettings
            {
                IsEnabled = true,
                FilterMode = AppFilterMode.Whitelist,
                IdleThresholdSeconds = 300
            };
            settings.HealthReminders.EnableSedentaryReminder = true;
            settings.HealthReminders.SedentaryIntervalMinutes = 15; // 900s
            settings.HealthReminders.EnableEyeCareReminder = false;
            settings.HealthReminders.EnableLateNightReminder = false;
            settings.HealthReminders.SetAppQuota("chrome.exe", 1);

            var probe = new FakeSystemActivityProbe { ProcessName = "code.exe", DisplayName = "VS Code" };
            var fixedNow = new DateTime(2026, 12, 23, 14, 0, 0);
            var triggeredReminders = new System.Collections.Generic.List<ReminderNotification>();

            using var kb = new GlobalKeyboardHook();
            using var mouse = new GlobalMouseHook();
            using var coordinator = new ActivityTrackingCoordinator(
                settings, kb, mouse, dbPath, probe, () => fixedNow);
            coordinator.ReminderTriggered += r => triggeredReminders.Add(r);

            Assert.Equal(StatsRepositoryOpenStatus.Ready, coordinator.Initialize());
            coordinator.Start();

            // 1. Empty whitelist strictly blocks screen time AND keyboard/mouse input
            coordinator.SampleForegroundTick();
            coordinator.OnKeyDown(0x41);
            coordinator.OnKeyUp(0x41);
            coordinator.OnMouseButtonDown(MouseClickKind.Left);
            coordinator.OnMouseWheel(1);
            coordinator.OnMouseMove(100, 100);
            coordinator.OnMouseMove(200, 100);
            coordinator.Flush();

            var today = new DateOnly(2026, 12, 23);
            Assert.Empty(coordinator.Repository.GetDailySummaries(today, today));

            // 2. Add code.exe to whitelist -> code.exe records, chrome.exe is blocked
            settings.AddWhitelistProcess("code.exe");
            coordinator.NotifyFilterSettingsChanged();

            probe.ProcessName = "code.exe";
            coordinator.SampleForegroundTick();
            coordinator.OnKeyDown(VirtualKeyCatalog.VkLControl);
            coordinator.OnKeyDown(0x43); // Ctrl+C
            coordinator.OnKeyUp(0x43);
            coordinator.OnMouseButtonDown(MouseClickKind.Left);
            coordinator.OnMouseWheel(2);
            coordinator.OnMouseMove(100, 100);
            coordinator.OnMouseMove(150, 100);

            // Switch to non-whitelisted app while Ctrl is still held, release Ctrl there, type & click
            probe.ProcessName = "chrome.exe";
            probe.DisplayName = "Chrome";
            coordinator.SampleForegroundTick();
            coordinator.OnKeyUp(VirtualKeyCatalog.VkLControl);
            coordinator.OnKeyDown(0x42);
            coordinator.OnKeyUp(0x42);
            coordinator.OnMouseButtonDown(MouseClickKind.Right);
            coordinator.OnMouseWheel(5);
            coordinator.OnMouseMove(300, 300);

            // Return to code.exe and press C -> must NOT trigger Ctrl+C because Ctrl was cleared
            probe.ProcessName = "code.exe";
            probe.DisplayName = "VS Code";
            coordinator.OnKeyDown(0x43);
            coordinator.OnKeyUp(0x43);
            coordinator.Flush();

            var summaries = coordinator.Repository.GetDailySummaries(today, today);
            Assert.Single(summaries);
            Assert.Equal(1, summaries[0].ActiveSeconds);
            Assert.Equal(3, summaries[0].KeyPresses); // LCtrl + C + C (no B from chrome)
            Assert.Equal(1, summaries[0].LeftClicks);
            Assert.Equal(0, summaries[0].RightClicks);
            Assert.Equal(2, summaries[0].WheelScrolls);
            Assert.True(summaries[0].MouseDistancePx > 0);

            var shortcuts = coordinator.Repository.GetShortcutCounts(today, today);
            Assert.Single(shortcuts);
            Assert.Equal("Ctrl+C", shortcuts[0].Combo);
            Assert.Equal(1, shortcuts[0].PressCount);

            // 3. Health reminders (sedentary) still fire outside whitelist, while chrome.exe quota does NOT fire
            probe.ProcessName = "chrome.exe";
            for (int i = 0; i < 900; i++)
            {
                fixedNow = fixedNow.AddSeconds(1);
                coordinator.SampleForegroundTick();
            }
            Assert.Contains(triggeredReminders, r => r.Kind == ReminderKind.Sedentary);
            Assert.DoesNotContain(triggeredReminders, r => r.Kind == ReminderKind.AppQuota);

            // 4. Blacklist mode also filters keyboard/mouse for excluded process
            settings.FilterMode = AppFilterMode.Blacklist;
            settings.AddExcludedProcess("keepass.exe");
            coordinator.NotifyFilterSettingsChanged();

            probe.ProcessName = "keepass.exe";
            coordinator.SampleForegroundTick();
            coordinator.OnKeyDown(0x44);
            coordinator.OnKeyUp(0x44);
            coordinator.OnMouseButtonDown(MouseClickKind.Middle);
            coordinator.Flush();

            summaries = coordinator.Repository.GetDailySummaries(today, today);
            Assert.Equal(3, summaries[0].KeyPresses);
            Assert.Equal(0, summaries[0].MiddleClicks);
        });
    }

    [Fact]
    public void StatsDashboardWindow_WhitelistMode_InitializesCleanly()
    {
        RunOnStaThread(() =>
        {
            string dbPath = Path.Combine(_tempDir, "dashboard_whitelist.db");
            var settings = new ActivityStatsSettings
            {
                IsEnabled = true,
                FilterMode = AppFilterMode.Whitelist
            };
            var probe = new FakeSystemActivityProbe();
            using var kb = new GlobalKeyboardHook();
            using var mouse = new GlobalMouseHook();
            using var coordinator = new ActivityTrackingCoordinator(
                settings, kb, mouse, dbPath, probe);
            Assert.Equal(StatsRepositoryOpenStatus.Ready, coordinator.Initialize());

            var window = new StatsDashboardWindow(coordinator, () => { });
            window.Show();
            window.RefreshAllViews();
            window.Close();
        });
    }

    [Fact]
    public void HiddenReminderWindow_RendersAndClosesCleanlyOnStaThread()
    {
        RunOnStaThread(() =>
        {
            bool unhid = false;
            var window = new HiddenReminderWindow(TimeSpan.FromHours(10.5), () => unhid = true);
            window.Show();
            window.Close();
            Assert.False(unhid);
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
