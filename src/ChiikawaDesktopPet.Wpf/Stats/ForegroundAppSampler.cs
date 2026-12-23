// src/ChiikawaDesktopPet.Wpf/Stats/ForegroundAppSampler.cs
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ChiikawaDesktopPet.Wpf.Stats;

public interface ISystemActivityProbe
{
    bool TryGetForegroundApp(out string processName, out string displayName);
    double GetSystemIdleSeconds();
    bool IsFullscreenActive();
    bool IsMediaAudioPlaying();
}

/// <summary>
/// Lightweight Win32/CoreAudio probe for foreground app (.exe only, never window title),
/// idle duration, fullscreen detection, and active media audio detection.
/// </summary>
public sealed class Win32SystemActivityProbe : ISystemActivityProbe
{
    private readonly ConcurrentDictionary<string, string> _displayNameCache = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGetForegroundApp(out string processName, out string displayName)
    {
        processName = string.Empty;
        displayName = string.Empty;

        IntPtr hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return false;

        NativeMethods.GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == 0) return false;

        IntPtr hProcess = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (hProcess == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            var sb = new StringBuilder(1024);
            uint size = (uint)sb.Capacity;
            if (!NativeMethods.QueryFullProcessImageName(hProcess, 0, sb, ref size) || size == 0)
            {
                return false;
            }

            string fullPath = sb.ToString();
            string fileName = Path.GetFileName(fullPath);
            if (string.IsNullOrWhiteSpace(fileName)) return false;

            processName = fileName.ToLowerInvariant();
            displayName = _displayNameCache.GetOrAdd(fullPath, ResolveDisplayName);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            NativeMethods.CloseHandle(hProcess);
        }
    }

    public double GetSystemIdleSeconds()
    {
        try
        {
            var info = new NativeMethods.LASTINPUTINFO
            {
                cbSize = (uint)Marshal.SizeOf<NativeMethods.LASTINPUTINFO>()
            };
            if (!NativeMethods.GetLastInputInfo(ref info))
            {
                return 0;
            }

            uint elapsedMs = unchecked((uint)Environment.TickCount - info.dwTime);
            return elapsedMs / 1000.0;
        }
        catch
        {
            return 0;
        }
    }

    public bool IsFullscreenActive()
    {
        try
        {
            if (NativeMethods.SHQueryUserNotificationState(out int state) == 0)
            {
                return state is NativeMethods.QUNS_BUSY
                    or NativeMethods.QUNS_RUNNING_D3D_FULL_SCREEN
                    or NativeMethods.QUNS_PRESENTATION_MODE;
            }
        }
        catch
        {
            // Ignore shell query errors
        }

        return false;
    }

    public bool IsMediaAudioPlaying()
    {
        try
        {
            return CoreAudioPeakProbe.IsDefaultEndpointAudible();
        }
        catch
        {
            return false;
        }
    }

    private static string ResolveDisplayName(string fullPath)
    {
        try
        {
            var versionInfo = FileVersionInfo.GetVersionInfo(fullPath);
            if (!string.IsNullOrWhiteSpace(versionInfo.FileDescription))
            {
                return versionInfo.FileDescription.Trim();
            }
            if (!string.IsNullOrWhiteSpace(versionInfo.ProductName))
            {
                return versionInfo.ProductName.Trim();
            }
        }
        catch
        {
            // Fall back to file name without extension
        }

        string name = Path.GetFileNameWithoutExtension(fullPath);
        return string.IsNullOrWhiteSpace(name) ? Path.GetFileName(fullPath) : name;
    }

    /// <summary>
    /// Minimal COM interop to query default audio render endpoint peak level via Core Audio IAudioMeterInformation.
    /// Zero external NuGet packages required.
    /// </summary>
    private static class CoreAudioPeakProbe
    {
        private static readonly Guid ClsidMMDeviceEnumerator = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
        private static readonly Guid IidIAudioMeterInformation = new("C02216F6-8C67-4B5B-9D00-D008E73E0064");
        private const int ERender = 0;
        private const int EMultimedia = 1;
        private const uint ClsctxAll = 23;

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(int dataFlow, uint dwStateMask, out IntPtr ppDevices);
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            int Activate(ref Guid iid, uint dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [ComImport]
        [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation
        {
            int GetPeakValue(out float pfPeak);
        }

        public static bool IsDefaultEndpointAudible()
        {
            IMMDeviceEnumerator? enumerator = null;
            IMMDevice? device = null;
            IAudioMeterInformation? meter = null;

            try
            {
                var type = Type.GetTypeFromCLSID(ClsidMMDeviceEnumerator);
                if (type == null) return false;

                enumerator = Activator.CreateInstance(type) as IMMDeviceEnumerator;
                if (enumerator == null) return false;

                if (enumerator.GetDefaultAudioEndpoint(ERender, EMultimedia, out device) != 0 || device == null)
                {
                    return false;
                }

                Guid iid = IidIAudioMeterInformation;
                if (device.Activate(ref iid, ClsctxAll, IntPtr.Zero, out object meterObj) != 0)
                {
                    return false;
                }

                meter = meterObj as IAudioMeterInformation;
                if (meter == null) return false;

                return meter.GetPeakValue(out float peak) == 0 && peak > 0.001f;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (meter != null) Marshal.ReleaseComObject(meter);
                if (device != null) Marshal.ReleaseComObject(device);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
        }
    }
}
