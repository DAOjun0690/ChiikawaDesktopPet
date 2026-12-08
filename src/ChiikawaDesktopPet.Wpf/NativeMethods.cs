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
            // DWMWA_EXTENDED_FRAME_BOUNDS 回傳原始實體像素；轉回目前行程（System DPI Aware）邏輯座標系以與 GetWindowRect / WPF DIP 一致
            var topLeft = new POINT { X = dwmRect.Left, Y = dwmRect.Top };
            var bottomRight = new POINT { X = dwmRect.Right, Y = dwmRect.Bottom };
            if (PhysicalToLogicalPointForPerMonitorDPI(hwnd, ref topLeft) &&
                PhysicalToLogicalPointForPerMonitorDPI(hwnd, ref bottomRight) &&
                bottomRight.X > topLeft.X && bottomRight.Y > topLeft.Y)
            {
                bounds = new RECT
                {
                    Left = topLeft.X,
                    Top = topLeft.Y,
                    Right = bottomRight.X,
                    Bottom = bottomRight.Y
                };
                return true;
            }
        }

        return GetWindowRect(hwnd, out bounds);
    }

    public static bool IsPhysicalPointInsideWindow(IntPtr hwnd, POINT physicalPoint)
    {
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var rect))
        {
            return false;
        }

        POINT logicalPoint = physicalPoint;
        if (!PhysicalToLogicalPointForPerMonitorDPI(hwnd, ref logicalPoint))
        {
            logicalPoint = physicalPoint;
        }

        return logicalPoint.X >= rect.Left && logicalPoint.X <= rect.Right &&
               logicalPoint.Y >= rect.Top && logicalPoint.Y <= rect.Bottom;
    }

    public static bool IsValidTargetWindow(IntPtr hwnd, IntPtr currentPetHwnd, Func<IntPtr, bool>? isPetWindowPredicate = null)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd) || !IsWindowVisible(hwnd)) return false;
        if (hwnd == currentPetHwnd) return false;
        if (isPetWindowPredicate != null && isPetWindowPredicate(hwnd)) return false;
        if (hwnd == GetDesktopWindow() || hwnd == GetShellWindow()) return false;
        if (IsIconic(hwnd) || IsZoomed(hwnd)) return false;

        if (IsWindowCloaked(hwnd))
        {
            return false;
        }

        string className = GetWindowClassName(hwnd);
        if (IsDesktopShellClass(className) || className is "Windows.UI.Core.CoreWindow" or "ApplicationFrameWindow_Child")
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

    public const int WM_QUERYENDSESSION = 0x0011;
    public const int WM_ENDSESSION = 0x0016;
    public const uint WM_SETICON = 0x0080;
    public static readonly IntPtr ICON_SMALL = IntPtr.Zero;
    public static readonly IntPtr ICON_BIG = new(1);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ShutdownBlockReasonCreate(IntPtr hWnd, string pwszReason);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ShutdownBlockReasonDestroy(IntPtr hWnd);

    public static void SetWindowIcon(IntPtr hwnd, IntPtr hIcon)
    {
        if (hwnd == IntPtr.Zero || hIcon == IntPtr.Zero) return;
        SendMessage(hwnd, WM_SETICON, ICON_SMALL, hIcon);
        SendMessage(hwnd, WM_SETICON, ICON_BIG, hIcon);
    }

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

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool PhysicalToLogicalPointForPerMonitorDPI(IntPtr hWnd, ref POINT lpPoint);

    private const int ENUM_CURRENT_SETTINGS = -1;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public ushort dmSpecVersion;
        public ushort dmDriverVersion;
        public ushort dmSize;
        public ushort dmDriverExtra;
        public uint dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public uint dmDisplayOrientation;
        public uint dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public uint dmDisplayFlags;
        public uint dmDisplayFrequency;
        public uint dmICMMethod;
        public uint dmICMIntent;
        public uint dmMediaType;
        public uint dmDitherType;
        public uint dmReserved1;
        public uint dmReserved2;
        public uint dmPanningWidth;
        public uint dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

    private static System.Drawing.Rectangle? _cachedPhysicalVirtualScreen;

    public static void InvalidatePhysicalVirtualScreenCache()
    {
        _cachedPhysicalVirtualScreen = null;
    }

    // 透過 EnumDisplaySettings 取得各螢幕真實實體像素位置與解析度的聯集，不受 System DPI Aware 虛擬化影響（對應 WH_MOUSE_LL 實體座標）
    public static System.Drawing.Rectangle GetPhysicalVirtualScreenBounds()
    {
        if (_cachedPhysicalVirtualScreen is { } cached)
        {
            return cached;
        }

        var physicalMonitors = new System.Collections.Generic.List<System.Drawing.Rectangle>();
        try
        {
            foreach (var screen in System.Windows.Forms.Screen.AllScreens)
            {
                var devMode = new DEVMODE { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };
                if (EnumDisplaySettings(screen.DeviceName, ENUM_CURRENT_SETTINGS, ref devMode) &&
                    devMode.dmPelsWidth > 0 && devMode.dmPelsHeight > 0)
                {
                    physicalMonitors.Add(new System.Drawing.Rectangle(
                        devMode.dmPositionX,
                        devMode.dmPositionY,
                        (int)devMode.dmPelsWidth,
                        (int)devMode.dmPelsHeight));
                }
            }
        }
        catch
        {
            // Fall back to SystemInformation.VirtualScreen
        }

        var bounds = physicalMonitors.Count > 0
            ? ComputeMonitorUnion(physicalMonitors)
            : System.Windows.Forms.SystemInformation.VirtualScreen;

        _cachedPhysicalVirtualScreen = bounds;
        return bounds;
    }

    internal static System.Drawing.Rectangle ComputeMonitorUnion(System.Collections.Generic.IReadOnlyList<System.Drawing.Rectangle> monitors)
    {
        if (monitors.Count == 0)
        {
            return System.Drawing.Rectangle.Empty;
        }

        int minLeft = monitors[0].Left;
        int minTop = monitors[0].Top;
        int maxRight = monitors[0].Right;
        int maxBottom = monitors[0].Bottom;

        for (int i = 1; i < monitors.Count; i++)
        {
            var m = monitors[i];
            if (m.Left < minLeft) minLeft = m.Left;
            if (m.Top < minTop) minTop = m.Top;
            if (m.Right > maxRight) maxRight = m.Right;
            if (m.Bottom > maxBottom) maxBottom = m.Bottom;
        }

        return new System.Drawing.Rectangle(minLeft, minTop, maxRight - minLeft, maxBottom - minTop);
    }
}
