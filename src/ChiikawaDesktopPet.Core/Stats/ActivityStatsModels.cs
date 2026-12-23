// src/ChiikawaDesktopPet.Core/Stats/ActivityStatsModels.cs
using System;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core.Stats;

public enum MouseClickKind
{
    Left,
    Right,
    Middle,
    Other
}

public enum StatsRepositoryOpenStatus
{
    Ready,
    LockedOrIoError,
    CorruptRecovered,
    Failed
}

public sealed record DailySummaryRecord(
    DateOnly Date,
    long ActiveSeconds,
    long KeyPresses,
    long LeftClicks,
    long RightClicks,
    long MiddleClicks,
    long OtherClicks,
    long WheelScrolls,
    double MouseDistancePx,
    double MouseDistanceMeters)
{
    public long TotalClicks => LeftClicks + RightClicks + MiddleClicks + OtherClicks;
}

public sealed record HourlyActivityRecord(
    int Hour,
    long ActiveSeconds,
    long KeyPresses,
    long MouseClicks);

public sealed record AppUsageRecord(
    string ProcessName,
    string DisplayName,
    long ActiveSeconds);

public sealed record KeyCountRecord(
    int VkCode,
    string KeyLabel,
    long PressCount);

public sealed record ShortcutCountRecord(
    string Combo,
    long PressCount);

public sealed class DailyDelta
{
    public long ActiveSeconds { get; set; }
    public long KeyPresses { get; set; }
    public long LeftClicks { get; set; }
    public long RightClicks { get; set; }
    public long MiddleClicks { get; set; }
    public long OtherClicks { get; set; }
    public long WheelScrolls { get; set; }
    public double MouseDistancePx { get; set; }
    public double MouseDistanceMeters { get; set; }

    public bool IsEmpty =>
        ActiveSeconds == 0 &&
        KeyPresses == 0 &&
        LeftClicks == 0 &&
        RightClicks == 0 &&
        MiddleClicks == 0 &&
        OtherClicks == 0 &&
        WheelScrolls == 0 &&
        MouseDistancePx == 0 &&
        MouseDistanceMeters == 0;
}

public sealed class HourlyDelta
{
    public long ActiveSeconds { get; set; }
    public long KeyPresses { get; set; }
    public long MouseClicks { get; set; }
}

public sealed class AppUsageDelta
{
    public string DisplayName { get; set; } = string.Empty;
    public long ActiveSeconds { get; set; }
}

public sealed class ActivityStatsDelta
{
    public Dictionary<DateOnly, DailyDelta> Daily { get; } = new();
    public Dictionary<(DateOnly Date, int Hour), HourlyDelta> Hourly { get; } = new();
    public Dictionary<(DateOnly Date, string ProcessName), AppUsageDelta> AppUsage { get; } = new();
    public Dictionary<(DateOnly Date, int VkCode), long> KeyCounts { get; } = new();
    public Dictionary<(DateOnly Date, string Combo), long> ShortcutCounts { get; } = new();

    public bool IsEmpty =>
        Daily.Count == 0 &&
        Hourly.Count == 0 &&
        AppUsage.Count == 0 &&
        KeyCounts.Count == 0 &&
        ShortcutCounts.Count == 0;
}

public sealed record UnlockedAchievementRecord(
    string AchievementId,
    string UnlockedAtUtc);

public sealed record StatsLifetimeTotals(
    long TotalActiveSeconds,
    long TotalKeyPresses,
    long TotalClicks,
    long TotalWheelScrolls,
    double TotalMouseDistanceMeters,
    int TotalActiveDays,
    int CurrentStreakDays,
    int LongestStreakDays,
    bool HasLateNightActivity);

public sealed record DailyHourlyExportRecord(
    DateOnly Date,
    int Hour,
    long ActiveSeconds,
    long KeyPresses,
    long MouseClicks);

public sealed record DailyAppUsageExportRecord(
    DateOnly Date,
    string ProcessName,
    string DisplayName,
    long ActiveSeconds);

public sealed record DailyKeyCountExportRecord(
    DateOnly Date,
    int VkCode,
    long PressCount);

public sealed record DailyShortcutCountExportRecord(
    DateOnly Date,
    string Combo,
    long PressCount);

public sealed record StatsImportResult(
    bool Success,
    string? ErrorMessage,
    int DailySummaryCount = 0,
    int AppUsageCount = 0,
    int AchievementCount = 0);

public sealed record StatsMaintenanceResult(
    bool Success,
    long BytesBefore,
    long BytesAfter,
    int PrunedRowCount = 0,
    string? ErrorMessage = null);

public sealed class StatsExportBundle
{
    public string ExportedAtUtc { get; set; } = string.Empty;
    public int SchemaVersion { get; set; } = 3;
    public List<DailySummaryRecord> DailySummaries { get; set; } = new();
    public List<AppUsageRecord> TopApps { get; set; } = new();
    public List<KeyCountRecord> KeyCounts { get; set; } = new();
    public List<ShortcutCountRecord> ShortcutCounts { get; set; } = new();
    public List<UnlockedAchievementRecord> UnlockedAchievements { get; set; } = new();

    // Schema v3 full-fidelity per-day tables for lossless import/restore
    public List<DailyHourlyExportRecord>? DailyHourlyActivities { get; set; }
    public List<DailyAppUsageExportRecord>? DailyAppUsages { get; set; }
    public List<DailyKeyCountExportRecord>? DailyKeyCounts { get; set; }
    public List<DailyShortcutCountExportRecord>? DailyShortcutCounts { get; set; }
}
