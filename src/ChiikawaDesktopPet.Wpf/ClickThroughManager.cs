// src/ChiikawaDesktopPet.Wpf/ClickThroughManager.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace ChiikawaDesktopPet.Wpf;

internal interface IClickThroughWindow
{
    bool HasOpenContextMenu { get; }
    bool IsPointInsideContextMenu(NativeMethods.POINT pt);
    void CloseContextMenu();
    void TriggerContextMenuFromHook();
    bool IsPetHidden { get; }
    bool IsLoaded { get; }
    IntPtr Handle { get; }
    Dispatcher Dispatcher { get; }
}

public sealed class ClickThroughManager
{
    public static ClickThroughManager Instance { get; } = new();

    private readonly HashSet<IClickThroughWindow> _registeredWindows = [];
    private readonly object _lock = new();

    private IntPtr _hookHandle = IntPtr.Zero;
    private NativeMethods.HookProc? _hookProc;

    private ClickThroughManager()
    {
    }

    private bool _isPaused;
    public bool IsHookActive => _hookHandle != IntPtr.Zero;

    public void PauseHook()
    {
        lock (_lock)
        {
            _isPaused = true;
            UninstallHook();
        }
    }

    public void ResumeHook()
    {
        lock (_lock)
        {
            _isPaused = false;
            if (_registeredWindows.Count > 0 && _hookHandle == IntPtr.Zero)
            {
                InstallHook();
            }
        }
    }

    internal void Register(IClickThroughWindow window)
    {
        lock (_lock)
        {
            _registeredWindows.Add(window);
            if (!_isPaused && _hookHandle == IntPtr.Zero)
            {
                InstallHook();
            }
        }
    }

    internal void Unregister(IClickThroughWindow window)
    {
        lock (_lock)
        {
            _registeredWindows.Remove(window);
            if (_registeredWindows.Count == 0 && _hookHandle != IntPtr.Zero)
            {
                UninstallHook();
            }
        }
    }

    private void InstallHook()
    {
        if (_hookHandle != IntPtr.Zero) return;

        _hookProc = MouseHookCallback;
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        IntPtr moduleHandle = NativeMethods.GetModuleHandle(curModule?.ModuleName);
        _hookHandle = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, moduleHandle, 0);
        if (_hookHandle == IntPtr.Zero)
        {
            CrashLogger.Warn($"SetWindowsHookEx(WH_MOUSE_LL) failed. Win32Error={Marshal.GetLastWin32Error()}", "ClickThroughManager");
        }
    }

    private void UninstallHook()
    {
        if (_hookHandle == IntPtr.Zero) return;

        NativeMethods.UnhookWindowsHookEx(_hookHandle);
        _hookHandle = IntPtr.Zero;
        _hookProc = null;
    }

    private nint MouseHookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && lParam != IntPtr.Zero)
        {
            try
            {
                int msg = (int)wParam;
                var hookStruct = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
                var pt = hookStruct.pt;

                // 1. If any registered window has an open context menu and user clicks outside it, dismiss the menu
                bool isMouseDown = msg is NativeMethods.WM_LBUTTONDOWN or NativeMethods.WM_RBUTTONDOWN or NativeMethods.WM_MBUTTONDOWN
                    or NativeMethods.WM_NCLBUTTONDOWN or NativeMethods.WM_NCRBUTTONDOWN or NativeMethods.WM_NCMBUTTONDOWN;

                if (isMouseDown)
                {
                    IClickThroughWindow[] registered;
                    lock (_lock)
                    {
                        registered = _registeredWindows.ToArray();
                    }

                    foreach (var window in registered)
                    {
                        if (window.HasOpenContextMenu && !window.IsPointInsideContextMenu(pt))
                        {
                            window.Dispatcher.BeginInvoke(() =>
                            {
                                window.CloseContextMenu();
                            });
                        }
                    }
                }

                // 2. Handle right click to open context menu on a transparent pet window
                if (msg == NativeMethods.WM_RBUTTONDOWN || msg == NativeMethods.WM_RBUTTONUP)
                {
                    var hitWindow = FindHitWindow(pt);

                    if (hitWindow != null)
                    {
                        if (msg == NativeMethods.WM_RBUTTONUP)
                        {
                            hitWindow.Dispatcher.BeginInvoke(() =>
                            {
                                hitWindow.TriggerContextMenuFromHook();
                            });
                        }

                        // Block the right-click from reaching underlying windows
                        return 1;
                    }
                }
            }
            catch (Exception ex)
            {
                CrashLogger.Log(ex, "ClickThroughManager.MouseHookCallback");
            }
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private IClickThroughWindow? FindHitWindow(NativeMethods.POINT pt)
    {
        IClickThroughWindow[] windows;
        lock (_lock)
        {
            windows = _registeredWindows.ToArray();
        }

        // Search through registered windows
        foreach (var window in windows)
        {
            if (window.IsPetHidden || !window.IsLoaded) continue;

            IntPtr hwnd = window.Handle;
            if (hwnd == IntPtr.Zero) continue;

            if (NativeMethods.GetWindowRect(hwnd, out var rect))
            {
                if (pt.X >= rect.Left && pt.X <= rect.Right && pt.Y >= rect.Top && pt.Y <= rect.Bottom)
                {
                    return window;
                }
            }
        }

        return null;
    }
}
