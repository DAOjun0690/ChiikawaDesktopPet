// src/ChiikawaDesktopPet.Core/ActivityStatsSettings.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace ChiikawaDesktopPet.Core;

[JsonConverter(typeof(JsonStringEnumConverter<AppFilterMode>))]
public enum AppFilterMode
{
    Blacklist = 0,
    Whitelist = 1
}

public sealed class ActivityStatsSettings
{
    public const int MinIdleThresholdSeconds = 30;
    public const int MaxIdleThresholdSeconds = 3600;
    public const int DefaultIdleThresholdSeconds = 300;
    public const int MinHiddenReminderDelayMinutes = 15;
    public const int MaxHiddenReminderDelayMinutes = 720;
    public const int DefaultHiddenReminderDelayMinutes = 120;
    public const int DefaultHiddenReminderDayStartHour = 8;
    public const int DefaultHiddenReminderDayEndHour = 20;
    public const double DefaultMetersPerPixel = 0.0002645833; // ~96 DPI (25.4mm / 96 / 1000)

    private int _idleThresholdSeconds = DefaultIdleThresholdSeconds;
    private int _hiddenReminderDelayMinutes = DefaultHiddenReminderDelayMinutes;
    private int _hiddenReminderDayStartHour = DefaultHiddenReminderDayStartHour;
    private int _hiddenReminderDayEndHour = DefaultHiddenReminderDayEndHour;
    private List<string> _excludedProcesses = new();
    private List<string> _whitelistProcesses = new();
    private Dictionary<string, string> _appCategoryOverrides = new(StringComparer.OrdinalIgnoreCase);

    public bool IsEnabled { get; set; } = true;

    public AppFilterMode FilterMode { get; set; } = AppFilterMode.Blacklist;

    public int IdleThresholdSeconds
    {
        get => _idleThresholdSeconds;
        set => _idleThresholdSeconds = Math.Clamp(value, MinIdleThresholdSeconds, MaxIdleThresholdSeconds);
    }

    public bool IgnoreIdleOnFullscreen { get; set; } = true;

    public bool IgnoreIdleOnAudioPlayback { get; set; } = true;

    public bool EnableMorningGreeting { get; set; } = true;

    public string LastMorningGreetingDate { get; set; } = string.Empty;

    public bool EnableHiddenReminder { get; set; } = true;

    public int HiddenReminderDelayMinutes
    {
        get => _hiddenReminderDelayMinutes;
        set => _hiddenReminderDelayMinutes = Math.Clamp(value, MinHiddenReminderDelayMinutes, MaxHiddenReminderDelayMinutes);
    }

    public int HiddenReminderDayStartHour
    {
        get => _hiddenReminderDayStartHour;
        set => _hiddenReminderDayStartHour = Math.Clamp(value, 0, 23);
    }

    public int HiddenReminderDayEndHour
    {
        get => _hiddenReminderDayEndHour;
        set => _hiddenReminderDayEndHour = Math.Clamp(value, 1, 24);
    }

    public string LastHiddenReminderDate { get; set; } = string.Empty;

    public HealthReminderSettings HealthReminders { get; set; } = new();

    public List<string> ExcludedProcesses
    {
        get => _excludedProcesses;
        set => _excludedProcesses = NormalizeProcessList(value);
    }

    public List<string> WhitelistProcesses
    {
        get => _whitelistProcesses;
        set => _whitelistProcesses = NormalizeProcessList(value);
    }

    [JsonIgnore]
    public bool IsWhitelistEmpty => FilterMode == AppFilterMode.Whitelist && _whitelistProcesses.Count == 0;

    public Dictionary<string, string> AppCategoryOverrides
    {
        get => _appCategoryOverrides;
        set => _appCategoryOverrides = NormalizeCategoryOverrides(value);
    }

