// src/ChiikawaDesktopPet.Core/Stats/HealthReminderEngine.cs
using System;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core.Stats;

public enum ReminderKind
{
    Sedentary,
    EyeCare,
    LateNight,
    AppQuota
}

public sealed record ReminderNotification(
    ReminderKind Kind,
    string Title,
    string Message,
    string? ProcessName,
    string PetSpeakerId,
    string PetSpeakerName,
    string PreferredAnimation,
    bool CanSnooze = true,
    bool CanDismissToday = true);

public sealed record HealthReminderTickInput(
    DateTime LocalNow,
    double SystemIdleSeconds,
    int IdleThresholdSeconds,
    bool IsFullscreenActive,
    bool IsSuppressedByLifecycle,
    string? ForegroundProcessName,
    string? ForegroundDisplayName,
    long ForegroundAppTodaySeconds,
    int ElapsedSeconds = 1);

/// <summary>
/// Pure, deterministic health reminder evaluator (sedentary, 20-20-20 eye care, late night, and daily app quotas).
/// </summary>
public sealed class HealthReminderEngine
{
    private DateOnly _currentDate;
    private int _sedentaryActiveSeconds;
    private int _eyeCareActiveSeconds;
    private bool _wasIdle;

    private DateTime? _lastLateNightPromptAt;
    private DateOnly? _lateNightDismissedNightDate;
    private readonly Dictionary<string, DateTime> _snoozeUntilUtc = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _dismissedToday = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _quotaAlertedToday = new(StringComparer.OrdinalIgnoreCase);

    public int SedentaryActiveSeconds => _sedentaryActiveSeconds;
    public int EyeCareActiveSeconds => _eyeCareActiveSeconds;

    public IReadOnlyList<ReminderNotification> EvaluateTick(HealthReminderSettings settings, HealthReminderTickInput input)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(input);

        var today = DateOnly.FromDateTime(input.LocalNow);
        if (_currentDate != today)
        {
            _currentDate = today;
            _dismissedToday.Clear();
            _quotaAlertedToday.Clear();
            _lastLateNightPromptAt = null;
        }

        if (input.IsSuppressedByLifecycle)
        {
            return Array.Empty<ReminderNotification>();
        }

        int step = Math.Max(1, input.ElapsedSeconds);

        // User actually took a break -> reset continuous sedentary & eye-care timers
        if (input.SystemIdleSeconds >= input.IdleThresholdSeconds)
        {
            if (!_wasIdle)
            {
                _wasIdle = true;
                ResetContinuousTimers();
            }
            return Array.Empty<ReminderNotification>();
        }

        _wasIdle = false;

        // Accumulate continuous sitting / screen focus time while active
        _sedentaryActiveSeconds += step;
        _eyeCareActiveSeconds += step;

        // Do-not-disturb during fullscreen games / presentations (defer reminders until user exits fullscreen)
        if (settings.SuppressInFullscreen && input.IsFullscreenActive)
        {
            return Array.Empty<ReminderNotification>();
        }

        var results = new List<ReminderNotification>();
        DateTime nowUtc = input.LocalNow.ToUniversalTime();

        bool sedentaryDue = false;
        if (settings.EnableSedentaryReminder &&
            !IsDismissed(ReminderKind.Sedentary, null) &&
            !IsSnoozed(ReminderKind.Sedentary, null, nowUtc) &&
            _sedentaryActiveSeconds >= settings.SedentaryIntervalMinutes * 60)
        {
            sedentaryDue = true;
            _sedentaryActiveSeconds = 0;
            _eyeCareActiveSeconds = 0; // Reset eye care alongside sedentary break so we don't double-notify
            results.Add(new ReminderNotification(
                ReminderKind.Sedentary,
                "久坐提醒 · 起來動一動",
                $"已經連續專注 {settings.SedentaryIntervalMinutes} 分鐘囉！站起來伸伸懶腰、喝杯水再繼續吧～",
                null,
                "chiikawa",
                "吉伊卡哇",
                "stretch"));
        }

        if (!sedentaryDue &&
            settings.EnableEyeCareReminder &&
            !IsDismissed(ReminderKind.EyeCare, null) &&
            !IsSnoozed(ReminderKind.EyeCare, null, nowUtc) &&
            _eyeCareActiveSeconds >= settings.EyeCareIntervalMinutes * 60)
        {
            _eyeCareActiveSeconds = 0;
            results.Add(new ReminderNotification(
                ReminderKind.EyeCare,
                "20-20-20 護眼時間",
                "看看 20 英尺（約 6 公尺）外的遠方 20 秒，眨眨眼睛放鬆一下喔！",
                null,
                "chiikawa",
                "吉伊卡哇",
                "sparkle"));
        }

