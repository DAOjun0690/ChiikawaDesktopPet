// src/ChiikawaDesktopPet.Core/Stats/AppCategoryCatalog.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace ChiikawaDesktopPet.Core.Stats;

public enum AppCategory
{
    Work,
    Communication,
    Browser,
    Entertainment,
    Other
}

public sealed record AppCategoryMeta(
    AppCategory Category,
    string Key,
    string DisplayName,
    string Emoji,
    string HexColor);

public sealed record AppCategoryBreakdownRecord(
    AppCategory Category,
    string DisplayName,
    string Emoji,
    string HexColor,
    long ActiveSeconds,
    double SharePercent,
    int AppCount);

/// <summary>
/// Maps Windows executable names to user-friendly activity categories with sensible built-in
/// defaults and support for per-app user overrides.
/// </summary>
public static class AppCategoryCatalog
{
    public static IReadOnlyList<AppCategoryMeta> All { get; } =
    [
        new(AppCategory.Work, "work", "工作與開發", "💼", "#4E8EE9"),
        new(AppCategory.Communication, "communication", "溝通與會議", "💬", "#49B675"),
        new(AppCategory.Browser, "browser", "瀏覽與研究", "🌐", "#F2995A"),
        new(AppCategory.Entertainment, "entertainment", "娛樂與影音", "🎮", "#B975E6"),
        new(AppCategory.Other, "other", "其他與系統", "📦", "#B0A295")
    ];

    private static readonly Dictionary<string, AppCategory> BuiltInDefaults = new(StringComparer.OrdinalIgnoreCase)
    {
        // Work & Development
        ["code.exe"] = AppCategory.Work,
        ["devenv.exe"] = AppCategory.Work,
        ["rider64.exe"] = AppCategory.Work,
        ["idea64.exe"] = AppCategory.Work,
        ["pycharm64.exe"] = AppCategory.Work,
        ["webstorm64.exe"] = AppCategory.Work,
        ["cursor.exe"] = AppCategory.Work,
        ["windsurf.exe"] = AppCategory.Work,
        ["antigravity.exe"] = AppCategory.Work,
        ["windowsterminal.exe"] = AppCategory.Work,
        ["wt.exe"] = AppCategory.Work,
        ["pwsh.exe"] = AppCategory.Work,
        ["powershell.exe"] = AppCategory.Work,
        ["cmd.exe"] = AppCategory.Work,
        ["excel.exe"] = AppCategory.Work,
        ["winword.exe"] = AppCategory.Work,
        ["powerpnt.exe"] = AppCategory.Work,
        ["onenote.exe"] = AppCategory.Work,
        ["notion.exe"] = AppCategory.Work,
        ["obsidian.exe"] = AppCategory.Work,
        ["figma.exe"] = AppCategory.Work,
        ["notepad++.exe"] = AppCategory.Work,
        ["notepad.exe"] = AppCategory.Work,
        ["postman.exe"] = AppCategory.Work,
        ["dbeaver.exe"] = AppCategory.Work,
        ["ssms.exe"] = AppCategory.Work,
        ["docker desktop.exe"] = AppCategory.Work,

        // Communication & Meetings
        ["teams.exe"] = AppCategory.Communication,
        ["ms-teams.exe"] = AppCategory.Communication,
        ["slack.exe"] = AppCategory.Communication,
        ["discord.exe"] = AppCategory.Communication,
        ["line.exe"] = AppCategory.Communication,
        ["zoom.exe"] = AppCategory.Communication,
        ["telegram.exe"] = AppCategory.Communication,
        ["wechat.exe"] = AppCategory.Communication,
        ["outlook.exe"] = AppCategory.Communication,
        ["olk.exe"] = AppCategory.Communication,
        ["thunderbird.exe"] = AppCategory.Communication,

        // Browsers & Research
        ["chrome.exe"] = AppCategory.Browser,
        ["msedge.exe"] = AppCategory.Browser,
        ["firefox.exe"] = AppCategory.Browser,
        ["brave.exe"] = AppCategory.Browser,
        ["opera.exe"] = AppCategory.Browser,
        ["arc.exe"] = AppCategory.Browser,
        ["vivaldi.exe"] = AppCategory.Browser,

        // Entertainment & Media
        ["steam.exe"] = AppCategory.Entertainment,
        ["steamwebhelper.exe"] = AppCategory.Entertainment,
        ["epicgameslauncher.exe"] = AppCategory.Entertainment,
        ["spotify.exe"] = AppCategory.Entertainment,
        ["vlc.exe"] = AppCategory.Entertainment,
        ["potplayermini64.exe"] = AppCategory.Entertainment,
        ["mpv.exe"] = AppCategory.Entertainment,
        ["music.ui.exe"] = AppCategory.Entertainment,
        ["netflix.exe"] = AppCategory.Entertainment,
        ["genshinimpact.exe"] = AppCategory.Entertainment,
        ["leagueclientux.exe"] = AppCategory.Entertainment,
        ["valorant.exe"] = AppCategory.Entertainment,
        ["minecraft.exe"] = AppCategory.Entertainment
    };

    public static AppCategoryMeta GetMeta(AppCategory category)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (All[i].Category == category) return All[i];
        }
        return All[^1];
    }

    public static bool TryParseKey(string? key, out AppCategory category)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            string trimmed = key.Trim();
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Key, trimmed, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(All[i].Category.ToString(), trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    category = All[i].Category;
                    return true;
                }
            }
        }

        category = AppCategory.Other;
        return false;
    }

    public static AppCategory ResolveCategory(
        string? processName,
        IReadOnlyDictionary<string, string>? userOverrides = null)
    {
        string normalized = ActivityStatsSettings.NormalizeProcessName(processName);
        if (string.IsNullOrEmpty(normalized)) return AppCategory.Other;

        if (userOverrides != null &&
            userOverrides.TryGetValue(normalized, out string? overrideKey) &&
            TryParseKey(overrideKey, out var customCategory))
        {
            return customCategory;
        }

        if (BuiltInDefaults.TryGetValue(normalized, out var builtIn))
        {
            return builtIn;
        }

        return AppCategory.Other;
    }

    public static List<AppCategoryBreakdownRecord> AggregateByCategory(
        IReadOnlyList<AppUsageRecord> apps,
        IReadOnlyDictionary<string, string>? userOverrides = null)
    {
        if (apps == null || apps.Count == 0)
        {
            return new List<AppCategoryBreakdownRecord>();
        }

        var totals = new Dictionary<AppCategory, (long Seconds, int Count)>();
        long grandTotal = 0;

        for (int i = 0; i < apps.Count; i++)
        {
            var app = apps[i];
            if (app.ActiveSeconds <= 0) continue;

            var cat = ResolveCategory(app.ProcessName, userOverrides);
            totals.TryGetValue(cat, out var prev);
            totals[cat] = (prev.Seconds + app.ActiveSeconds, prev.Count + 1);
            grandTotal += app.ActiveSeconds;
        }

        if (grandTotal <= 0)
        {
            return new List<AppCategoryBreakdownRecord>();
        }

        return totals
            .OrderByDescending(kv => kv.Value.Seconds)
            .Select(kv =>
            {
                var meta = GetMeta(kv.Key);
                double share = Math.Round(kv.Value.Seconds * 100.0 / grandTotal, 1);
                return new AppCategoryBreakdownRecord(
                    meta.Category,
                    meta.DisplayName,
                    meta.Emoji,
                    meta.HexColor,
                    kv.Value.Seconds,
                    share,
                    kv.Value.Count);
            })
            .ToList();
    }
}
