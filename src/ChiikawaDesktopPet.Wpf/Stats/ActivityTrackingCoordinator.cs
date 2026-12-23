// src/ChiikawaDesktopPet.Wpf/Stats/ActivityTrackingCoordinator.cs
using System;
using System.Collections.Generic;
using System.Windows.Threading;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Core.Stats;

namespace ChiikawaDesktopPet.Wpf.Stats;

/// <summary>
/// Coordinates keyboard/mouse hook aggregation, 1-second foreground app sampling,
/// periodic SQLite flushing, and lifecycle transitions (Boss Key, Suspend, Shutdown, Manual Pause).
/// </summary>
public sealed class ActivityTrackingCoordinator : IDisposable
{
    private const int SampleIntervalSeconds = 1;
    private const int FlushIntervalSeconds = 30;
    private const long MouseMoveFilterProbeIntervalMs = 200;

    private readonly ActivityStatsSettings _settings;
    private readonly GlobalKeyboardHook _keyboardHook;
    private readonly GlobalMouseHook _mouseHook;
    private readonly ISystemActivityProbe _probe;
    private readonly Func<DateTime> _nowProvider;
    private readonly Func<bool> _isBongoActivePredicate;

    private readonly ActivityStatsAggregator _aggregator = new();
    private readonly SqliteStatsRepository _repository;
    private readonly HealthReminderEngine _reminderEngine = new();
    private readonly DailyMilestoneTracker _dailyMilestoneTracker;
    private readonly Dictionary<string, long> _todayAppSeconds = new(StringComparer.OrdinalIgnoreCase);
    private DateOnly _todayDate;

    private DispatcherTimer? _sampleTimer;
    private DispatcherTimer? _flushTimer;

    private bool _isStarted;
    private bool _isManuallyPaused;
    private bool _isHiddenByBossKey;
    private bool _isSystemSuspended;
    private bool _isRestoringProfile;
    private bool _isShuttingDown;
    private bool _isDisposed;
    private int _newlyUnlockedTodayCount;
    private bool _lastInputFilterAllowed = true;
    private bool _hasInputFilterCache;
    private long _lastInputFilterProbeTickMs;

    public SqliteStatsRepository Repository => _repository;
    public ActivityStatsSettings Settings => _settings;
    public StatsRepositoryOpenStatus OpenStatus { get; private set; } = StatsRepositoryOpenStatus.Failed;
    public int NewlyUnlockedTodayCount => _newlyUnlockedTodayCount;

    public bool IsManuallyPaused => _isManuallyPaused;
    public bool IsHiddenByBossKey => _isHiddenByBossKey;
    public bool IsSystemSuspended => _isSystemSuspended;

    public bool IsTrackingActive =>
        !_isDisposed &&
        !_isShuttingDown &&
        _isStarted &&
        _settings.IsEnabled &&
        !_isManuallyPaused &&
        !_isHiddenByBossKey &&
        !_isSystemSuspended &&
        !_isRestoringProfile;

    public event Action? TrackingStateChanged;
    public event Action<ReminderNotification>? ReminderTriggered;
    public event Action<AchievementDefinition>? AchievementUnlocked;
    public event Action<DailyMilestoneNotification>? DailyMilestoneReached;
    public event Action? EveningWrapUpDue;

