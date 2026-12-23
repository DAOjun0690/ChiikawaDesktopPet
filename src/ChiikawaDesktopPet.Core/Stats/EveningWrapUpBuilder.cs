// src/ChiikawaDesktopPet.Core/Stats/EveningWrapUpBuilder.cs
using System;
using System.Globalization;
using System.Linq;

namespace ChiikawaDesktopPet.Core.Stats;

public sealed record EveningWrapUpSummary(
    DateOnly Today,
    string Title,
    string Subtitle,
    long TodayActiveSeconds,
    long TodayKeyPresses,
    long TodayClicks,
    string? TodayTopApp,
    int? PeakHour,
    int CurrentStreakDays,
    int NewlyUnlockedCount,
    string PetSpeakerId,
    string PetSpeakerName,
    string PetMessage,
    HolidayGreeting? Holiday = null);

public static class EveningWrapUpBuilder
{
    public static bool ShouldShowNow(HealthReminderSettings settings, DateTime localNow, bool hasTodayActivity)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!settings.EnableEveningWrapUp || !hasTodayActivity) return false;
        if (localNow.Hour < settings.EveningWrapUpHour) return false;

        string todayStr = DateOnly.FromDateTime(localNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return !string.Equals(settings.LastEveningWrapUpDate, todayStr, StringComparison.Ordinal);
    }

    public static void MarkShownToday(HealthReminderSettings settings, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.LastEveningWrapUpDate = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static EveningWrapUpSummary Build(
        SqliteStatsRepository repository,
        DateTime localNow,
        bool includeHolidays = true,
        int newlyUnlockedCount = 0)
    {
        ArgumentNullException.ThrowIfNull(repository);

        DateOnly today = DateOnly.FromDateTime(localNow);
        var todaySummary = repository.GetDailySummaries(today, today).FirstOrDefault();
        var topApp = repository.GetAppUsage(today, today, limit: 1).FirstOrDefault();
        var hourly = repository.GetHourlyActivity(today, today);
        var totals = repository.GetLifetimeTotals(today);
        var holiday = includeHolidays ? HolidayCatalog.GetHoliday(today) : null;

        long activeSec = todaySummary?.ActiveSeconds ?? 0;
        long keys = todaySummary?.KeyPresses ?? 0;
        long clicks = todaySummary?.TotalClicks ?? 0;
        var peakHour = hourly
            .Where(h => h.ActiveSeconds > 0 || h.KeyPresses > 0 || h.MouseClicks > 0)
            .OrderByDescending(h => h.ActiveSeconds)
            .ThenByDescending(h => h.KeyPresses + h.MouseClicks)
            .FirstOrDefault()?.Hour;

        string title = holiday != null
            ? $"{holiday.Emoji} {holiday.Name}快樂 · 今日收工！"
            : "辛苦啦！今日收工小卡";
        string subtitle = $"{today:yyyy/MM/dd} · 晚間回顧";

        var (speakerId, speakerName, message) = BuildPetMessage(activeSec, keys, topApp?.DisplayName, totals.CurrentStreakDays, newlyUnlockedCount);

        return new EveningWrapUpSummary(
            today,
            title,
            subtitle,
            activeSec,
            keys,
            clicks,
            topApp?.DisplayName,
            peakHour,
            totals.CurrentStreakDays,
            newlyUnlockedCount,
            speakerId,
            speakerName,
            message,
            holiday);
    }

    private static (string SpeakerId, string SpeakerName, string Message) BuildPetMessage(
        long activeSeconds,
        long keys,
        string? topApp,
        int currentStreakDays,
        int newlyUnlockedCount)
    {
        if (activeSeconds == 0 && keys == 0)
        {
            return ("chiikawa", "吉伊卡哇", "今天安安靜靜休息一下也很棒喔，晚安～");
        }

        string appHint = !string.IsNullOrWhiteSpace(topApp) ? $"在「{topApp}」最認真，" : "";
        string streakHint = currentStreakDays >= 2 ? $"已經連續活躍 {currentStreakDays} 天囉！" : "";
        string achHint = newlyUnlockedCount > 0 ? $"（今天還新解鎖 {newlyUnlockedCount} 個成就！）" : "";

        if (activeSeconds >= 8 * 3600)
        {
            return ("chiikawa", "吉伊卡哇", $"今天超拼的！{appHint}累積專注 {ActivityReportBuilder.FormatDuration(activeSeconds)}，今晚一定要好好放鬆喔！{achHint}");
        }

        return ("chiikawa", "吉伊卡哇", $"今天辛苦了！{appHint}共敲了 {keys:N0} 下鍵盤。{streakHint}{achHint}");
    }
}
