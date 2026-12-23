// src/ChiikawaDesktopPet.Core/Stats/AchievementCatalog.cs
using System;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core.Stats;

public enum AchievementMetricKind
{
    TotalKeyPresses,
    TotalClicks,
    TotalMouseMeters,
    TotalActiveSeconds,
    LongestStreakDays,
    LateNightActivity,
    HolidayVisit
}

public sealed record AchievementDefinition(
    string Id,
    string Title,
    string Description,
    string BadgeEmoji,
    AchievementMetricKind Metric,
    double TargetValue,
    string SpeakerId,
    string SpeakerName,
    string UnlockMessage,
    string PreferredAnimation);

public static class AchievementCatalog
{
    public static IReadOnlyList<AchievementDefinition> All { get; } =
    [
        new("keys_1k", "鍵盤暖身完成", "累計敲擊鍵盤達 1,000 次", "⌨️", AchievementMetricKind.TotalKeyPresses, 1_000,
            "chiikawa", "吉伊卡哇", "哇！已經敲了 1,000 下鍵盤呢！好厲害！", "yay"),
        new("keys_10k", "手指飛舞中", "累計敲擊鍵盤達 10,000 次", "🎹", AchievementMetricKind.TotalKeyPresses, 10_000,
            "usagi", "烏薩奇", "呀哈！突破 10,000 下鍵盤啦！", "dance"),
        new("keys_100k", "打字小達人", "累計敲擊鍵盤達 100,000 次", "🔥", AchievementMetricKind.TotalKeyPresses, 100_000,
            "usagi", "烏薩奇", "烏拉！十萬次敲擊達成，鍵盤都在閃閃發光！", "cheer"),
        new("keys_1m", "百萬鍵位傳說", "累計敲擊鍵盤達 1,000,000 次", "👑", AchievementMetricKind.TotalKeyPresses, 1_000_000,
            "hachiware", "小八貓", "居然突破一百萬次敲擊了！根本是傳說等級！", "party"),

        new("clicks_10k", "點點樂高手", "累計滑鼠點擊達 10,000 次", "🖱️", AchievementMetricKind.TotalClicks, 10_000,
            "chiikawa", "吉伊卡哇", "不知不覺點了一萬下滑鼠喔～手腕記得放鬆！", "wave"),

        new("mouse_100m", "桌墊小散步", "滑鼠移動里程達 100 公尺", "🐾", AchievementMetricKind.TotalMouseMeters, 100,
            "hachiware", "小八貓", "滑鼠已經散步 100 公尺囉！", "sparkle"),
        new("mouse_1km", "滑鼠慢跑選手", "滑鼠移動里程達 1 公里", "🏃", AchievementMetricKind.TotalMouseMeters, 1_000,
            "usagi", "烏薩奇", "滑鼠跑完 1 公里啦！呀哈！", "bounce"),
        new("mouse_10km", "桌面馬拉松", "滑鼠移動里程達 10 公里", "🏅", AchievementMetricKind.TotalMouseMeters, 10_000,
            "hachiware", "小八貓", "累計移動 10 公里！繞了書桌好多好多圈呢！", "cheer"),

        new("active_10h", "並肩十小時", "累計螢幕活躍時間達 10 小時", "⏱️", AchievementMetricKind.TotalActiveSeconds, 36_000,
            "chiikawa", "吉伊卡哇", "謝謝你陪吉伊卡哇一起度過 10 小時！", "heart"),
        new("active_100h", "百小時好夥伴", "累計螢幕活躍時間達 100 小時", "🌟", AchievementMetricKind.TotalActiveSeconds, 360_000,
            "hachiware", "小八貓", "我們已經並肩作戰 100 小時囉！", "hug"),

        new("streak_3d", "三日小習慣", "連續 3 天活躍", "🌱", AchievementMetricKind.LongestStreakDays, 3,
            "chiikawa", "吉伊卡哇", "連續 3 天都見到你，真開心！", "yay"),
        new("streak_7d", "一週全勤獎", "連續 7 天活躍", "📅", AchievementMetricKind.LongestStreakDays, 7,
            "hachiware", "小八貓", "連續一週每天都有來喔！太棒了！", "cheer"),
        new("streak_30d", "月度恆心王", "連續 30 天活躍", "🏆", AchievementMetricKind.LongestStreakDays, 30,
            "usagi", "烏薩奇", "連續 30 天！頒給你金色大獎牌！", "party"),

        new("night_owl", "深夜修仙貓頭鷹", "曾於凌晨 01:00–04:59 活躍", "🦉", AchievementMetricKind.LateNightActivity, 1,
            "hachiware", "小八貓", "半夜還在奮鬥呀～解鎖貓頭鷹徽章，但記得早點睡喔！", "sleep"),
        new("holiday_visitor", "節日相伴回憶", "在特別的節日當天陪伴桌寵", "🎁", AchievementMetricKind.HolidayVisit, 1,
            "chiikawa", "吉伊卡哇", "節日這天也在這裡遇見你，好溫暖喔！", "sparkle")
    ];

