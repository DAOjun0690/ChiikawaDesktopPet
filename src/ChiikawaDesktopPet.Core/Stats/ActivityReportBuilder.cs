// src/ChiikawaDesktopPet.Core/Stats/ActivityReportBuilder.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace ChiikawaDesktopPet.Core.Stats;

public enum ReportPeriodKind
{
    Daily,
    Weekly,
    Monthly
}

public sealed record ActivityReport(
    ReportPeriodKind PeriodKind,
    string PeriodTitle,
    DateOnly StartDate,
    DateOnly EndDate,
    long TotalActiveSeconds,
    long PreviousActiveSeconds,
    double? ActiveSecondsChangePercent,
    long TotalKeyPresses,
    long TotalClicks,
    long LeftClicks,
    long RightClicks,
    long MiddleClicks,
    long OtherClicks,
    long WheelScrolls,
    double MouseDistanceMeters,
    int? PeakHour,
    IReadOnlyList<DailySummaryRecord> DailyBreakdown,
    IReadOnlyList<AppUsageRecord> TopApps,
    IReadOnlyList<KeyCountRecord> TopKeys,
    IReadOnlyList<ShortcutCountRecord> TopShortcuts,
    string PetSpeakerId,
    string PetSpeakerName,
    string PetHeadline,
    string PetCommentary);

