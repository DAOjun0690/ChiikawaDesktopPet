// src/ChiikawaDesktopPet.Wpf.Tests/ZOrderWatchdogTests.cs
using System;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Wpf;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class ZOrderWatchdogTests
{
    private static void RunInSta(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (exception != null)
        {
            throw new Exception("STA thread failed", exception);
        }
    }

    [Fact]
    public void NativeMethods_IsFullscreenRect_DistinguishesFullscreenFromMaximized()
    {
        var monitorBounds = new NativeMethods.RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
        var normalWorkArea = new NativeMethods.RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1040 };

        // Standard taskbar: true fullscreen covers monitor bounds, maximized only covers work area
        Assert.True(NativeMethods.IsFullscreenRect(monitorBounds, monitorBounds, normalWorkArea, isZoomedWithCaption: false));
        Assert.False(NativeMethods.IsFullscreenRect(normalWorkArea, monitorBounds, normalWorkArea, isZoomedWithCaption: true));

        // Auto-hide taskbar (workArea == monitorBounds): zoomed window with caption is NOT fullscreen
        Assert.False(NativeMethods.IsFullscreenRect(monitorBounds, monitorBounds, monitorBounds, isZoomedWithCaption: true));
        Assert.True(NativeMethods.IsFullscreenRect(monitorBounds, monitorBounds, monitorBounds, isZoomedWithCaption: false));
    }

    [Fact]
    public void NativeMethods_WindowClassHelpers_MatchExpectedShellClasses()
    {
        Assert.True(NativeMethods.IsDesktopShellClass("Progman"));
        Assert.True(NativeMethods.IsDesktopShellClass("WorkerW"));
        Assert.True(NativeMethods.IsDesktopShellClass("Shell_TrayWnd"));
        Assert.False(NativeMethods.IsDesktopShellClass("Chrome_WidgetWin_1"));

        Assert.True(NativeMethods.IsTransientShellOrMenuClass("#32768"));
        Assert.True(NativeMethods.IsTransientShellOrMenuClass("tooltips_class32"));
        Assert.True(NativeMethods.IsTransientShellOrMenuClass("Shell_TrayWnd"));
        Assert.False(NativeMethods.IsTransientShellOrMenuClass("WorkerW"));
    }

    [Fact]
    public void NativeMethods_RectsIntersect_ReturnsExpectedOverlap()
    {
        var a = new NativeMethods.RECT { Left = 100, Top = 100, Right = 300, Bottom = 300 };
        var overlapping = new NativeMethods.RECT { Left = 250, Top = 250, Right = 400, Bottom = 400 };
        var touching = new NativeMethods.RECT { Left = 300, Top = 100, Right = 500, Bottom = 300 };
        var disjoint = new NativeMethods.RECT { Left = 400, Top = 400, Right = 600, Bottom = 600 };

        Assert.True(NativeMethods.RectsIntersect(a, overlapping));
        Assert.False(NativeMethods.RectsIntersect(a, touching));
        Assert.False(NativeMethods.RectsIntersect(a, disjoint));
    }

    [Fact]
    public void CharacterWindow_EnsureTopmostAndVisible_RecoversMinimizedAndLostTopmostAndRespectsBossKey()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("chiikawa");
            window.Show();
            try
            {
                // Verify WS_MINIMIZEBOX was cleared on SourceInitialized
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                Assert.NotEqual(IntPtr.Zero, hwnd);
                const int GWL_STYLE = -16;
                const nint WS_MINIMIZEBOX = 0x00020000;
                nint style = NativeMethods.GetWindowLongPtr(hwnd, GWL_STYLE);
                Assert.Equal(0, style & WS_MINIMIZEBOX);

                // Simulate lost topmost and minimized state
                window.Topmost = false;
                window.WindowState = WindowState.Minimized;

                bool recovered = window.EnsureTopmostAndVisible(out var reason);
                Assert.True(recovered);
                Assert.NotNull(reason);
                Assert.Contains("Minimized", reason);
                Assert.Contains("LostTopmost", reason);
                Assert.Equal(WindowState.Normal, window.WindowState);
                Assert.True(window.Topmost);
                Assert.True(NativeMethods.IsWindowTopmost(hwnd));

                string diag = window.FormatDiagnosticState();
                Assert.Contains("Win32Vis=", diag);
                Assert.Contains("Topmost=True", diag);
                Assert.Contains("Cloaked=", diag);
                Assert.Contains("Above=", diag);

                // Boss Key hidden must NOT be recovered by watchdog
                window.HidePet();
                Assert.False(window.EnsureTopmostAndVisible(out var hiddenReason));
                Assert.Null(hiddenReason);

                // ShowPet should restore topmost cleanly
                window.ShowPet();
                Assert.True(window.Topmost);
                Assert.True(window.IsVisible);
            }
            finally
            {
                window.Shutdown();
            }
        });
    }

    [Fact]
    public void BongoWindow_EnsureTopmostAndVisible_RecoversLostTopmostAndIncludesWin32Diagnostics()
    {
        RunInSta(() =>
        {
            var config = new BongoConfig { IsEnabled = true };
            var skinManager = new BongoSkinManager();
            using var keyboardHook = new GlobalKeyboardHook();
            using var mouseHook = new GlobalMouseHook();
            var window = new BongoWindow(config, skinManager, keyboardHook, mouseHook);
            try
            {
                window.ShowBongo();
                window.Topmost = false;

                bool recovered = window.EnsureTopmostAndVisible(out var reason);
                Assert.True(recovered);
                Assert.NotNull(reason);
                Assert.Contains("LostTopmost", reason);
                Assert.True(window.Topmost);

                string diag = window.FormatDiagnosticState();
                Assert.Contains("Win32Vis=", diag);
                Assert.Contains("Topmost=True", diag);
                Assert.Contains("Cloaked=", diag);

                // Boss key hidden must not be recovered
                window.PauseForBossKey();
                Assert.False(window.EnsureTopmostAndVisible(out _));
            }
            finally
            {
                window.Close();
            }
        });
    }
}