    public ActivityTrackingCoordinator(
        ActivityStatsSettings settings,
        GlobalKeyboardHook keyboardHook,
        GlobalMouseHook mouseHook,
        string? databasePath = null,
        ISystemActivityProbe? probe = null,
        Func<DateTime>? nowProvider = null,
        Func<bool>? isBongoActivePredicate = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _keyboardHook = keyboardHook ?? throw new ArgumentNullException(nameof(keyboardHook));
        _mouseHook = mouseHook ?? throw new ArgumentNullException(nameof(mouseHook));
        _probe = probe ?? new Win32SystemActivityProbe();
        _nowProvider = nowProvider ?? (() => DateTime.Now);
        _isBongoActivePredicate = isBongoActivePredicate ?? (() => false);
        _todayDate = DateOnly.FromDateTime(_nowProvider());
        _dailyMilestoneTracker = new DailyMilestoneTracker(_todayDate);

        string resolvedDbPath = string.IsNullOrWhiteSpace(databasePath)
            ? SettingsManager.GetStatsDatabasePath()
            : databasePath;
        _repository = new SqliteStatsRepository(resolvedDbPath);

        _keyboardHook.ShouldKeepAlive = () => IsTrackingActive;
        _mouseHook.ShouldKeepAlive = () => IsTrackingActive;

        _keyboardHook.KeyDown += OnKeyDown;
        _keyboardHook.KeyUp += OnKeyUp;
        _mouseHook.MouseMove += OnMouseMove;
        _mouseHook.MouseButtonDown += OnMouseButtonDown;
        _mouseHook.MouseWheel += OnMouseWheel;
    }

    public StatsRepositoryOpenStatus Initialize()
    {
        OpenStatus = _repository.Open();
        if (OpenStatus == StatsRepositoryOpenStatus.LockedOrIoError)
        {
            CrashLogger.Warn($"stats.db is locked or unreadable; stats writes disabled for this session. Path={_repository.DatabasePath}", "ActivityStats");
        }
        else if (OpenStatus == StatsRepositoryOpenStatus.CorruptRecovered)
        {
            CrashLogger.Warn($"Corrupt stats.db recovered. Backup={_repository.LastCorruptBackupPath}", "ActivityStats");
        }

        _todayDate = DateOnly.FromDateTime(_nowProvider());
        if (_repository.IsReady)
        {
            ReloadTodayAppSecondsCache(_todayDate);
            SeedDailyMilestonesForToday(_todayDate);
        }

        return OpenStatus;
    }

    public void SnoozeReminder(ReminderKind kind, string? processName, int minutes = 15) =>
        _reminderEngine.Snooze(kind, processName, _nowProvider(), minutes);

    public void DismissReminderForToday(ReminderKind kind, string? processName)
    {
        DateTime now = _nowProvider();
        _reminderEngine.DismissForToday(kind, processName, DateOnly.FromDateTime(now), now.Hour);
    }

    public bool ClearAllStatsData()
    {
        Flush();
        bool ok = _repository.ClearAllData();
        if (ok)
        {
            _todayAppSeconds.Clear();
            _newlyUnlockedTodayCount = 0;
            _reminderEngine.ResetAllTransientState();
            _dailyMilestoneTracker.Reset(DateOnly.FromDateTime(_nowProvider()));
        }
        return ok;
    }

    private void ReloadTodayAppSecondsCache(DateOnly date)
    {
        _todayAppSeconds.Clear();
        foreach (var app in _repository.GetAppUsage(date, date))
        {
            string normalized = ActivityStatsSettings.NormalizeProcessName(app.ProcessName);
            _todayAppSeconds[normalized] = app.ActiveSeconds;
        }
    }

    public void Start()
    {
        if (_isDisposed || _isShuttingDown) return;
        _isStarted = true;

        EnsureTimersCreated();
        SyncTrackingRuntimeState();
    }

    public void SetEnabled(bool enabled)
    {
        if (_settings.IsEnabled == enabled) return;
        _settings.IsEnabled = enabled;
        if (!enabled)
        {
            Flush();
            _aggregator.ResetTransientInputStates();
        }
        SyncTrackingRuntimeState();
    }

    public void SetManualPaused(bool paused)
    {
        if (_isManuallyPaused == paused) return;
        _isManuallyPaused = paused;
        if (paused)
        {
            Flush();
            _aggregator.ResetTransientInputStates();
        }
        SyncTrackingRuntimeState();
    }

    public void EnterBossKeyPause()
    {
        if (_isHiddenByBossKey) return;
        _isHiddenByBossKey = true;
        Flush();
        _aggregator.ResetTransientInputStates();
        SyncTrackingRuntimeState(forceStopHooksIfUnused: true);
    }