public static class ActivityReportBuilder
{
    public static (DateOnly Start, DateOnly End, DateOnly PrevStart, DateOnly PrevEnd, string Title) ResolvePeriodBounds(
        ReportPeriodKind kind,
        DateOnly anchorDate)
    {
        switch (kind)
        {
            case ReportPeriodKind.Daily:
                var prevDay = anchorDate.AddDays(-1);
                return (anchorDate, anchorDate, prevDay, prevDay, $"{anchorDate:yyyy/MM/dd} 日報");

            case ReportPeriodKind.Weekly:
                int daysSinceMonday = ((int)anchorDate.DayOfWeek + 6) % 7;
                var weekStart = anchorDate.AddDays(-daysSinceMonday);
                var weekEnd = weekStart.AddDays(6);
                return (weekStart, weekEnd, weekStart.AddDays(-7), weekStart.AddDays(-1),
                    $"{weekStart:MM/dd} - {weekEnd:MM/dd} 週報");

            case ReportPeriodKind.Monthly:
                var monthStart = new DateOnly(anchorDate.Year, anchorDate.Month, 1);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                var prevMonthStart = monthStart.AddMonths(-1);
                var prevMonthEnd = monthStart.AddDays(-1);
                return (monthStart, monthEnd, prevMonthStart, prevMonthEnd,
                    $"{anchorDate:yyyy 年 M 月} 月報");

            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    public static ActivityReport Build(SqliteStatsRepository repository, ReportPeriodKind kind, DateOnly anchorDate)
    {
        ArgumentNullException.ThrowIfNull(repository);

        var (start, end, prevStart, prevEnd, title) = ResolvePeriodBounds(kind, anchorDate);

        var dailies = repository.GetDailySummaries(start, end);
        var prevDailies = repository.GetDailySummaries(prevStart, prevEnd);
        var hourly = repository.GetHourlyActivity(start, end);
        var topApps = repository.GetAppUsage(start, end, limit: 5);
        var topKeys = repository.GetKeyCounts(start, end).Take(5).ToList();
        var topShortcuts = repository.GetShortcutCounts(start, end, limit: 5);

        long totalActive = dailies.Sum(d => d.ActiveSeconds);
        long prevActive = prevDailies.Sum(d => d.ActiveSeconds);
        double? changePct = prevActive > 0
            ? Math.Round((totalActive - prevActive) * 100.0 / prevActive, 1)
            : null;

        long totalKeys = dailies.Sum(d => d.KeyPresses);
        long leftClicks = dailies.Sum(d => d.LeftClicks);
        long rightClicks = dailies.Sum(d => d.RightClicks);
        long middleClicks = dailies.Sum(d => d.MiddleClicks);
        long otherClicks = dailies.Sum(d => d.OtherClicks);
        long totalClicks = leftClicks + rightClicks + middleClicks + otherClicks;
        long wheelScrolls = dailies.Sum(d => d.WheelScrolls);
        double mouseMeters = dailies.Sum(d => d.MouseDistanceMeters);

        var peakHourRecord = hourly
            .Where(h => h.ActiveSeconds > 0 || h.KeyPresses > 0 || h.MouseClicks > 0)
            .OrderByDescending(h => h.ActiveSeconds)
            .ThenByDescending(h => h.KeyPresses + h.MouseClicks)
            .FirstOrDefault();

        int? peakHour = peakHourRecord?.Hour;

        var (speakerId, speakerName, headline, commentary) = BuildPetCommentary(
            kind, totalActive, totalKeys, totalClicks, mouseMeters, peakHour, topApps.FirstOrDefault());

        return new ActivityReport(
            kind,
            title,
            start,
            end,
            totalActive,
            prevActive,
            changePct,
            totalKeys,
            totalClicks,
            leftClicks,
            rightClicks,
            middleClicks,
            otherClicks,
            wheelScrolls,
            mouseMeters,
            peakHour,
            dailies,
            topApps,
            topKeys,
            topShortcuts,
            speakerId,
            speakerName,
            headline,
            commentary);
    }

    public static string FormatDuration(long totalSeconds)
    {
        if (totalSeconds <= 0) return "0 分鐘";
        var ts = TimeSpan.FromSeconds(totalSeconds);
        int hours = (int)ts.TotalHours;
        if (hours > 0)
        {
            return $"{hours} 小時 {ts.Minutes} 分";
        }
        if (ts.Minutes > 0)
        {
            return $"{ts.Minutes} 分 {ts.Seconds} 秒";
        }
        return $"{ts.Seconds} 秒";
    }

    public static string FormatDistance(double meters)
    {
        if (meters < 1.0) return $"{meters:0.0} 公尺";
        if (meters < 1000.0) return $"{meters:0.0} 公尺";
        return $"{meters / 1000.0:0.00} 公里";
    }

    private static (string SpeakerId, string SpeakerName, string Headline, string Commentary) BuildPetCommentary(
        ReportPeriodKind kind,
        long totalActiveSeconds,
        long totalKeys,
        long totalClicks,
        double mouseMeters,
        int? peakHour,
        AppUsageRecord? topApp)
    {
        if (totalActiveSeconds == 0 && totalKeys == 0 && totalClicks == 0)
        {
            return ("chiikawa", "吉伊卡哇", "安靜休息的一段時光",
                "這段期間還沒有記錄到操作喔～好好放鬆休息也很重要！");
        }

        double hours = totalActiveSeconds / 3600.0;
        double dailyEquivalentHours = kind switch
        {
            ReportPeriodKind.Weekly => hours / 7.0,
            ReportPeriodKind.Monthly => hours / 30.0,
            _ => hours
        };

        if (peakHour is >= 0 and <= 4)
        {
            return ("hachiware", "小八貓", "深夜修仙模式！",
                $"最活躍的時段落在 {peakHour:00}:00 左右，雖然很專注，但記得早點睡覺保護眼睛喔！");
        }

        if (totalKeys >= (kind == ReportPeriodKind.Daily ? 8000 : 40000))
        {
            return ("usagi", "烏薩奇", "呀哈！鍵盤冒煙啦！",
                $"狂敲了 {totalKeys:N0} 下鍵盤，手指火力全開！滑鼠也跑了 {FormatDistance(mouseMeters)} 呢！");
        }

        if (dailyEquivalentHours >= 8.0)
        {
            string appHint = topApp != null ? $"在「{topApp.DisplayName}」投入最多心血，" : "";
            return ("chiikawa", "吉伊卡哇", "超認真的努力家！",
                $"{appHint}累積專注 {FormatDuration(totalActiveSeconds)}，記得站起來伸個懶腰喝口水喔！");
        }

        if (mouseMeters >= (kind == ReportPeriodKind.Daily ? 200.0 : 1200.0))
        {
            return ("usagi", "烏薩奇", "滑鼠馬拉松選手！",
                $"滑鼠一共移動了 {FormatDistance(mouseMeters)}、點擊 {totalClicks:N0} 次，繞過好幾張書桌啦！");
        }

        string favoriteApp = topApp != null ? $"最常陪伴你的是「{topApp.DisplayName}」，" : "";
        return ("hachiware", "小八貓", "節奏剛剛好的一天",
            $"{favoriteApp}一共敲了 {totalKeys:N0} 下鍵盤、點了 {totalClicks:N0} 次滑鼠，繼續保持好步調！");
    }
}
