// src/ChiikawaDesktopPet.Core.Tests/PetPositionResolverTests.cs
using System.Collections.Generic;
using ChiikawaDesktopPet.Core;
using Xunit;

namespace ChiikawaDesktopPet.Core.Tests;

public class PetPositionResolverTests
{
    private static readonly IReadOnlyList<MonitorWorkArea> DualMonitors =
    [
        new MonitorWorkArea(@"\\.\DISPLAY1", IsPrimary: true, Left: 0, Top: 0, Right: 1920, Bottom: 1040),
        new MonitorWorkArea(@"\\.\DISPLAY2", IsPrimary: false, Left: 1920, Top: 0, Right: 3840, Bottom: 1040)
    ];

    [Fact]
    public void ComputeRelativeX_ReturnsNormalizedRatioWithinTravelRange()
    {
        var monitor = DualMonitors[1]; // [1920..3840], width = 1920, travel = 1720 for petWidth = 200
        Assert.Equal(0.0, PetPositionResolver.ComputeRelativeX(1920, 200, monitor), 4);
        Assert.Equal(0.5, PetPositionResolver.ComputeRelativeX(2780, 200, monitor), 4);
        Assert.Equal(1.0, PetPositionResolver.ComputeRelativeX(3640, 200, monitor), 4);
        Assert.Equal(0.0, PetPositionResolver.ComputeRelativeX(1500, 200, monitor), 4);
        Assert.Equal(1.0, PetPositionResolver.ComputeRelativeX(4000, 200, monitor), 4);
    }

    [Fact]
    public void TryResolveRestorePosition_OldProfileWithoutPosition_ReturnsFalse()
    {
        var profile = new CharacterProfileItem { CharacterName = "chiikawa" };

        bool ok = PetPositionResolver.TryResolveRestorePosition(profile, 200, 200, DualMonitors, out _);

        Assert.False(ok);
    }

    [Fact]
    public void TryResolveRestorePosition_MatchingSecondaryMonitor_RestoresExactXAndGroundY()
    {
        var profile = new CharacterProfileItem
        {
            CharacterName = "hachiware",
            MonitorDeviceName = @"\\.\DISPLAY2",
            PositionX = 2500,
            MonitorRelativeX = 0.3372
        };

        bool ok = PetPositionResolver.TryResolveRestorePosition(profile, 200, 180, DualMonitors, out var resolved);

        Assert.True(ok);
        Assert.Equal(@"\\.\DISPLAY2", resolved.MonitorDeviceName);
        Assert.Equal(2500, resolved.Left);
        Assert.Equal(1040 - 180, resolved.Top);
    }

    [Fact]
    public void TryResolveRestorePosition_MonitorRearrangedToLeft_UsesRelativeXOnSameMonitor()
    {
        IReadOnlyList<MonitorWorkArea> rearranged =
        [
            new MonitorWorkArea(@"\\.\DISPLAY1", IsPrimary: true, Left: 0, Top: 0, Right: 1920, Bottom: 1040),
            new MonitorWorkArea(@"\\.\DISPLAY2", IsPrimary: false, Left: -1920, Top: 0, Right: 0, Bottom: 1040)
        ];

        var profile = new CharacterProfileItem
        {
            CharacterName = "usagi",
            MonitorDeviceName = @"\\.\DISPLAY2",
            PositionX = 2780, // stale coordinate from when DISPLAY2 was on the right
            MonitorRelativeX = 0.5
        };

        bool ok = PetPositionResolver.TryResolveRestorePosition(profile, 200, 180, rearranged, out var resolved);

        Assert.True(ok);
        Assert.Equal(@"\\.\DISPLAY2", resolved.MonitorDeviceName);
        // -1920 + 0.5 * (1920 - 200) = -1920 + 860 = -1060
        Assert.Equal(-1060, resolved.Left);
        Assert.Equal(1040 - 180, resolved.Top);
    }

    [Fact]
    public void TryResolveRestorePosition_MonitorDisconnected_FallsBackToPrimaryUsingRelativeX()
    {
        IReadOnlyList<MonitorWorkArea> primaryOnly =
        [
            new MonitorWorkArea(@"\\.\DISPLAY1", IsPrimary: true, Left: 0, Top: 0, Right: 1920, Bottom: 1040)
        ];

        var profile = new CharacterProfileItem
        {
            CharacterName = "momonga",
            MonitorDeviceName = @"\\.\DISPLAY2",
            PositionX = 2780,
            MonitorRelativeX = 0.5
        };

        bool ok = PetPositionResolver.TryResolveRestorePosition(profile, 200, 180, primaryOnly, out var resolved);

        Assert.True(ok);
        Assert.Equal(@"\\.\DISPLAY1", resolved.MonitorDeviceName);
        // 0 + 0.5 * (1920 - 200) = 860
        Assert.Equal(860, resolved.Left);
        Assert.Equal(1040 - 180, resolved.Top);
    }

    [Fact]
    public void TryResolveRestorePosition_PositionNearRightEdge_ClampsInsideMonitorWorkingArea()
    {
        var profile = new CharacterProfileItem
        {
            CharacterName = "chiikawa",
            MonitorDeviceName = @"\\.\DISPLAY1",
            PositionX = 1900,
            MonitorRelativeX = 1.0
        };

        bool ok = PetPositionResolver.TryResolveRestorePosition(profile, 200, 180, DualMonitors, out var resolved);

        Assert.True(ok);
        Assert.Equal(1720, resolved.Left);
        Assert.Equal(860, resolved.Top);
    }

    [Fact]
    public void TryResolveRestorePosition_OnlyPositionXProvided_FindsContainingMonitor()
    {
        var profile = new CharacterProfileItem
        {
            CharacterName = "chiikawa",
            PositionX = 2200
        };

        bool ok = PetPositionResolver.TryResolveRestorePosition(profile, 200, 180, DualMonitors, out var resolved);

        Assert.True(ok);
        Assert.Equal(@"\\.\DISPLAY2", resolved.MonitorDeviceName);
        Assert.Equal(2200, resolved.Left);
        Assert.Equal(860, resolved.Top);
    }
}
