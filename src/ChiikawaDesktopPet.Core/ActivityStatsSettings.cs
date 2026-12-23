// src/ChiikawaDesktopPet.Core/ActivityStatsSettings.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace ChiikawaDesktopPet.Core;

public sealed class ActivityStatsSettings
{
    public const int MinIdleThresholdSeconds = 30;
    public const int MaxIdleThresholdSeconds = 3600;
    public const int DefaultIdleThresholdSeconds = 300;
    public const double DefaultMetersPerPixel = 0.0002645833; // ~96 DPI (25.4mm / 96 / 1000)

    private int _idleThresholdSeconds = DefaultIdleThresholdSeconds;
    private List<string> _excludedProcesses = new();

    public bool IsEnabled { get; set; } = true;

    public int IdleThresholdSeconds
    {
        get => _idleThresholdSeconds;
        set => _idleThresholdSeconds = Math.Clamp(value, MinIdleThresholdSeconds, MaxIdleThresholdSeconds);
    }

    public bool IgnoreIdleOnFullscreen { get; set; } = true;

    public bool IgnoreIdleOnAudioPlayback { get; set; } = true;

    public bool EnableMorningGreeting { get; set; } = true;

    public string LastMorningGreetingDate { get; set; } = string.Empty;

    public List<string> ExcludedProcesses
    {
        get => _excludedProcesses;
        set => _excludedProcesses = NormalizeProcessList(value);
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
}