    public void ExitBossKeyPause()
    {
        if (!_isHiddenByBossKey) return;
        _isHiddenByBossKey = false;
        _aggregator.ResetTransientInputStates();
        SyncTrackingRuntimeState();
    }

    public void EnterSystemSuspend()
    {
        if (_isSystemSuspended) return;
        _isSystemSuspended = true;
        Flush();
        _aggregator.ResetTransientInputStates();
        _reminderEngine.ResetContinuousTimers();
        SyncTrackingRuntimeState(forceStopHooksIfUnused: true);
    }

    public void ExitSystemSuspend()
    {
        if (!_isSystemSuspended) return;
        _isSystemSuspended = false;
        _aggregator.ResetTransientInputStates();
        SyncTrackingRuntimeState();
    }

    public void BeginProfileRestore()
    {
        _isRestoringProfile = true;
        Flush();
        _aggregator.ResetTransientInputStates();
        SyncTrackingRuntimeState(forceStopHooksIfUnused: true);
    }

    public void EndProfileRestore()
    {
        _isRestoringProfile = false;
        _aggregator.ResetTransientInputStates();
        SyncTrackingRuntimeState();
    }

    public void PrepareForShutdown()
    {
        if (_isShuttingDown) return;
        _isShuttingDown = true;
        _sampleTimer?.Stop();
        _flushTimer?.Stop();
        Flush();
        _aggregator.ResetTransientInputStates();
    }

    /// <summary>
    /// Executes one foreground sampling tick. Exposed internally for deterministic unit tests.
    /// </summary>
    internal void SampleForegroundTick()
    {
        if (!IsTrackingActive) return;

        DateTime now = _nowProvider();
        DateOnly today = DateOnly.FromDateTime(now);
        if (today != _todayDate)
        {
            _todayDate = today;
            _todayAppSeconds.Clear();
            _newlyUnlockedTodayCount = 0;
            _dailyMilestoneTracker.Reset(today);
        }

        double idleSeconds = _probe.GetSystemIdleSeconds();
        bool isFullscreen = false;
        bool fullscreenQueried = false;

        bool GetFullscreen()
        {
            if (!fullscreenQueried)
            {
                fullscreenQueried = true;
                isFullscreen = _probe.IsFullscreenActive();
            }
            return isFullscreen;
        }

        bool isCountedActive = true;
        if (idleSeconds >= _settings.IdleThresholdSeconds)
        {
            bool keepCounting =
                (_settings.IgnoreIdleOnFullscreen && GetFullscreen()) ||
                (_settings.IgnoreIdleOnAudioPlayback && _probe.IsMediaAudioPlaying());

            if (!keepCounting)
            {
                isCountedActive = false;
            }
        }

        string? foregroundProc = null;
        string? foregroundDisplay = null;
        long foregroundTodaySec = 0;

        if (isCountedActive)
        {
            if (_probe.TryGetForegroundApp(out string processName, out string displayName))
            {
                bool allowed = _settings.IsProcessAllowed(processName);
                UpdateInputFilterCache(allowed);
                if (allowed)
                {
                    foregroundProc = ActivityStatsSettings.NormalizeProcessName(processName);
                    foregroundDisplay = displayName;
                    _aggregator.RecordForegroundSeconds(processName, displayName, SampleIntervalSeconds, now);

                    _todayAppSeconds.TryGetValue(foregroundProc, out long prevSec);
                    foregroundTodaySec = prevSec + SampleIntervalSeconds;
                    _todayAppSeconds[foregroundProc] = foregroundTodaySec;
                }
            }
            else if (_settings.FilterMode == AppFilterMode.Whitelist)
            {
                UpdateInputFilterCache(false);
            }
        }

        if (_settings.HealthReminders.SuppressInFullscreen)
        {
            _ = GetFullscreen();
        }

        var reminders = _reminderEngine.EvaluateTick(
            _settings.HealthReminders,
            new HealthReminderTickInput(
                now,
                idleSeconds,
                _settings.IdleThresholdSeconds,
                isFullscreen,
                IsSuppressedByLifecycle: !IsTrackingActive,
                foregroundProc,
                foregroundDisplay,
                foregroundTodaySec,
                SampleIntervalSeconds));

        for (int i = 0; i < reminders.Count; i++)
        {
            ReminderTriggered?.Invoke(reminders[i]);
        }

        bool hasTodayActivity = _todayAppSeconds.Count > 0;
        if (hasTodayActivity &&
            !(_settings.HealthReminders.SuppressInFullscreen && GetFullscreen()) &&
            EveningWrapUpBuilder.ShouldShowNow(_settings.HealthReminders, now, hasTodayActivity))
        {
            EveningWrapUpDue?.Invoke();
        }
    }

