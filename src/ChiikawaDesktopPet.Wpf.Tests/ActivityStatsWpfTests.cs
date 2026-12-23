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
