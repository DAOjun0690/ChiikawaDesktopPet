// src/ChiikawaDesktopPet.Core/HealthReminderSettings.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace ChiikawaDesktopPet.Core;

public sealed class AppQuotaRule
{
    private string _processName = string.Empty;
    private int _dailyLimitMinutes = 60;

    public string ProcessName
    {
        get => _processName;
        set => _processName = ActivityStatsSettings.NormalizeProcessName(value);
    }

    public int DailyLimitMinutes
    {
        get => _dailyLimitMinutes;
        set => _dailyLimitMinutes = Math.Clamp(value, 1, 1440);
    }
}

public sealed class HealthReminderSettings
{
    private int _sedentaryIntervalMinutes = 60;
    private int _eyeCareIntervalMinutes = 20;
    private int _lateNightStartHour = 23;
    private int _lateNightRepeatMinutes = 60;
    private int _eveningWrapUpHour = 21;
    private List<AppQuotaRule> _appDailyQuotas = new();

    public bool EnableSedentaryReminder { get; set; } = true;

    public int SedentaryIntervalMinutes
    {
        get => _sedentaryIntervalMinutes;
        set => _sedentaryIntervalMinutes = Math.Clamp(value, 15, 240);
    }

    public bool EnableEyeCareReminder { get; set; } = true;

    public int EyeCareIntervalMinutes
    {
        get => _eyeCareIntervalMinutes;
        set => _eyeCareIntervalMinutes = Math.Clamp(value, 10, 120);
    }

    public bool EnableLateNightReminder { get; set; } = true;

    public int LateNightStartHour
    {
        get => _lateNightStartHour;
        set => _lateNightStartHour = Math.Clamp(value, 20, 23);
    }

    public int LateNightRepeatMinutes
    {
        get => _lateNightRepeatMinutes;
        set => _lateNightRepeatMinutes = Math.Clamp(value, 15, 180);
    }

    public bool SuppressInFullscreen { get; set; } = true;

    public bool EnablePetReactions { get; set; } = true;

    public bool EnableAchievements { get; set; } = true;

    public bool EnableHolidayEasterEggs { get; set; } = true;

    public bool EnableEveningWrapUp { get; set; } = true;

    public int EveningWrapUpHour
    {
        get => _eveningWrapUpHour;
        set => _eveningWrapUpHour = Math.Clamp(value, 17, 23);
    }

    public string LastEveningWrapUpDate { get; set; } = string.Empty;

    public List<AppQuotaRule> AppDailyQuotas
    {
        get => _appDailyQuotas;
        set => _appDailyQuotas = NormalizeQuotas(value);
    }

    public AppQuotaRule? FindAppQuota(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName)) return null;
        string normalized = ActivityStatsSettings.NormalizeProcessName(processName);
        for (int i = 0; i < _appDailyQuotas.Count; i++)
        {
            if (string.Equals(_appDailyQuotas[i].ProcessName, normalized, StringComparison.OrdinalIgnoreCase))
            {
                return _appDailyQuotas[i];
            }
        }
        return null;
    }

    public bool SetAppQuota(string processName, int dailyLimitMinutes)
    {
        string normalized = ActivityStatsSettings.NormalizeProcessName(processName);
        if (string.IsNullOrEmpty(normalized)) return false;

        int clamped = Math.Clamp(dailyLimitMinutes, 1, 1440);
        var existing = FindAppQuota(normalized);
        if (existing != null)
        {
            if (existing.DailyLimitMinutes == clamped) return false;
            existing.DailyLimitMinutes = clamped;
            return true;
        }

        _appDailyQuotas.Add(new AppQuotaRule
        {
            ProcessName = normalized,
            DailyLimitMinutes = clamped
        });
        _appDailyQuotas.Sort((a, b) => string.Compare(a.ProcessName, b.ProcessName, StringComparison.OrdinalIgnoreCase));
        return true;
    }

    public bool RemoveAppQuota(string processName)
    {
        string normalized = ActivityStatsSettings.NormalizeProcessName(processName);
        return _appDailyQuotas.RemoveAll(q => string.Equals(q.ProcessName, normalized, StringComparison.OrdinalIgnoreCase)) > 0;
    }

    private static List<AppQuotaRule> NormalizeQuotas(List<AppQuotaRule>? rules)
    {
        if (rules == null || rules.Count == 0) return new List<AppQuotaRule>();
        var byProc = new Dictionary<string, AppQuotaRule>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in rules)
        {
            if (rule == null) continue;
            string proc = ActivityStatsSettings.NormalizeProcessName(rule.ProcessName);
            if (string.IsNullOrEmpty(proc)) continue;
            byProc[proc] = new AppQuotaRule
            {
                ProcessName = proc,
                DailyLimitMinutes = Math.Clamp(rule.DailyLimitMinutes, 1, 1440)
            };
        }
        return byProc.Values.OrderBy(q => q.ProcessName, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
