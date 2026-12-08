// src/ChiikawaDesktopPet.Wpf/AppVersionInfo.cs
using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ChiikawaDesktopPet.Wpf;

public sealed record AppVersionInfo(
    string Version,
    string? CommitHash,
    string PublishMode,
    string RuntimeVersion,
    string OsDescription)
{
    public const string AppName = "ChiikawaDesktopPet";
    public const string DisplayName = "吉伊卡哇桌面寵物";
    public const string ReleasesUrl = "https://github.com/DAOjun0690/ChiikawaDesktopPet/releases";
    private const int ShortCommitHashLength = 7;
    private const int MaxNotifyIconTooltipLength = 63;

    public static AppVersionInfo Current { get; } = FromAssembly(typeof(App).Assembly);

    public string DisplayVersion => $"v{Version}";

    public string FullDisplayVersion =>
        string.IsNullOrWhiteSpace(CommitHash)
            ? DisplayVersion
            : $"{DisplayVersion} ({CommitHash})";

    public string PublishModeDisplayName => PublishMode switch
    {
        "Self-Contained" => "自包含獨立版 (Self-Contained)",
        "Framework-Dependent" => "輕量單檔版 (Framework-Dependent)",
        "Development" => "開發建置 (Development)",
        _ => PublishMode
    };

    public string TrayMenuLabel => $"關於 / 版本 ({DisplayVersion})";

    public string TrayTooltipText =>
        $"{AppName} {DisplayVersion}" is { Length: > MaxNotifyIconTooltipLength } full
            ? full[..MaxNotifyIconTooltipLength]
            : $"{AppName} {DisplayVersion}";

    public string FormatLogSummary() => $"{FullDisplayVersion} [{PublishMode}]";

    public string FormatClipboardText() =>
        string.Join(
            Environment.NewLine,
            $"{AppName} {FullDisplayVersion}",
            $"發行類型：{PublishModeDisplayName}",
            $"執行環境：{RuntimeVersion}",
            $"作業系統：{OsDescription}");

    public static AppVersionInfo FromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        string? informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        string? publishMode = assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attr => string.Equals(attr.Key, "PublishMode", StringComparison.OrdinalIgnoreCase))
            ?.Value;

        return Parse(
            informationalVersion,
            publishMode,
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.OSDescription);
    }

    public static AppVersionInfo Parse(
        string? informationalVersion,
        string? publishMode,
        string runtimeDescription,
        string osDescription)
    {
        string version = "0.0.0";
        string? commitHash = null;

        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            string trimmed = informationalVersion.Trim();
            int plusIndex = trimmed.IndexOf('+');
            string versionPart = plusIndex >= 0 ? trimmed[..plusIndex].Trim() : trimmed;
            string metadataPart = plusIndex >= 0 ? trimmed[(plusIndex + 1)..].Trim() : string.Empty;

            versionPart = versionPart.TrimStart('v', 'V').Trim();

            if (!string.IsNullOrWhiteSpace(versionPart))
            {
                version = versionPart;
            }

            if (!string.IsNullOrWhiteSpace(metadataPart))
            {
                // Keep only the first token before any dot/whitespace if build metadata has extra segments
                string primaryMeta = metadataPart.Split(['.', ' '], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? metadataPart;
                commitHash = primaryMeta.Length > ShortCommitHashLength
                    ? primaryMeta[..ShortCommitHashLength]
                    : primaryMeta;
            }
        }

        string normalizedPublishMode = string.IsNullOrWhiteSpace(publishMode)
            ? "Development"
            : publishMode.Trim();

        return new AppVersionInfo(version, commitHash, normalizedPublishMode, runtimeDescription, osDescription);
    }
}