        if (settings.EnableLateNightReminder &&
            IsLateNightHour(input.LocalNow.Hour, settings.LateNightStartHour) &&
            !IsLateNightDismissed(input.LocalNow) &&
            !IsSnoozed(ReminderKind.LateNight, null, nowUtc))
        {
            bool due = !_lastLateNightPromptAt.HasValue ||
                       (nowUtc - _lastLateNightPromptAt.Value).TotalMinutes >= settings.LateNightRepeatMinutes;
            if (due)
            {
                _lastLateNightPromptAt = nowUtc;
                results.Add(new ReminderNotification(
                    ReminderKind.LateNight,
                    "深夜提醒 · 該準備休息啦",
                    $"現在已經 {input.LocalNow:HH:mm} 了～今天很努力了，早點睡覺明天會更有精神喔！",
                    null,
                    "chiikawa",
                    "吉伊卡哇",
                    "sleep"));
            }
        }

        if (!string.IsNullOrWhiteSpace(input.ForegroundProcessName))
        {
            string normalizedProc = ActivityStatsSettings.NormalizeProcessName(input.ForegroundProcessName);
            var quota = settings.FindAppQuota(normalizedProc);
            if (quota != null &&
                input.ForegroundAppTodaySeconds >= quota.DailyLimitMinutes * 60L &&
                !IsDismissed(ReminderKind.AppQuota, normalizedProc) &&
                !IsSnoozed(ReminderKind.AppQuota, normalizedProc, nowUtc) &&
                !_quotaAlertedToday.Contains(normalizedProc))
            {
                _quotaAlertedToday.Add(normalizedProc);
                string label = string.IsNullOrWhiteSpace(input.ForegroundDisplayName)
                    ? normalizedProc
                    : input.ForegroundDisplayName;
                results.Add(new ReminderNotification(
                    ReminderKind.AppQuota,
                    "應用程式額度提醒",
                    $"今天在「{label}」已使用滿 {quota.DailyLimitMinutes} 分鐘囉，要休息一下或換個節奏嗎？",
                    normalizedProc,
                    "usagi",
                    "烏薩奇",
                    "wave"));
            }
        }

        return results;
    }

    public void Snooze(ReminderKind kind, string? processName, DateTime localNow, int minutes = 15)
    {
        string key = BuildKey(kind, processName);
        _snoozeUntilUtc[key] = localNow.ToUniversalTime().AddMinutes(Math.Max(1, minutes));

        if (kind == ReminderKind.Sedentary)
        {
            _sedentaryActiveSeconds = 0;
        }
        else if (kind == ReminderKind.EyeCare)
        {
            _eyeCareActiveSeconds = 0;
        }
        else if (kind == ReminderKind.AppQuota && !string.IsNullOrWhiteSpace(processName))
        {
            // Allow one follow-up alert once the snooze expires
            _quotaAlertedToday.Remove(ActivityStatsSettings.NormalizeProcessName(processName));
        }
    }

    public void DismissForToday(ReminderKind kind, string? processName, DateOnly today, int? currentHour = null)
    {
        if (kind == ReminderKind.LateNight)
        {
            _lateNightDismissedNightDate = currentHour is < 5 ? today.AddDays(-1) : today;
            return;
        }

        if (_currentDate != today)
        {
            _currentDate = today;
            _dismissedToday.Clear();
            _quotaAlertedToday.Clear();
        }
        _dismissedToday.Add(BuildKey(kind, processName));
    }

    public void ResetContinuousTimers()
    {
        _sedentaryActiveSeconds = 0;
        _eyeCareActiveSeconds = 0;
    }

    public void ResetAllTransientState()
    {
        ResetContinuousTimers();
        _snoozeUntilUtc.Clear();
        _lastLateNightPromptAt = null;
        _lateNightDismissedNightDate = null;
        _wasIdle = false;
    }

    private bool IsLateNightDismissed(DateTime localNow) =>
        _lateNightDismissedNightDate.HasValue &&
        _lateNightDismissedNightDate.Value == GetLateNightSessionDate(localNow);

    private static DateOnly GetLateNightSessionDate(DateTime localNow)
    {
        var d = DateOnly.FromDateTime(localNow);
        return localNow.Hour < 5 ? d.AddDays(-1) : d;
    }

    private bool IsDismissed(ReminderKind kind, string? processName) =>
        _dismissedToday.Contains(BuildKey(kind, processName));

    private bool IsSnoozed(ReminderKind kind, string? processName, DateTime nowUtc)
    {
        string key = BuildKey(kind, processName);
        if (!_snoozeUntilUtc.TryGetValue(key, out DateTime until)) return false;
        if (nowUtc >= until)
        {
            _snoozeUntilUtc.Remove(key);
            return false;
        }
        return true;
    }

    private static bool IsLateNightHour(int hour, int startHour)
    {
        // Window wraps across midnight up to 04:59
        if (startHour >= 18)
        {
            return hour >= startHour || hour < 5;
        }
        return hour >= startHour && hour < 5;
    }

    private static string BuildKey(ReminderKind kind, string? processName) =>
        kind == ReminderKind.AppQuota && !string.IsNullOrWhiteSpace(processName)
            ? $"{kind}:{ActivityStatsSettings.NormalizeProcessName(processName)}"
            : kind.ToString();
}
