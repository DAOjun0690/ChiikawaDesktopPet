// src/ChiikawaDesktopPet.Core/Stats/MorningGreetingBuilder.cs
using System;
using System.Globalization;
using System.Linq;

namespace ChiikawaDesktopPet.Core.Stats;

public sealed record MorningGreetingSummary(
    DateOnly Today,
    DateOnly Yesterday,
    string GreetingTitle,
    string Subtitle,
    bool HasYesterdayData,
    long YesterdayActiveSeconds,
    long YesterdayKeyPresses,
    long YesterdayClicks,
    string? YesterdayTopApp,
    string PetSpeakerId,
    string PetSpeakerName,
    string PetMessage,
    HolidayGreeting? Holiday = null);

public static class MorningGreetingBuilder
{
    public static bool ShouldShowToday(ActivityStatsSettings settings, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!settings.EnableMorningGreeting) return false;
        string todayStr = FormatDate(today);
        return !string.Equals(settings.LastMorningGreetingDate, todayStr, StringComparison.Ordinal);
    }

    public static void MarkShownToday(ActivityStatsSettings settings, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.LastMorningGreetingDate = FormatDate(today);
    }

    public static MorningGreetingSummary Build(
        SqliteStatsRepository repository,
        DateTime localNow,
        bool includeHolidays = true)
    {
        ArgumentNullException.ThrowIfNull(repository);

        DateOnly today = DateOnly.FromDateTime(localNow);
        DateOnly yesterday = today.AddDays(-1);
        HolidayGreeting? holiday = includeHolidays ? HolidayCatalog.GetHoliday(today) : null;

        var yesterdaySummary = repository.GetDailySummaries(yesterday, yesterday).FirstOrDefault();
        var yesterdayTopApp = repository.GetAppUsage(yesterday, yesterday, limit: 1).FirstOrDefault();

        long activeSec = yesterdaySummary?.ActiveSeconds ?? 0;
        long keys = yesterdaySummary?.KeyPresses ?? 0;
        long clicks = yesterdaySummary?.TotalClicks ?? 0;
        bool hasData = activeSec > 0 || keys > 0 || clicks > 0;

        string greetingTitle = holiday != null
            ? $"{holiday.Emoji} {holiday.Name}快樂！"
            : localNow.Hour switch
            {
                >= 5 and < 12 => "早安！新的一天開始了",
                >= 12 and < 18 => "午安！今天也一起加油",
                _ => "晚安！歡迎回到電腦前"
            };

        string subtitle = hasData
            ? $"昨日（{yesterday:MM/dd}）活動回顧"
            : $"{today:yyyy/MM/dd} · 準備開啟美好的一天";

        var (speakerId, speakerName, message) = holiday != null
            ? (holiday.SpeakerId, holiday.SpeakerName, holiday.Message)
            : BuildPetMessage(hasData, activeSec, keys, yesterdayTopApp?.DisplayName);

        return new MorningGreetingSummary(
            today,
            yesterday,
            greetingTitle,
            subtitle,
            hasData,
            activeSec,
            keys,
            clicks,
            yesterdayTopApp?.DisplayName,
            speakerId,
            speakerName,
            message,
            holiday);
    }

    private static (string SpeakerId, string SpeakerName, string Message) BuildPetMessage(
        bool hasData,
        long activeSeconds,
        long keyPresses,
        string? topAppName)
    {
        if (!hasData)
        {
            return ("chiikawa", "吉伊卡哇", "今天會是充實的一天喔！吉伊卡哇會在桌面上陪你一起努力！");
        }

        if (activeSeconds >= 8 * 3600)
        {
            return ("hachiware", "小八貓", $"昨天超努力，累積專注 {ActivityReportBuilder.FormatDuration(activeSeconds)}！今天記得多休息喝水喔！");
        }

        if (keyPresses >= 6000)
        {
            return ("usagi", "烏薩奇", $"呀哈！昨天敲了 {keyPresses:N0} 下鍵盤呢！今天也火力全開吧！");
        }

        string appHint = !string.IsNullOrWhiteSpace(topAppName) ? $"最常陪伴你的是「{topAppName}」，" : "";
        return ("chiikawa", "吉伊卡哇", $"昨天{appHint}一起度過了 {ActivityReportBuilder.FormatDuration(activeSeconds)}，今天也慢慢來就好！");
    }

    private static string FormatDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