    public static List<AchievementDefinition> EvaluateNewlyUnlocked(
        StatsLifetimeTotals totals,
        IReadOnlySet<string> alreadyUnlockedIds,
        bool isHolidayToday)
    {
        ArgumentNullException.ThrowIfNull(totals);
        ArgumentNullException.ThrowIfNull(alreadyUnlockedIds);

        var unlocked = new List<AchievementDefinition>();
        foreach (var def in All)
        {
            if (alreadyUnlockedIds.Contains(def.Id)) continue;
            if (IsAchieved(def, totals, isHolidayToday))
            {
                unlocked.Add(def);
            }
        }
        return unlocked;
    }

    public static (double Ratio, string ProgressText) ComputeProgress(
        AchievementDefinition def,
        StatsLifetimeTotals totals,
        bool isUnlocked)
    {
        if (isUnlocked)
        {
            return (1.0, "已解鎖");
        }

        double current = def.Metric switch
        {
            AchievementMetricKind.TotalKeyPresses => totals.TotalKeyPresses,
            AchievementMetricKind.TotalClicks => totals.TotalClicks,
            AchievementMetricKind.TotalMouseMeters => totals.TotalMouseDistanceMeters,
            AchievementMetricKind.TotalActiveSeconds => totals.TotalActiveSeconds,
            AchievementMetricKind.LongestStreakDays => totals.LongestStreakDays,
            AchievementMetricKind.LateNightActivity => totals.HasLateNightActivity ? 1 : 0,
            AchievementMetricKind.HolidayVisit => 0,
            _ => 0
        };

        double ratio = def.TargetValue <= 0 ? 0 : Math.Clamp(current / def.TargetValue, 0.0, 1.0);
        string text = def.Metric switch
        {
            AchievementMetricKind.TotalMouseMeters => $"{ActivityReportBuilder.FormatDistance(current)} / {ActivityReportBuilder.FormatDistance(def.TargetValue)}",
            AchievementMetricKind.TotalActiveSeconds => $"{(long)(current / 3600)} / {(long)(def.TargetValue / 3600)} 小時",
            AchievementMetricKind.LongestStreakDays => $"{(long)current} / {(long)def.TargetValue} 天",
            AchievementMetricKind.LateNightActivity => "於凌晨 01:00–04:59 使用電腦",
            AchievementMetricKind.HolidayVisit => "於節日當天開啟並使用",
            _ => $"{(long)current:N0} / {(long)def.TargetValue:N0}"
        };

        return (ratio, text);
    }

    private static bool IsAchieved(AchievementDefinition def, StatsLifetimeTotals totals, bool isHolidayToday) =>
        def.Metric switch
        {
            AchievementMetricKind.TotalKeyPresses => totals.TotalKeyPresses >= def.TargetValue,
            AchievementMetricKind.TotalClicks => totals.TotalClicks >= def.TargetValue,
            AchievementMetricKind.TotalMouseMeters => totals.TotalMouseDistanceMeters >= def.TargetValue,
            AchievementMetricKind.TotalActiveSeconds => totals.TotalActiveSeconds >= def.TargetValue,
            AchievementMetricKind.LongestStreakDays => totals.LongestStreakDays >= def.TargetValue,
            AchievementMetricKind.LateNightActivity => totals.HasLateNightActivity,
            AchievementMetricKind.HolidayVisit => isHolidayToday && totals.TotalActiveSeconds > 0,
            _ => false
        };
}
