// src/ChiikawaDesktopPet.Core/PetPositionResolver.cs
using System;
using System.Collections.Generic;
using System.Linq;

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

        MonitorWorkArea? byName = hasMonitorName
            ? monitors.Cast<MonitorWorkArea?>().FirstOrDefault(m => string.Equals(m!.Value.DeviceName, profile.MonitorDeviceName, StringComparison.OrdinalIgnoreCase))
            : null;
        MonitorWorkArea? byPosition = !hasMonitorName && hasPositionX
            ? monitors.Cast<MonitorWorkArea?>().FirstOrDefault(m => profile.PositionX!.Value >= m!.Value.Left && profile.PositionX.Value < m.Value.Right)
            : null;
        bool matchedByName = byName.HasValue;
        MonitorWorkArea targetMonitor = byName
            ?? byPosition
            ?? monitors.Cast<MonitorWorkArea?>().FirstOrDefault(m => m!.Value.IsPrimary)
            ?? monitors[0];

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
