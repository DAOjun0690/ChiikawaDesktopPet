// src/ChiikawaDesktopPet.Wpf/Stats/ActivityTrackingCoordinator.cs
using System;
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

    private readonly ActivityStatsSettings _settings;
    private readonly GlobalKeyboardHook _keyboardHook;
    private readonly GlobalMouseHook _mouseHook;
    private readonly ISystemActivityProbe _probe;
    private readonly Func<DateTime> _nowProvider;
    private readonly Func<bool> _isBongoActivePredicate;

    private readonly ActivityStatsAggregator _aggregator = new();
    private readonly SqliteStatsRepository _repository;

    private DispatcherTimer? _sampleTimer;
    private DispatcherTimer? _flushTimer;

    private bool _isStarted;
    private bool _isManuallyPaused;
    private bool _isHiddenByBossKey;
    private bool _isSystemSuspended;
    private bool _isRestoringProfile;
    private bool _isShuttingDown;
    private bool _isDisposed;

    public SqliteStatsRepository Repository => _repository;
    public ActivityStatsSettings Settings => _settings;
    public StatsRepositoryOpenStatus OpenStatus { get; private set; } = StatsRepositoryOpenStatus.Failed;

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

        return OpenStatus;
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
        double idleSeconds = _probe.GetSystemIdleSeconds();

        if (idleSeconds >= _settings.IdleThresholdSeconds)
        {
            bool keepCounting =
                (_settings.IgnoreIdleOnFullscreen && _probe.IsFullscreenActive()) ||
                (_settings.IgnoreIdleOnAudioPlayback && _probe.IsMediaAudioPlaying());

            if (!keepCounting)
            {
                return;
            }
        }

        if (!_probe.TryGetForegroundApp(out string processName, out string displayName))
        {
            return;
        }

        if (_settings.IsProcessExcluded(processName))
        {
            return;
        }

        _aggregator.RecordForegroundSeconds(processName, displayName, SampleIntervalSeconds, now);
    }

    public bool Flush()
    {
        if (_isDisposed) return false;
        var delta = _aggregator.DrainDelta();
        if (delta.IsEmpty) return true;

        if (!_repository.IsReady)
        {
            return false;
        }

        bool ok = _repository.FlushDelta(delta);
        if (!ok)
        {
            _aggregator.RestoreDelta(delta);
        }
        return ok;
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

    private void OnKeyDown(int vkCode)
    {
        if (!IsTrackingActive) return;
        _aggregator.RecordKeyDown(vkCode, _nowProvider());
    }

    private void OnKeyUp(int vkCode)
    {
        if (!IsTrackingActive) return;
        _aggregator.RecordKeyUp(vkCode);
    }

    private void OnMouseMove(int physicalX, int physicalY)
    {
        if (!IsTrackingActive) return;
        double mpp = _settings.MouseMetersPerPixelOverride is > 0
            ? _settings.MouseMetersPerPixelOverride.Value
            : ActivityStatsSettings.DefaultMetersPerPixel;
        _aggregator.RecordMouseMove(physicalX, physicalY, mpp, _nowProvider());
    }

    private void OnMouseButtonDown(MouseClickKind kind)
    {
        if (!IsTrackingActive) return;
        _aggregator.RecordMouseClick(kind, _nowProvider());
    }

    private void OnMouseWheel(int steps)
    {
        if (!IsTrackingActive) return;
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
