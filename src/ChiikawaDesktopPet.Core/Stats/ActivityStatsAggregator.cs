// src/ChiikawaDesktopPet.Core/Stats/ActivityStatsAggregator.cs
using System;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core.Stats;

/// <summary>
/// Thread-safe in-memory accumulator for keyboard, mouse, and foreground app activity.
/// Hook callbacks only perform O(1) dictionary/counter updates; persistence drains deltas periodically.
/// </summary>
public sealed class ActivityStatsAggregator
{
    public const double MaxSingleMouseMoveDeltaPx = 1500.0;

    private readonly object _sync = new();
    private ActivityStatsDelta _current = new();

    private bool _lCtrlDown;
    private bool _rCtrlDown;
    private bool _lAltDown;
    private bool _rAltDown;
    private bool _lShiftDown;
    private bool _rShiftDown;
    private bool _lWinDown;
    private bool _rWinDown;

    private bool _hasLastMousePos;
    private int _lastMouseX;
    private int _lastMouseY;

    public DateTime LastInputLocalTime { get; private set; } = DateTime.MinValue;

    public void RecordKeyDown(int vkCode, DateTime localNow)
    {
        if (vkCode <= 0) return;

        lock (_sync)
        {
            LastInputLocalTime = localNow;
            UpdateModifierState(vkCode, isDown: true);

            var date = DateOnly.FromDateTime(localNow);
            int hour = localNow.Hour;

            GetOrCreateDaily(date).KeyPresses++;
            GetOrCreateHourly(date, hour).KeyPresses++;

            var keyKey = (date, vkCode);
            _current.KeyCounts[keyKey] = _current.KeyCounts.GetValueOrDefault(keyKey) + 1;

            bool ctrl = _lCtrlDown || _rCtrlDown;
            bool alt = _lAltDown || _rAltDown;
            bool shift = _lShiftDown || _rShiftDown;
            bool win = _lWinDown || _rWinDown;

            string? combo = VirtualKeyCatalog.TryBuildShortcutCombo(ctrl, alt, shift, win, vkCode);
            if (combo != null)
            {
                var comboKey = (date, combo);
                _current.ShortcutCounts[comboKey] = _current.ShortcutCounts.GetValueOrDefault(comboKey) + 1;
            }
        }
    }

    public void RecordKeyUp(int vkCode)
    {
        if (vkCode <= 0) return;

        lock (_sync)
        {
            UpdateModifierState(vkCode, isDown: false);
        }
    }

    public void RecordMouseClick(MouseClickKind kind, DateTime localNow)
    {
        lock (_sync)
        {
            LastInputLocalTime = localNow;

            var date = DateOnly.FromDateTime(localNow);
            int hour = localNow.Hour;
            var daily = GetOrCreateDaily(date);

            switch (kind)
            {
                case MouseClickKind.Left:
                    daily.LeftClicks++;
                    break;
                case MouseClickKind.Right:
                    daily.RightClicks++;
                    break;
                case MouseClickKind.Middle:
                    daily.MiddleClicks++;
                    break;
                default:
                    daily.OtherClicks++;
                    break;
            }

            GetOrCreateHourly(date, hour).MouseClicks++;
        }
    }

    public void RecordMouseWheel(int steps, DateTime localNow)
    {
        int count = Math.Max(1, Math.Abs(steps));
        lock (_sync)
        {
            LastInputLocalTime = localNow;
            var date = DateOnly.FromDateTime(localNow);
            GetOrCreateDaily(date).WheelScrolls += count;
        }
    }

    public void RecordMouseMove(int physicalX, int physicalY, double metersPerPixel, DateTime localNow)
    {
        if (metersPerPixel <= 0 || double.IsNaN(metersPerPixel) || double.IsInfinity(metersPerPixel))
        {
            metersPerPixel = ActivityStatsSettings.DefaultMetersPerPixel;
        }

        lock (_sync)
        {
            LastInputLocalTime = localNow;

            if (!_hasLastMousePos)
            {
                _hasLastMousePos = true;
                _lastMouseX = physicalX;
                _lastMouseY = physicalY;
                return;
            }

            double dx = physicalX - _lastMouseX;
            double dy = physicalY - _lastMouseY;
            _lastMouseX = physicalX;
            _lastMouseY = physicalY;

            double distPx = Math.Sqrt(dx * dx + dy * dy);
            if (distPx <= 0 || distPx > MaxSingleMouseMoveDeltaPx)
            {
                return;
            }

            var date = DateOnly.FromDateTime(localNow);
            var daily = GetOrCreateDaily(date);
            daily.MouseDistancePx += distPx;
            daily.MouseDistanceMeters += distPx * metersPerPixel;
        }
    }

