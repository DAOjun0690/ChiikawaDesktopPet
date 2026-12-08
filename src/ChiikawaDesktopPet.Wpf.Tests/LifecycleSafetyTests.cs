// src/ChiikawaDesktopPet.Wpf.Tests/LifecycleSafetyTests.cs
using System;
using System.Threading;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Wpf;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class LifecycleSafetyTests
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
    public void CharacterWindow_PreventUserClose_CancelsDirectCloseUntilShutdown()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("chiikawa") { PreventUserClose = true };
            window.Show();
            try
            {
                // Simulates Alt+F4 / WM_CLOSE while managed by App
                window.Close();

                Assert.True(window.IsLoaded);
                Assert.True(window.IsVisible);
                Assert.False(window.IsShuttingDown);
            }
            finally
            {
                window.Shutdown();
            }

            Assert.True(window.IsShuttingDown);
            Assert.False(window.IsVisible);
        });
    }

    [Fact]
    public void BongoWindow_PreventUserClose_CancelsDirectCloseUntilForceClose()
    {
        RunInSta(() =>
        {
            var config = new BongoConfig { IsEnabled = true };
            var skinManager = new BongoSkinManager();
            using var keyboardHook = new GlobalKeyboardHook();
            using var mouseHook = new GlobalMouseHook();
            var window = new BongoWindow(config, skinManager, keyboardHook, mouseHook)
            {
                PreventUserClose = true
            };

            try
            {
                window.ShowBongo();

                // Simulates Alt+F4 / WM_CLOSE while managed by App
                window.Close();

                Assert.False(window.IsClosed);
                Assert.True(window.IsVisible);
            }
            finally
            {
                window.ForceClose();
            }

            Assert.True(window.IsClosed);
            Assert.False(keyboardHook.IsActive);
            Assert.False(mouseHook.IsActive);
        });
    }

    [Fact]
    public void CharacterWindow_ExitInteractionState_RespectsBossKeyHiddenAndShuttingDown()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("chiikawa");
            window.Show();
            try
            {
                window.EnterInteractionState();
                Assert.True(window.IsInteracting);
                Assert.False(window.IsVisible);

                // Boss Key pressed while interaction is active
                window.HidePet();
                Assert.True(window.IsPetHidden);

                // Interaction finishes while Boss Key is active: must NOT pop window back on screen
                window.ExitInteractionState(new PetPoint(200, 200));
                Assert.False(window.IsInteracting);
                Assert.False(window.IsVisible);
                Assert.True(window.IsPetHidden);

                // Shutdown then ExitInteractionState: must NOT throw InvalidOperationException
                window.Shutdown();
                window.ExitInteractionState(new PetPoint(200, 200));
                Assert.False(window.IsInteracting);
            }
            finally
            {
                if (!window.IsShuttingDown)
                {
                    window.Shutdown();
                }
            }
        });
    }
}
