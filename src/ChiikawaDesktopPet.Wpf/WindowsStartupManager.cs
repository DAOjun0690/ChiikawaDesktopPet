// src/ChiikawaDesktopPet.Wpf/WindowsStartupManager.cs
using System;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace ChiikawaDesktopPet.Wpf;

public interface IStartupRegistryStore
{
    string? GetValue(string name);
    void SetValue(string name, string value);
    void DeleteValue(string name);
}

internal sealed class HkcuRunRegistryStore : IStartupRegistryStore
{
    private const string RunSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public string? GetValue(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, writable: false);
        return key?.GetValue(name) as string;
    }

    public void SetValue(string name, string value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunSubKeyPath, writable: true);
        if (key == null)
        {
            throw new IOException("無法開啟 Windows 開機啟動登錄檔機碼。");
        }
        key.SetValue(name, value, RegistryValueKind.String);
    }

    public void DeleteValue(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, writable: true);
        if (key == null) return;
        if (key.GetValue(name) != null)
        {
            key.DeleteValue(name, throwOnMissingValue: false);
        }
    }
}

/// <summary>
/// Manages per-user Windows auto-start via HKCU\Software\Microsoft\Windows\CurrentVersion\Run.
/// </summary>
public sealed class WindowsStartupManager
{
    public const string RegistryValueName = "ChiikawaDesktopPet";
    public const string AutoStartArgument = "--autostart";

    private readonly IStartupRegistryStore _store;
    private readonly Func<string?> _executablePathProvider;

    public WindowsStartupManager(
        IStartupRegistryStore? store = null,
        Func<string?>? executablePathProvider = null)
    {
        _store = store ?? new HkcuRunRegistryStore();
        _executablePathProvider = executablePathProvider ?? (() => Environment.ProcessPath);
    }

    public static bool IsLaunchedFromAutoStart(string[]? args)
    {
        if (args == null || args.Length == 0) return false;
        return args.Any(a => string.Equals(a, AutoStartArgument, StringComparison.OrdinalIgnoreCase));
    }

    public static string BuildStartupCommand(string executablePath)
    {
        string trimmed = executablePath.Trim().Trim('"');
        return $"\"{trimmed}\" {AutoStartArgument}";
    }

    public bool IsEnabled()
    {
        try
        {
            string? value = _store.GetValue(RegistryValueName);
            return !string.IsNullOrWhiteSpace(value);
        }
        catch (Exception ex)
        {
            CrashLogger.Warn($"Failed to read Windows startup registry entry: {ex.Message}", "WindowsStartupManager");
            return false;
        }
    }

    public bool SetEnabled(bool enabled, out string? errorMessage)
    {
        errorMessage = null;
        try
        {
            if (enabled)
            {
                string? exePath = _executablePathProvider();
                if (string.IsNullOrWhiteSpace(exePath))
                {
                    errorMessage = "無法取得目前執行檔路徑，無法設定開機自動啟動。";
                    return false;
                }

                string command = BuildStartupCommand(exePath);
                _store.SetValue(RegistryValueName, command);
            }
            else
            {
                _store.DeleteValue(RegistryValueName);
            }

            return true;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            CrashLogger.Warn($"Failed to update Windows startup registry entry (enabled={enabled}): {ex.Message}", "WindowsStartupManager");
            return false;
        }
    }

    /// <summary>
    /// If auto-start is currently enabled in registry but the portable exe was moved, updates the registered path.
    /// </summary>
    public void SyncExecutablePathIfEnabled()
    {
        try
        {
            string? existing = _store.GetValue(RegistryValueName);
            if (string.IsNullOrWhiteSpace(existing)) return;

            string? exePath = _executablePathProvider();
            if (string.IsNullOrWhiteSpace(exePath)) return;

            string expected = BuildStartupCommand(exePath);
            if (!string.Equals(existing.Trim(), expected, StringComparison.OrdinalIgnoreCase))
            {
                _store.SetValue(RegistryValueName, expected);
            }
        }
        catch (Exception ex)
        {
            CrashLogger.Warn($"Failed to sync Windows startup path: {ex.Message}", "WindowsStartupManager");
        }
    }
}