    public bool Flush()
    {
        if (_isDisposed) return false;
        var delta = _aggregator.DrainDelta();
        if (delta.IsEmpty)
        {
            return true;
        }

        if (!_repository.IsReady)
        {
            return false;
        }

        bool ok = _repository.FlushDelta(delta);
        if (!ok)
        {
            _aggregator.RestoreDelta(delta);
            return false;
        }

        if (!_isShuttingDown && !_isHiddenByBossKey && !_isSystemSuspended)
        {
            if (_settings.HealthReminders.EnableAchievements)
            {
                EvaluateAndUnlockAchievements();
            }

            if (_settings.HealthReminders.EnablePetReactions)
            {
                EvaluateDailyMilestones();
            }
        }

        return true;
    }

    private void SeedDailyMilestonesForToday(DateOnly today)
    {
        var summaries = _repository.GetDailySummaries(today, today);
        if (summaries.Count > 0)
        {
            _dailyMilestoneTracker.Seed(today, summaries[0].KeyPresses, summaries[0].ActiveSeconds);
        }
        else
        {
            _dailyMilestoneTracker.Reset(today);
        }
    }

    internal void EvaluateDailyMilestones()
    {
        if (!_repository.IsReady || !_settings.HealthReminders.EnablePetReactions) return;
        if (_settings.HealthReminders.SuppressInFullscreen && _probe.IsFullscreenActive()) return;

        DateOnly today = DateOnly.FromDateTime(_nowProvider());
        var summaries = _repository.GetDailySummaries(today, today);
        if (summaries.Count == 0) return;

        var reached = _dailyMilestoneTracker.Evaluate(today, summaries[0].KeyPresses, summaries[0].ActiveSeconds);
        for (int i = 0; i < reached.Count; i++)
        {
            DailyMilestoneReached?.Invoke(reached[i]);
        }
    }

    internal void EvaluateAndUnlockAchievements()
    {
        if (!_repository.IsReady || !_settings.HealthReminders.EnableAchievements) return;

        DateTime now = _nowProvider();
        DateOnly today = DateOnly.FromDateTime(now);
        var unlockedIds = _repository.GetUnlockedAchievementIds();
        var totals = _repository.GetLifetimeTotals(today);
        bool isHoliday = _settings.HealthReminders.EnableHolidayEasterEggs && HolidayCatalog.GetHoliday(today) != null;

        var newlyUnlocked = AchievementCatalog.EvaluateNewlyUnlocked(totals, unlockedIds, isHoliday);
        foreach (var achievement in newlyUnlocked)
        {
            if (_repository.TryUnlockAchievement(achievement.Id, now.ToUniversalTime()))
            {
                _newlyUnlockedTodayCount++;
                AchievementUnlocked?.Invoke(achievement);
            }
        }
    }

    private void SyncTrackingRuntimeState(bool forceStopHooksIfUnused = false)
    {
        bool active = IsTrackingActive;

        if (active)
        {
            EnsureTimersCreated();
            _sampleTimer?.Start();
            _flushTimer?.Start();

            if (!_keyboardHook.IsActive) _keyboardHook.Start();
            if (!_mouseHook.IsActive) _mouseHook.Start();
        }
        else
        {
            _sampleTimer?.Stop();
            _flushTimer?.Stop();

            bool bongoNeedsHooks = !_isHiddenByBossKey && !_isSystemSuspended && !_isRestoringProfile && !_isShuttingDown && _isBongoActivePredicate();
            if (!bongoNeedsHooks || forceStopHooksIfUnused)
            {
                _keyboardHook.Stop(force: true);
                _mouseHook.Stop(force: true);
            }
        }

        TrackingStateChanged?.Invoke();
    }

