// src/ChiikawaDesktopPet.Core/Stats/DailyMilestoneTracker.cs
using System;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core.Stats;

public sealed record DailyMilestoneNotification(
    string Id,
    string Title,
    string Message,
    string SpeakerId,
    string SpeakerName,
    string PreferredAnimation);

/// <summary>
/// Tracks intra-day key-press and active-time milestones so on-screen pets can proactively cheer
/// once per milestone per day without repeating after app restarts.
/// </summary>
public sealed class DailyMilestoneTracker
{
    private sealed record MilestoneRule(
        string Id,
        bool IsKeyCount,
        long Threshold,
        string Title,
        string Message,
        string SpeakerId,
        string SpeakerName,
        string PreferredAnimation);

    private static readonly MilestoneRule[] Rules =
    [
        new("daily_keys_1k", IsKeyCount: true, 1_000,
            "⌨️ 今日敲擊突破 1,000 次！",
            "暖身完成～今天的手感很不錯喔！",
            "chiikawa", "吉伊卡哇", "yay"),
        new("daily_keys_5k", IsKeyCount: true, 5_000,
            "🎹 今日敲擊突破 5,000 次！",
            "呀哈！打字節奏超快，記得甩甩手腕喔！",
            "usagi", "烏薩奇", "dance"),
        new("daily_keys_10k", IsKeyCount: true, 10_000,
            "🔥 今日敲擊突破 10,000 次！",
            "烏拉！今天火力全開破萬擊，太猛啦！",
            "usagi", "烏薩奇", "party"),
        new("daily_active_2h", IsKeyCount: false, 7_200,
            "⏱️ 今日已專注 2 小時！",
            "很努力呢！趁機喝口水伸個懶腰吧～",
            "chiikawa", "吉伊卡哇", "cheer"),
        new("daily_active_4h", IsKeyCount: false, 14_400,
            "🌟 今日已專注 4 小時！",
            "超級認真的半天！吉伊卡哇幫你拍拍手！",
            "chiikawa", "吉伊卡哇", "sparkle")
    ];

    private DateOnly _trackedDate;
    private readonly HashSet<string> _triggeredIds = new(StringComparer.Ordinal);

    public DailyMilestoneTracker(DateOnly initialDate)
    {
        _trackedDate = initialDate;
    }

    /// <summary>
    /// Marks milestones already reached today as triggered (used at startup so restarting
    /// the app does not replay earlier milestones from the same day).
    /// </summary>
    public void Seed(DateOnly date, long todayKeyPresses, long todayActiveSeconds)
    {
        ResetIfDateChanged(date);
        for (int i = 0; i < Rules.Length; i++)
        {
            var rule = Rules[i];
            long value = rule.IsKeyCount ? todayKeyPresses : todayActiveSeconds;
            if (value >= rule.Threshold)
            {
                _triggeredIds.Add(rule.Id);
            }
        }
    }

    public void Reset(DateOnly date)
    {
        _trackedDate = date;
        _triggeredIds.Clear();
    }

    public List<DailyMilestoneNotification> Evaluate(DateOnly date, long todayKeyPresses, long todayActiveSeconds)
    {
        ResetIfDateChanged(date);

        var reached = new List<DailyMilestoneNotification>();
        for (int i = 0; i < Rules.Length; i++)
        {
            var rule = Rules[i];
            if (_triggeredIds.Contains(rule.Id)) continue;

            long value = rule.IsKeyCount ? todayKeyPresses : todayActiveSeconds;
            if (value >= rule.Threshold)
            {
                _triggeredIds.Add(rule.Id);
                reached.Add(new DailyMilestoneNotification(
                    rule.Id,
                    rule.Title,
                    rule.Message,
                    rule.SpeakerId,
                    rule.SpeakerName,
                    rule.PreferredAnimation));
            }
        }

        return reached;
    }

    private void ResetIfDateChanged(DateOnly date)
    {
        if (date != _trackedDate)
        {
            _trackedDate = date;
            _triggeredIds.Clear();
        }
    }
}
