// src/ChiikawaDesktopPet.Core/Stats/HiddenReminderPolicy.cs
using System;
using System.Globalization;

namespace ChiikawaDesktopPet.Core.Stats;

/// <summary>
/// Pure-logic evaluator for the daytime reminder when the app has been left in Boss Key (hidden) mode.
/// Ensures reminders only fire during configured daytime hours, after the configured delay, and at most once per day.
/// </summary>
public static class HiddenReminderPolicy
{
    public static bool IsWithinDaytime(DateTime localNow, int dayStartHour, int dayEndHour)
    {
        int start = Math.Clamp(dayStartHour, 0, 23);
        int end = Math.Clamp(dayEndHour, 1, 24);
        if (start >= end) return false;

        int hour = localNow.Hour;
        return hour >= start && hour < end;
    }

    public static bool ShouldRemind(
        ActivityStatsSettings settings,
        bool isAllHidden,
        DateTime? hiddenSinceLocal,
        DateTime localNow)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.EnableHiddenReminder) return false;
        if (!isAllHidden || !hiddenSinceLocal.HasValue) return false;

        TimeSpan elapsed = localNow - hiddenSinceLocal.Value;
        if (elapsed < TimeSpan.FromMinutes(settings.HiddenReminderDelayMinutes))
        {
            return false;
        }

        if (!IsWithinDaytime(localNow, settings.HiddenReminderDayStartHour, settings.HiddenReminderDayEndHour))
        {
            return false;
        }

        string todayStr = FormatDate(DateOnly.FromDateTime(localNow));
        return !string.Equals(settings.LastHiddenReminderDate, todayStr, StringComparison.Ordinal);
    }

    public static void MarkRemindedToday(ActivityStatsSettings settings, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.LastHiddenReminderDate = FormatDate(today);
    }

    public static string FormatHiddenDuration(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
        int totalHours = (int)elapsed.TotalHours;
        if (totalHours >= 1)
        {
            return elapsed.Minutes > 0
                ? $"{totalHours} 小時 {elapsed.Minutes} 分"
                : $"{totalHours} 小時";
        }
        int minutes = Math.Max(1, (int)Math.Round(elapsed.TotalMinutes));
        return $"{minutes} 分鐘";
    }

    private static string FormatDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
