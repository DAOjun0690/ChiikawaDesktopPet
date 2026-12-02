// src/ChiikawaDesktopPet.Core/PetPositionResolver.cs
using System;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core;

public readonly record struct MonitorWorkArea(
    string DeviceName,
    bool IsPrimary,
    double Left,
    double Top,
    double Right,
    double Bottom)
{
    public double Width => Math.Max(0.0, Right - Left);
    public double Height => Math.Max(0.0, Bottom - Top);
}

public readonly record struct ResolvedPetPosition(
    double Left,
    double Top,
    string MonitorDeviceName);

public static class PetPositionResolver
{
    public static double ComputeRelativeX(double left, double petWidth, MonitorWorkArea monitor)
    {
        double travel = monitor.Width - Math.Max(0.0, petWidth);
        if (travel <= 0.0 || !double.IsFinite(left))
        {
            return 0.0;
        }

        return Math.Clamp((left - monitor.Left) / travel, 0.0, 1.0);
    }

    public static bool TryResolveRestorePosition(
        CharacterProfileItem profile,
        double petWidth,
        double petHeight,
        IReadOnlyList<MonitorWorkArea> monitors,
        out ResolvedPetPosition resolved)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(monitors);

        resolved = default;
        if (monitors.Count == 0)
        {
            return false;
        }

        bool hasPositionX = profile.PositionX.HasValue && double.IsFinite(profile.PositionX.Value);
        bool hasRelativeX = profile.MonitorRelativeX.HasValue && double.IsFinite(profile.MonitorRelativeX.Value);
        bool hasMonitorName = !string.IsNullOrWhiteSpace(profile.MonitorDeviceName);

        if (!hasPositionX && !hasRelativeX)
        {
            return false;
        }

        double safeWidth = Math.Max(0.0, petWidth);
        double safeHeight = Math.Max(0.0, petHeight);

        MonitorWorkArea targetMonitor = default;
        bool matchedByName = false;
        bool matchedMonitor = false;

        if (hasMonitorName)
        {
            for (int i = 0; i < monitors.Count; i++)
            {
                if (string.Equals(monitors[i].DeviceName, profile.MonitorDeviceName, StringComparison.OrdinalIgnoreCase))
                {
                    targetMonitor = monitors[i];
                    matchedByName = true;
                    matchedMonitor = true;
                    break;
                }
            }
        }
        else if (hasPositionX)
        {
            for (int i = 0; i < monitors.Count; i++)
            {
                if (profile.PositionX!.Value >= monitors[i].Left && profile.PositionX.Value < monitors[i].Right)
                {
                    targetMonitor = monitors[i];
                    matchedMonitor = true;
                    break;
                }
            }
        }

        if (!matchedMonitor)
        {
            targetMonitor = monitors[0];
            for (int i = 0; i < monitors.Count; i++)
            {
                if (monitors[i].IsPrimary)
                {
                    targetMonitor = monitors[i];
                    break;
                }
            }
        }

        double minX = targetMonitor.Left;
        double maxX = Math.Max(minX, targetMonitor.Right - safeWidth);
        double left;

        if ((matchedByName || !hasMonitorName) &&
            hasPositionX &&
            profile.PositionX!.Value >= targetMonitor.Left &&
            profile.PositionX.Value <= targetMonitor.Right)
        {
            left = Math.Clamp(profile.PositionX.Value, minX, maxX);
        }
        else if (hasRelativeX)
        {
            double ratio = Math.Clamp(profile.MonitorRelativeX!.Value, 0.0, 1.0);
            left = minX + ratio * Math.Max(0.0, targetMonitor.Width - safeWidth);
        }
        else
        {
            left = Math.Clamp(profile.PositionX!.Value, minX, maxX);
        }

        double top = Math.Max(targetMonitor.Top, targetMonitor.Bottom - safeHeight);
        resolved = new ResolvedPetPosition(Math.Round(left), Math.Round(top), targetMonitor.DeviceName);
        return true;
    }
}
