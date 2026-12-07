// src/ChiikawaDesktopPet.Wpf/NativeMethods.cs
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ChiikawaDesktopPet.Wpf;

internal static partial class NativeMethods
{
    private const int GWL_EXSTYLE = -20;
    private const nint WS_EX_TOPMOST = 0x00000008;
    private const nint WS_EX_TOOLWINDOW = 0x00000080;
    private const nint WS_EX_APPWINDOW = 0x00040000;
    public const nint WS_EX_TRANSPARENT = 0x00000020;

    public static readonly IntPtr HWND_TOPMOST = new(-1);
    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_SHOWWINDOW = 0x0040;
    public const uint SWP_NOOWNERZORDER = 0x0200;
    public const int SW_SHOWNOACTIVATE = 4;
    public const uint GW_HWNDPREV = 3;
    private const nint WS_CAPTION = 0x00C00000;

    public static void SetWindowClickThrough(IntPtr hwnd, bool clickThrough)
    {
        if (hwnd == IntPtr.Zero) return;
        nint exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        if (clickThrough)
        {
            exStyle |= WS_EX_TRANSPARENT;
        }
        else
        {
            exStyle &= ~WS_EX_TRANSPARENT;
        }
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, exStyle);
    }

    public const uint GA_ROOT = 2;
    public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
    public const int DWMWA_CLOAKED = 14;

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static partial int GetWindowLong32(IntPtr hWnd, int nIndex);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static partial nint GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static partial int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static partial nint SetWindowLongPtr64(IntPtr hWnd, int nIndex, nint dwNewLong);

    public static nint GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : GetWindowLong32(hWnd, nIndex);

    public static nint SetWindowLongPtr(IntPtr hWnd, int nIndex, nint dwNewLong) =>
        IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : SetWindowLong32(hWnd, nIndex, (int)dwNewLong);

    /// Removes the window from the taskbar and Alt-Tab list, matching the original's
    /// Qt.WindowType.Tool flag. WPF's ShowInTaskbar=False alone does not fully replicate this.
    public static void MakeToolWindow(IntPtr hwnd)
    {
        nint exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        exStyle = (exStyle | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, exStyle);
    }

    private const int GWL_STYLE = -16;
    private const nint WS_MINIMIZEBOX = 0x00020000;

    public static void DisableMinimizeButton(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        nint style = GetWindowLongPtr(hwnd, GWL_STYLE);
        style &= ~WS_MINIMIZEBOX;
        SetWindowLongPtr(hwnd, GWL_STYLE, style);
    }

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", ExactSpelling = true)]
    public static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    public static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    public static extern IntPtr GetDesktopWindow();

    public static bool TryGetWindowBounds(IntPtr hwnd, out RECT bounds)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd) || !IsWindowVisible(hwnd) || IsIconic(hwnd))
        {
            bounds = default;
            return false;
        }

        if (DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT dwmRect, Marshal.SizeOf<RECT>()) == 0)
        {
            bounds = dwmRect;
            return true;
        }

        return GetWindowRect(hwnd, out bounds);
    }

    public static bool IsValidTargetWindow(IntPtr hwnd, IntPtr currentPetHwnd, Func<IntPtr, bool>? isPetWindowPredicate = null)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd) || !IsWindowVisible(hwnd)) return false;
        if (hwnd == currentPetHwnd) return false;
        if (isPetWindowPredicate != null && isPetWindowPredicate(hwnd)) return false;
        if (hwnd == GetDesktopWindow() || hwnd == GetShellWindow()) return false;
        if (IsIconic(hwnd) || IsZoomed(hwnd)) return false;

        if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
        {
            return false;
        }

        var sb = new StringBuilder(256);
        GetClassName(hwnd, sb, sb.Capacity);
        string className = sb.ToString();

        if (className is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow" or "ApplicationFrameWindow_Child")
        {
            return false;
        }

        if (TryGetWindowBounds(hwnd, out var rect))
        {
            if (rect.Width <= 80 || rect.Height <= 80) return false;
            return true;
        }

        return false;
    }

    public static IntPtr FindTopLevelWindowForSnap(
        int physicalCenterX,
        int physicalBottomY,
        double dipTolerance,
        double dipScale,
        IntPtr currentPetHwnd,
        Func<IntPtr, bool>? isPetWindowPredicate,
        out RECT matchedRect)
    {
        IntPtr resultHwnd = IntPtr.Zero;
        RECT resultRect = default;

        EnumWindows((hWnd, _) =>
        {
            if (hWnd == currentPetHwnd) return true;
            if (!IsValidTargetWindow(hWnd, currentPetHwnd, isPetWindowPredicate)) return true;

            if (TryGetWindowBounds(hWnd, out var rect))
            {
                // Check if the pet's horizontal center is within the window horizontal span
                if (physicalCenterX >= rect.Left && physicalCenterX <= rect.Right)
                {
                    double winTopDip = rect.Top * dipScale;
                    double petBottomDip = physicalBottomY * dipScale;
                    if (Math.Abs(petBottomDip - winTopDip) <= dipTolerance)
                    {
                        resultHwnd = hWnd;
                        resultRect = rect;
                        return false; // Found topmost matching window!
                    }
                }
            }

            return true;
        }, IntPtr.Zero);

        matchedRect = resultRect;
        return resultHwnd;
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern uint RegisterWindowMessage(string lpString);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetProp(IntPtr hWnd, string lpString, IntPtr hData);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern IntPtr GetProp(IntPtr hWnd, string lpString);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern IntPtr RemoveProp(IntPtr hWnd, string lpString);

    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_WIN = 0x0008;
    public const uint MOD_NOREPEAT = 0x4000;
    public const int WM_HOTKEY = 0x0312;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    public const int WM_NCHITTEST = 0x0084;
    public const int WM_MOUSEMOVE = 0x0200;
    public const int WM_LBUTTONDOWN = 0x0201;
    public const int WM_LBUTTONUP = 0x0202;
    public const int WM_RBUTTONDOWN = 0x0204;
    public const int WM_RBUTTONUP = 0x0205;
    public const int WM_MBUTTONDOWN = 0x0207;
    public const int WM_MBUTTONUP = 0x0208;
    public const int WM_NCLBUTTONDOWN = 0x00A1;
    public const int WM_NCRBUTTONDOWN = 0x00A4;
    public const int WM_NCMBUTTONDOWN = 0x00A7;
    public const int WM_CONTEXTMENU = 0x007B;
    public const int WM_DISPLAYCHANGE = 0x007E;
    public const int WM_DWMCOMPOSITIONCHANGED = 0x031E;
    public const int WM_POWERBROADCAST = 0x0218;

    public const int PBT_APMSUSPEND = 0x0004;
    public const int PBT_APMRESUMESUSPEND = 0x0007;
    public const int PBT_APMPOWERSTATUSCHANGE = 0x000A;
    public const int PBT_APMRESUMEAUTOMATIC = 0x0012;
    public const int PBT_POWERSETTINGCHANGE = 0x8013;

    public const uint DEVICE_NOTIFY_WINDOW_HANDLE = 0x00000000;
    public static readonly Guid GUID_CONSOLE_DISPLAY_STATE = new("6FE69556-704A-47A0-8F24-C28D936FDA47");

    [StructLayout(LayoutKind.Sequential)]
    public struct POWERBROADCAST_SETTING
    {
        public Guid PowerSetting;
        public uint DataLength;
        public byte Data;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, ref Guid powerSettingGuid, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterPowerSettingNotification(IntPtr handle);

    public const nint HTTRANSPARENT = -1;
    public const nint HTCLIENT = 1;
    public const int VK_RBUTTON = 0x02;

    [DllImport("user32.dll")]
    public static extern short GetKeyState(int nVirtKey);

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int nVirtKey);

    public const int WH_MOUSE_LL = 14;
    public const int WH_KEYBOARD_LL = 13;

    public const int WM_KEYDOWN = 0x0100;
    public const int WM_KEYUP = 0x0101;
    public const int WM_SYSKEYDOWN = 0x0104;
    public const int WM_SYSKEYUP = 0x0105;

    [StructLayout(LayoutKind.Sequential)]
    public struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public nuint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public nuint dwExtraInfo;
    }

    public delegate nint HookProc(int nCode, nint wParam, nint lParam);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    public static extern nint CallNextHookEx(IntPtr hhk, int nCode, nint wParam, nint lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    public static string GetWindowClassName(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return string.Empty;
        var sb = new StringBuilder(256);
        int len = GetClassName(hwnd, sb, sb.Capacity);
        return len > 0 ? sb.ToString() : string.Empty;
    }

    public static bool IsCurrentProcessWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return false;
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid != 0 && pid == (uint)Environment.ProcessId;
    }

    public static bool IsWindowTopmost(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return false;
        return (GetWindowLongPtr(hwnd, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;
    }

    public static bool IsWindowCloaked(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return false;
        return DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0;
    }

    public static bool EnsureWindowTopmost(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return false;
        return SetWindowPos(
            hwnd,
            HWND_TOPMOST,
            0,
            0,
            0,
            0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
    }

    public static bool RestoreWindowNoActivate(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return false;
        return ShowWindow(hwnd, SW_SHOWNOACTIVATE);
    }

    internal static bool IsDesktopShellClass(string className) =>
        className is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";

    internal static bool IsTransientShellOrMenuClass(string className) =>
        className is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "#32768" or "tooltips_class32"
            or "NotifyIconOverflowWindow" or "TopLevelWindowForOverflowXamlIsland";

    internal static bool RectsIntersect(RECT a, RECT b) =>
        a.Width > 0 && a.Height > 0 && b.Width > 0 && b.Height > 0 &&
        a.Left < b.Right && a.Right > b.Left && a.Top < b.Bottom && a.Bottom > b.Top;

    internal static bool IsFullscreenRect(RECT windowRect, RECT monitorBounds, RECT monitorWorkArea, bool isZoomedWithCaption)
    {
        if (windowRect.Width <= 0 || windowRect.Height <= 0 || monitorBounds.Width <= 0 || monitorBounds.Height <= 0)
        {
            return false;
        }

        const int tolerancePx = 2;
        bool coversMonitor =
            windowRect.Left <= monitorBounds.Left + tolerancePx &&
            windowRect.Top <= monitorBounds.Top + tolerancePx &&
            windowRect.Right >= monitorBounds.Right - tolerancePx &&
            windowRect.Bottom >= monitorBounds.Bottom - tolerancePx;

        if (!coversMonitor)
        {
            return false;
        }

        bool workAreaSmallerThanBounds =
            monitorWorkArea.Width < monitorBounds.Width ||
            monitorWorkArea.Height < monitorBounds.Height;

        if (workAreaSmallerThanBounds)
        {
            return true;
        }

        // Auto-hide taskbar: avoid mistaking a regular maximized window (with titlebar) for fullscreen
        return !isZoomedWithCaption;
    }

    public static bool IsForegroundWindowFullscreen(out string? foregroundClassName)
    {
        foregroundClassName = null;
        IntPtr fgHwnd = GetForegroundWindow();
        if (fgHwnd == IntPtr.Zero || !IsWindow(fgHwnd) || !IsWindowVisible(fgHwnd) || IsIconic(fgHwnd))
        {
            return false;
        }

        if (fgHwnd == GetDesktopWindow() || fgHwnd == GetShellWindow() || IsCurrentProcessWindow(fgHwnd))
        {
            return false;
        }

        string className = GetWindowClassName(fgHwnd);
        foregroundClassName = className;
        if (IsDesktopShellClass(className))
        {
            return false;
        }

        if (!GetWindowRect(fgHwnd, out var rect))
        {
            return false;
        }

        var screen = System.Windows.Forms.Screen.FromHandle(fgHwnd);
        var bounds = new RECT
        {
            Left = screen.Bounds.Left,
            Top = screen.Bounds.Top,
            Right = screen.Bounds.Right,
            Bottom = screen.Bounds.Bottom
        };
        var workArea = new RECT
        {
            Left = screen.WorkingArea.Left,
            Top = screen.WorkingArea.Top,
            Right = screen.WorkingArea.Right,
            Bottom = screen.WorkingArea.Bottom
        };

        bool isZoomedWithCaption = IsZoomed(fgHwnd) && ((GetWindowLongPtr(fgHwnd, GWL_STYLE) & WS_CAPTION) == WS_CAPTION);
        return IsFullscreenRect(rect, bounds, workArea, isZoomedWithCaption);
    }

    public static string GetForegroundWindowClassNameSafe()
    {
        IntPtr fgHwnd = GetForegroundWindow();
        if (fgHwnd == IntPtr.Zero) return "None";
        string className = GetWindowClassName(fgHwnd);
        return string.IsNullOrEmpty(className) ? "Unknown" : className;
    }

    public static bool TryFindObstructingWindowAbove(IntPtr petHwnd, out string? obstructingClassName)
    {
        obstructingClassName = null;
        if (petHwnd == IntPtr.Zero || !IsWindow(petHwnd) || !GetWindowRect(petHwnd, out var petRect))
        {
            return false;
        }

        if (petRect.Width <= 0 || petRect.Height <= 0)
        {
            return false;
        }

        IntPtr current = GetWindow(petHwnd, GW_HWNDPREV);
        int safetyLimit = 200;
        while (current != IntPtr.Zero && safetyLimit-- > 0)
        {
            if (IsWindow(current) &&
                IsWindowVisible(current) &&
                !IsIconic(current) &&
                !IsCurrentProcessWindow(current) &&
                !IsWindowCloaked(current))
            {
                string className = GetWindowClassName(current);
                if (!IsTransientShellOrMenuClass(className) &&
                    GetWindowRect(current, out var aboveRect) &&
                    RectsIntersect(petRect, aboveRect))
                {
                    obstructingClassName = string.IsNullOrEmpty(className) ? "Unknown" : className;
                    return true;
                }
            }

            current = GetWindow(current, GW_HWNDPREV);
        }

        return false;
    }

    public static string FormatWin32WindowState(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd))
        {
            return "Hwnd=0";
        }

        bool win32Visible = IsWindowVisible(hwnd);
        bool iconic = IsIconic(hwnd);
        bool topmost = IsWindowTopmost(hwnd);
        bool cloaked = IsWindowCloaked(hwnd);
        string obscured = TryFindObstructingWindowAbove(hwnd, out var aboveClass) ? aboveClass! : "None";
        return $"Win32Vis={win32Visible}, Iconic={iconic}, Topmost={topmost}, Cloaked={cloaked}, Above={obscured}";
    }
}
