// src/ChiikawaDesktopPet.Wpf/WindowZOrder.cs
using System;
using System.Collections.Generic;
using System.Windows;

namespace ChiikawaDesktopPet.Wpf;

internal static class WindowZOrder
{
    // 只修復最小化、隱藏、失去置頂；被其他置頂視窗蓋住不搶回，否則會每輪蓋掉子母畫面、工作管理員等使用者刻意置頂的視窗
    public static bool EnsureTopmostAndVisible(Window window, IntPtr hwnd, bool forceRefresh, Action refreshVisualSurface, out string? recoveryReason)
    {
        recoveryReason = null;
        bool wasMinimized = window.WindowState == WindowState.Minimized || (hwnd != IntPtr.Zero && NativeMethods.IsIconic(hwnd));
        bool wasHiddenInWin32 = !window.IsVisible || (hwnd != IntPtr.Zero && !NativeMethods.IsWindowVisible(hwnd));
        bool lostTopmost = !window.Topmost || (hwnd != IntPtr.Zero && !NativeMethods.IsWindowTopmost(hwnd));

        if (!forceRefresh && !wasMinimized && !wasHiddenInWin32 && !lostTopmost)
        {
            return false;
        }

        var reasons = new List<string>(3);
        if (wasMinimized) reasons.Add("Minimized");
        if (wasHiddenInWin32) reasons.Add("NotVisible");
        if (lostTopmost) reasons.Add("LostTopmost");
        if (reasons.Count == 0) reasons.Add("ManualBringToFront");
        recoveryReason = string.Join("+", reasons);

        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        if (hwnd != IntPtr.Zero && (wasMinimized || wasHiddenInWin32))
        {
            NativeMethods.RestoreWindowNoActivate(hwnd);
        }

        if (!window.IsVisible)
        {
            window.Visibility = Visibility.Visible;
        }

        if (!window.Topmost)
        {
            window.Topmost = true;
        }

        if (hwnd != IntPtr.Zero)
        {
            NativeMethods.EnsureWindowTopmost(hwnd);
        }

        if (forceRefresh || wasMinimized || wasHiddenInWin32)
        {
            refreshVisualSurface();
        }

        return true;
    }
}
