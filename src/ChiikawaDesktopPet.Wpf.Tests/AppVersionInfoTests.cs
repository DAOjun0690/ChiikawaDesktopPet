// src/ChiikawaDesktopPet.Wpf.Tests/AppVersionInfoTests.cs
using System;
using ChiikawaDesktopPet.Wpf;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class AppVersionInfoTests
{
    [Fact]
    public void Parse_CalVerWithFullGitSha_ExtractsVersionAndShortCommitHash()
    {
        var info = AppVersionInfo.Parse(
            informationalVersion: "2026.12.03+efeefdf1234567890abcdef",
            assemblyVersion: new Version(2026, 12, 3, 0),
            publishMode: "Framework-Dependent",
            runtimeDescription: ".NET 10.0.0",
            osDescription: "Microsoft Windows 10.0.22631");

        Assert.Equal("2026.12.03", info.Version);
        Assert.Equal("efeefdf", info.CommitHash);
        Assert.Equal("v2026.12.03", info.DisplayVersion);
        Assert.Equal("v2026.12.03 (efeefdf)", info.FullDisplayVersion);
        Assert.Equal("關於 / 版本 (v2026.12.03)", info.TrayMenuLabel);
        Assert.Equal("ChiikawaDesktopPet v2026.12.03", info.TrayTooltipText);
        Assert.Equal("輕量單檔版 (Framework-Dependent)", info.PublishModeDisplayName);
        Assert.Equal("v2026.12.03 (efeefdf) [Framework-Dependent]", info.FormatLogSummary());
    }

    [Fact]
    public void Parse_SameDayRevisionVersion_PreservesFourthSegment()
    {
        var info = AppVersionInfo.Parse(
            informationalVersion: "2026.12.03.1+9876543210",
            assemblyVersion: new Version(2026, 12, 3, 1),
            publishMode: "Self-Contained",
            runtimeDescription: ".NET 10.0.0",
            osDescription: "Windows");

        Assert.Equal("2026.12.03.1", info.Version);
        Assert.Equal("9876543", info.CommitHash);
        Assert.Equal("v2026.12.03.1", info.DisplayVersion);
        Assert.Equal("自包含獨立版 (Self-Contained)", info.PublishModeDisplayName);
    }

    [Fact]
    public void Parse_WithoutCommitHash_OmitsParenthesesInFullDisplayVersion()
    {
        var info = AppVersionInfo.Parse(
            informationalVersion: "2026.12.03",
            assemblyVersion: null,
            publishMode: null,
            runtimeDescription: ".NET 10.0.0",
            osDescription: "Windows");

        Assert.Null(info.CommitHash);
        Assert.Equal("v2026.12.03", info.FullDisplayVersion);
        Assert.Equal("開發建置 (Development)", info.PublishModeDisplayName);
    }

    [Fact]
    public void Parse_WithLeadingVPrefix_DoesNotDuplicateV()
    {
        var info = AppVersionInfo.Parse(
            informationalVersion: "v2026.12.03+abc1234",
            assemblyVersion: null,
            publishMode: "Development",
            runtimeDescription: ".NET 10.0.0",
            osDescription: "Windows");

        Assert.Equal("2026.12.03", info.Version);
        Assert.Equal("v2026.12.03", info.DisplayVersion);
    }

    [Fact]
    public void Parse_NullInformationalVersion_FallsBackToAssemblyVersion()
    {
        var info = AppVersionInfo.Parse(
            informationalVersion: null,
            assemblyVersion: new Version(2026, 12, 3, 2),
            publishMode: "Development",
            runtimeDescription: ".NET 10.0.0",
            osDescription: "Windows");

        Assert.Equal("2026.12.3.2", info.Version);
        Assert.Equal("v2026.12.3.2", info.DisplayVersion);
    }

    [Fact]
    public void TrayTooltipText_LongVersion_TruncatesToNotifyIconLimit()
    {
        string longVersion = "2026.12.03-super-long-preview-identifier-that-exceeds-sixty-three-chars";
        var info = AppVersionInfo.Parse(longVersion, null, "Development", ".NET 10.0.0", "Windows");

        Assert.True(info.TrayTooltipText.Length <= 63);
        Assert.StartsWith("ChiikawaDesktopPet v2026.12.03", info.TrayTooltipText);
    }

    [Fact]
    public void FormatClipboardText_IncludesAllKeyFields()
    {
        var info = AppVersionInfo.Parse(
            informationalVersion: "2026.12.03+efeefdf",
            assemblyVersion: null,
            publishMode: "Self-Contained",
            runtimeDescription: ".NET 10.0.0",
            osDescription: "Windows 11");

        string clipboard = info.FormatClipboardText();

        Assert.Contains("ChiikawaDesktopPet v2026.12.03 (efeefdf)", clipboard);
        Assert.Contains("發行類型：自包含獨立版 (Self-Contained)", clipboard);
        Assert.Contains("執行環境：.NET 10.0.0", clipboard);
        Assert.Contains("作業系統：Windows 11", clipboard);
    }

    [Fact]
    public void Current_ReadsValidMetadataFromWpfAssembly()
    {
        var current = AppVersionInfo.Current;

        Assert.False(string.IsNullOrWhiteSpace(current.Version));
        Assert.NotEqual("0.0.0", current.Version);
        Assert.StartsWith("關於 / 版本 (v", current.TrayMenuLabel);
        Assert.StartsWith("ChiikawaDesktopPet v", current.TrayTooltipText);
    }
}
