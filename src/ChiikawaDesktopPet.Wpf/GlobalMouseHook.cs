// src/ChiikawaDesktopPet.Wpf/GlobalMouseHook.cs
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using ChiikawaDesktopPet.Core.Stats;

namespace ChiikawaDesktopPet.Wpf;

public sealed class GlobalMouseHook : IDisposable
{
    private IntPtr _hookId = IntPtr.Zero;
    private readonly NativeMethods.HookProc _hookProc;
    private bool _isDisposed;

    public event Action<int, int>? MouseMove;
    public event Action<bool>? MouseDown; // true for left button, false for right/other
    public event Action<bool>? MouseUp;   // true for left button, false for right/other
    public event Action<MouseClickKind>? MouseButtonDown;
    public event Action<int>? MouseWheel;

    public bool IsActive => _hookId != IntPtr.Zero;

    /// <summary>
    /// Optional predicate consulted by Stop(force: false) so shared consumers (e.g. BongoWindow hiding)
    /// do not tear down the hook while another active consumer (e.g. ActivityTrackingCoordinator) still needs it.
    /// </summary>
    public Func<bool>? ShouldKeepAlive { get; set; }

    public GlobalMouseHook()
    {
        // Maintain a strong reference to prevent GC from collecting the callback delegate
        _hookProc = HookCallback;
    }

    public void Start()
    {
        if (_isDisposed || _hookId != IntPtr.Zero) return;

        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        IntPtr hMod = curModule != null ? NativeMethods.GetModuleHandle(curModule.ModuleName) : IntPtr.Zero;

        _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, hMod, 0);
        if (_hookId == IntPtr.Zero)
        {
            CrashLogger.Warn($"SetWindowsHookEx(WH_MOUSE_LL) failed. Win32Error={Marshal.GetLastWin32Error()}", "GlobalMouseHook");
        }
    }

    public void Stop(bool force = false)
    {
        if (!force && ShouldKeepAlive?.Invoke() == true)
        {
            return;
        }

        if (_hookId != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && lParam != IntPtr.Zero)
        {
            var mouseStruct = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);

            switch ((int)wParam)
            {
                case NativeMethods.WM_MOUSEMOVE:
                    MouseMove?.Invoke(mouseStruct.pt.X, mouseStruct.pt.Y);
                    break;

                case NativeMethods.WM_LBUTTONDOWN:
                    MouseDown?.Invoke(true);
                    MouseButtonDown?.Invoke(MouseClickKind.Left);
                    break;

                case NativeMethods.WM_RBUTTONDOWN:
                    MouseDown?.Invoke(false);
                    MouseButtonDown?.Invoke(MouseClickKind.Right);
                    break;

                case NativeMethods.WM_MBUTTONDOWN:
                    MouseButtonDown?.Invoke(MouseClickKind.Middle);
                    break;

                case NativeMethods.WM_XBUTTONDOWN:
                    MouseButtonDown?.Invoke(MouseClickKind.Other);
                    break;

                case NativeMethods.WM_LBUTTONUP:
                    MouseUp?.Invoke(true);
                    break;

                case NativeMethods.WM_RBUTTONUP:
                    MouseUp?.Invoke(false);
                    break;

                case NativeMethods.WM_MOUSEWHEEL:
                case NativeMethods.WM_MOUSEHWHEEL:
                    short wheelDelta = unchecked((short)((mouseStruct.mouseData >> 16) & 0xFFFF));
                    int steps = Math.Max(1, Math.Abs(wheelDelta) / 120);
                    MouseWheel?.Invoke(steps);
                    break;
            }
        }

        return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            Stop(force: true);
            _isDisposed = true;
        }
    }
}