    public bool SetAppCategoryOverride(string processName, string categoryKey)
    {
        string normalized = NormalizeProcessName(processName);
        if (string.IsNullOrEmpty(normalized)) return false;
        if (!Stats.AppCategoryCatalog.TryParseKey(categoryKey, out var category)) return false;

        string canonicalKey = Stats.AppCategoryCatalog.GetMeta(category).Key;
        if (_appCategoryOverrides.TryGetValue(normalized, out string? existing) &&
            string.Equals(existing, canonicalKey, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        _appCategoryOverrides[normalized] = canonicalKey;
        return true;
    }

    public bool RemoveAppCategoryOverride(string processName)
    {
        string normalized = NormalizeProcessName(processName);
        if (string.IsNullOrEmpty(normalized)) return false;
        return _appCategoryOverrides.Remove(normalized);
    }

    public double? MouseMetersPerPixelOverride { get; set; }

    public bool IsProcessExcluded(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName)) return false;
        string normalized = NormalizeProcessName(processName);
        for (int i = 0; i < _excludedProcesses.Count; i++)
        {
            if (string.Equals(_excludedProcesses[i], normalized, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public bool AddExcludedProcess(string processName)
    {
        string normalized = NormalizeProcessName(processName);
        if (string.IsNullOrEmpty(normalized)) return false;
        if (IsProcessExcluded(normalized)) return false;
        _excludedProcesses.Add(normalized);
        _excludedProcesses.Sort(StringComparer.OrdinalIgnoreCase);
        return true;
    }

    public bool RemoveExcludedProcess(string processName)
    {
        string normalized = NormalizeProcessName(processName);
        return _excludedProcesses.RemoveAll(p => string.Equals(p, normalized, StringComparison.OrdinalIgnoreCase)) > 0;
    }

    public bool IsProcessWhitelisted(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName)) return false;
        string normalized = NormalizeProcessName(processName);
        for (int i = 0; i < _whitelistProcesses.Count; i++)
        {
            if (string.Equals(_whitelistProcesses[i], normalized, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public bool AddWhitelistProcess(string processName)
    {
        string normalized = NormalizeProcessName(processName);
        if (string.IsNullOrEmpty(normalized)) return false;
        if (IsProcessWhitelisted(normalized)) return false;
        _whitelistProcesses.Add(normalized);
        _whitelistProcesses.Sort(StringComparer.OrdinalIgnoreCase);
        return true;
    }

    public bool RemoveWhitelistProcess(string processName)
    {
        string normalized = NormalizeProcessName(processName);
        return _whitelistProcesses.RemoveAll(p => string.Equals(p, normalized, StringComparison.OrdinalIgnoreCase)) > 0;
    }

    /// <summary>
    /// Evaluates whether the specified foreground process should be recorded under the active filter mode.
    /// In Whitelist mode, an empty whitelist strictly blocks all processes.
    /// </summary>
    public bool IsProcessAllowed(string? processName)
    {
        if (FilterMode == AppFilterMode.Whitelist)
        {
            if (_whitelistProcesses.Count == 0) return false;
            return IsProcessWhitelisted(processName);
        }

        return !IsProcessExcluded(processName);
    }

    public static string NormalizeProcessName(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName)) return string.Empty;
        string trimmed = processName.Trim().ToLowerInvariant();
        if (!trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            trimmed += ".exe";
        }
        return trimmed;
    }

    private static List<string> NormalizeProcessList(List<string>? items)
    {
        if (items == null || items.Count == 0) return new List<string>();
        return items
            .Select(NormalizeProcessName)
            .Where(s => !string.IsNullOrEmpty(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Dictionary<string, string> NormalizeCategoryOverrides(Dictionary<string, string>? map)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (map == null || map.Count == 0) return result;
        foreach (var kv in map)
        {
            string proc = NormalizeProcessName(kv.Key);
            if (string.IsNullOrEmpty(proc)) continue;
            if (Stats.AppCategoryCatalog.TryParseKey(kv.Value, out var cat))
            {
                result[proc] = Stats.AppCategoryCatalog.GetMeta(cat).Key;
            }
        }
        return result;
    }
}