    private void EnsureTimersCreated()
    {
        if (_sampleTimer == null)
        {
            _sampleTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(SampleIntervalSeconds)
            };
            _sampleTimer.Tick += (_, _) => SampleForegroundTick();
        }

        if (_flushTimer == null)
        {
            _flushTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(FlushIntervalSeconds)
            };
            _flushTimer.Tick += (_, _) => Flush();
        }
    }

    public void NotifyFilterSettingsChanged()
    {
        _hasInputFilterCache = false;
        _aggregator.ResetTransientInputStates();
        TrackingStateChanged?.Invoke();
    }

    private void UpdateInputFilterCache(bool allowed)
    {
        bool wasAllowed = _lastInputFilterAllowed;
        _lastInputFilterAllowed = allowed;
        _hasInputFilterCache = true;
        _lastInputFilterProbeTickMs = Environment.TickCount64;
        if (wasAllowed && !allowed)
        {
            _aggregator.ResetTransientInputStates();
        }
    }

    private bool IsForegroundAllowedForInput(bool allowCached)
    {
        if (_settings.FilterMode == AppFilterMode.Blacklist && _settings.ExcludedProcesses.Count == 0)
        {
            UpdateInputFilterCache(true);
            return true;
        }

        if (_settings.IsWhitelistEmpty)
        {
            UpdateInputFilterCache(false);
            return false;
        }

        if (allowCached &&
            _hasInputFilterCache &&
            unchecked(Environment.TickCount64 - _lastInputFilterProbeTickMs) < MouseMoveFilterProbeIntervalMs)
        {
            return _lastInputFilterAllowed;
        }

        bool hasForeground = _probe.TryGetForegroundApp(out string proc, out _);
        bool allowed = hasForeground
            ? _settings.IsProcessAllowed(proc)
            : _settings.FilterMode == AppFilterMode.Blacklist;

        UpdateInputFilterCache(allowed);
        return allowed;
    }

    internal void OnKeyDown(int vkCode)
    {
        if (!IsTrackingActive || !IsForegroundAllowedForInput(allowCached: false)) return;
        _aggregator.RecordKeyDown(vkCode, _nowProvider());
    }

    internal void OnKeyUp(int vkCode)
    {
        if (!IsTrackingActive) return;
        _aggregator.RecordKeyUp(vkCode);
    }

    internal void OnMouseMove(int physicalX, int physicalY)
    {
        if (!IsTrackingActive || !IsForegroundAllowedForInput(allowCached: true)) return;
        double mpp = _settings.MouseMetersPerPixelOverride is > 0
            ? _settings.MouseMetersPerPixelOverride.Value
            : ActivityStatsSettings.DefaultMetersPerPixel;
        _aggregator.RecordMouseMove(physicalX, physicalY, mpp, _nowProvider());
    }

    internal void OnMouseButtonDown(MouseClickKind kind)
    {
        if (!IsTrackingActive || !IsForegroundAllowedForInput(allowCached: false)) return;
        _aggregator.RecordMouseClick(kind, _nowProvider());
    }

    internal void OnMouseWheel(int steps)
    {
        if (!IsTrackingActive || !IsForegroundAllowedForInput(allowCached: false)) return;
        _aggregator.RecordMouseWheel(steps, _nowProvider());
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        PrepareForShutdown();
        _isDisposed = true;

        _keyboardHook.KeyDown -= OnKeyDown;
        _keyboardHook.KeyUp -= OnKeyUp;
        _mouseHook.MouseMove -= OnMouseMove;
        _mouseHook.MouseButtonDown -= OnMouseButtonDown;
        _mouseHook.MouseWheel -= OnMouseWheel;

        _keyboardHook.ShouldKeepAlive = null;
        _mouseHook.ShouldKeepAlive = null;

        _repository.Dispose();
    }
}