    public void RecordForegroundSeconds(string processName, string displayName, int seconds, DateTime localNow)
    {
        if (seconds <= 0 || string.IsNullOrWhiteSpace(processName)) return;

        string normalizedProcess = ActivityStatsSettings.NormalizeProcessName(processName);
        if (string.IsNullOrEmpty(normalizedProcess)) return;

        string cleanDisplay = string.IsNullOrWhiteSpace(displayName)
            ? normalizedProcess
            : displayName.Trim();

        lock (_sync)
        {
            var date = DateOnly.FromDateTime(localNow);
            int hour = localNow.Hour;

            GetOrCreateDaily(date).ActiveSeconds += seconds;
            GetOrCreateHourly(date, hour).ActiveSeconds += seconds;

            var appKey = (date, normalizedProcess);
            if (!_current.AppUsage.TryGetValue(appKey, out var appDelta))
            {
                appDelta = new AppUsageDelta { DisplayName = cleanDisplay };
                _current.AppUsage[appKey] = appDelta;
            }
            else if (!string.IsNullOrWhiteSpace(cleanDisplay))
            {
                appDelta.DisplayName = cleanDisplay;
            }
            appDelta.ActiveSeconds += seconds;
        }
    }

    public void ResetTransientInputStates()
    {
        lock (_sync)
        {
            _lCtrlDown = _rCtrlDown = false;
            _lAltDown = _rAltDown = false;
            _lShiftDown = _rShiftDown = false;
            _lWinDown = _rWinDown = false;
            _hasLastMousePos = false;
        }
    }

    public ActivityStatsDelta DrainDelta()
    {
        lock (_sync)
        {
            if (_current.IsEmpty)
            {
                return new ActivityStatsDelta();
            }

            var drained = _current;
            _current = new ActivityStatsDelta();
            return drained;
        }
    }

    /// <summary>
    /// Merges a failed flush back into the in-memory accumulator so no stats are lost on transient I/O errors.
    /// </summary>
    public void RestoreDelta(ActivityStatsDelta failedDelta)
    {
        if (failedDelta == null || failedDelta.IsEmpty) return;

        lock (_sync)
        {
            foreach (var (date, d) in failedDelta.Daily)
            {
                var target = GetOrCreateDaily(date);
                target.ActiveSeconds += d.ActiveSeconds;
                target.KeyPresses += d.KeyPresses;
                target.LeftClicks += d.LeftClicks;
                target.RightClicks += d.RightClicks;
                target.MiddleClicks += d.MiddleClicks;
                target.OtherClicks += d.OtherClicks;
                target.WheelScrolls += d.WheelScrolls;
                target.MouseDistancePx += d.MouseDistancePx;
                target.MouseDistanceMeters += d.MouseDistanceMeters;
            }

            foreach (var (key, h) in failedDelta.Hourly)
            {
                var target = GetOrCreateHourly(key.Date, key.Hour);
                target.ActiveSeconds += h.ActiveSeconds;
                target.KeyPresses += h.KeyPresses;
                target.MouseClicks += h.MouseClicks;
            }

            foreach (var (key, app) in failedDelta.AppUsage)
            {
                if (!_current.AppUsage.TryGetValue(key, out var target))
                {
                    target = new AppUsageDelta { DisplayName = app.DisplayName };
                    _current.AppUsage[key] = target;
                }
                target.ActiveSeconds += app.ActiveSeconds;
            }

            foreach (var (key, count) in failedDelta.KeyCounts)
            {
                _current.KeyCounts[key] = _current.KeyCounts.GetValueOrDefault(key) + count;
            }

            foreach (var (key, count) in failedDelta.ShortcutCounts)
            {
                _current.ShortcutCounts[key] = _current.ShortcutCounts.GetValueOrDefault(key) + count;
            }
        }
    }

    private DailyDelta GetOrCreateDaily(DateOnly date)
    {
        if (!_current.Daily.TryGetValue(date, out var delta))
        {
            delta = new DailyDelta();
            _current.Daily[date] = delta;
        }
        return delta;
    }

    private HourlyDelta GetOrCreateHourly(DateOnly date, int hour)
    {
        var key = (date, Math.Clamp(hour, 0, 23));
        if (!_current.Hourly.TryGetValue(key, out var delta))
        {
            delta = new HourlyDelta();
            _current.Hourly[key] = delta;
        }
        return delta;
    }

    private void UpdateModifierState(int vkCode, bool isDown)
    {
        switch (vkCode)
        {
            case VirtualKeyCatalog.VkLControl:
                _lCtrlDown = isDown;
                break;
            case VirtualKeyCatalog.VkRControl:
                _rCtrlDown = isDown;
                break;
            case VirtualKeyCatalog.VkControl:
                _lCtrlDown = isDown;
                if (!isDown) _rCtrlDown = false;
                break;
            case VirtualKeyCatalog.VkLMenu:
                _lAltDown = isDown;
                break;
            case VirtualKeyCatalog.VkRMenu:
                _rAltDown = isDown;
                break;
            case VirtualKeyCatalog.VkMenu:
                _lAltDown = isDown;
                if (!isDown) _rAltDown = false;
                break;
            case VirtualKeyCatalog.VkLShift:
                _lShiftDown = isDown;
                break;
            case VirtualKeyCatalog.VkRShift:
                _rShiftDown = isDown;
                break;
            case VirtualKeyCatalog.VkShift:
                _lShiftDown = isDown;
                if (!isDown) _rShiftDown = false;
                break;
            case VirtualKeyCatalog.VkLWin:
                _lWinDown = isDown;
                break;
            case VirtualKeyCatalog.VkRWin:
                _rWinDown = isDown;
                break;
        }
    }
}
