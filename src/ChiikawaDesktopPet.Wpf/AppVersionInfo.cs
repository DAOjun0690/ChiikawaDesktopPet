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
    public const string ReleasesUrl = "https://github.com/DAOjun0690/ChiikawaDesktopPet/releases";
    public const string RepositoryUrl = "https://github.com/DAOjun0690/ChiikawaDesktopPet";
    private const int ShortCommitHashLength = 7;
    private const int MaxNotifyIconTooltipLength = 63;

    private static readonly Lazy<AppVersionInfo> CurrentLazy = new(() => FromAssembly(typeof(App).Assembly));

    public static AppVersionInfo Current => CurrentLazy.Value;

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
        _ when !string.IsNullOrWhiteSpace(PublishMode) => PublishMode,
        _ => "開發建置 (Development)"
    };

    public string TrayMenuLabel => $"關於 / 版本 ({DisplayVersion})";

    public string TrayTooltipText
    {
        get
        {
            string full = $"{AppName} {DisplayVersion}";
            return full.Length <= MaxNotifyIconTooltipLength
                ? full
                : full[..MaxNotifyIconTooltipLength];
        }
    }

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

        Version? assemblyVersion = assembly.GetName().Version;

        string? publishMode = assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attr => string.Equals(attr.Key, "PublishMode", StringComparison.OrdinalIgnoreCase))
            ?.Value;

        return Parse(
            informationalVersion,
            assemblyVersion,
            publishMode,
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.OSDescription);
    }

    public static AppVersionInfo Parse(
        string? informationalVersion,
        Version? assemblyVersion,
        string? publishMode,
        string? runtimeDescription,
        string? osDescription)
    {
        string version = "0.0.0";
        string? commitHash = null;

        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            string trimmed = informationalVersion.Trim();
            int plusIndex = trimmed.IndexOf('+');
            string versionPart = plusIndex >= 0 ? trimmed[..plusIndex].Trim() : trimmed;
            string metadataPart = plusIndex >= 0 ? trimmed[(plusIndex + 1)..].Trim() : string.Empty;

            if (versionPart.StartsWith('v') || versionPart.StartsWith('V'))
            {
                versionPart = versionPart[1..].Trim();
            }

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
        else if (assemblyVersion != null)
        {
            version = assemblyVersion.Revision > 0
                ? $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}.{assemblyVersion.Revision}"
                : $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{Math.Max(0, assemblyVersion.Build)}";
        }

        string normalizedPublishMode = string.IsNullOrWhiteSpace(publishMode)
            ? "Development"
            : publishMode.Trim();

        string normalizedRuntime = string.IsNullOrWhiteSpace(runtimeDescription)
            ? $".NET {Environment.Version}"
            : runtimeDescription.Trim();

        string normalizedOs = string.IsNullOrWhiteSpace(osDescription)
            ? Environment.OSVersion.ToString()
            : osDescription.Trim();

        return new AppVersionInfo(version, commitHash, normalizedPublishMode, normalizedRuntime, normalizedOs);
    }
}
