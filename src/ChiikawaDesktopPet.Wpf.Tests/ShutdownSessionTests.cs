// src/ChiikawaDesktopPet.Wpf.Tests/ShutdownSessionTests.cs
using System;
using System.Collections.Generic;
using ChiikawaDesktopPet.Wpf;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class ShutdownSessionTests
{
    [Fact]
    public void HandleQueryEndSession_NoEditingDialog_AllowsImmediatelyWithoutDiskIo()
    {
        int autoSaveCount = 0;
        int fastShutdownCount = 0;
        int createBlockCount = 0;
        int destroyBlockCount = 0;

        var coordinator = new ShutdownSessionCoordinator(
            createBlockReason: _ => createBlockCount++,
            destroyBlockReason: () => destroyBlockCount++,
            performAutoSave: _ => autoSaveCount++,
            requestFastShutdown: () => fastShutdownCount++);

        bool allowShutdown = coordinator.HandleQueryEndSession();

        Assert.True(allowShutdown);
        Assert.Equal(0, autoSaveCount);
        Assert.Equal(0, fastShutdownCount);
        Assert.Equal(0, createBlockCount);
        Assert.Equal(0, destroyBlockCount);
    }

    [Fact]
    public void HandleEndSession_WhenEnding_AutoSavesOnceAndRequestsFastShutdownOnceEvenAcrossMultipleWindows()
    {
        var saveSources = new List<string>();
        int fastShutdownCount = 0;

        var coordinator = new ShutdownSessionCoordinator(
            createBlockReason: _ => { },
            destroyBlockReason: () => { },
            performAutoSave: source => saveSources.Add(source),
            requestFastShutdown: () => fastShutdownCount++);

        coordinator.HandleEndSession(sessionEnding: true, source: "HotkeyWndProc.WM_ENDSESSION");
        coordinator.HandleEndSession(sessionEnding: true, source: "CharacterWindow.WM_ENDSESSION");
        coordinator.HandleEndSession(sessionEnding: true, source: "BongoWindow.WM_ENDSESSION");
        coordinator.EnsureShutdownAutoSave("App.OnExit");

        Assert.Single(saveSources);
        Assert.Equal("HotkeyWndProc.WM_ENDSESSION", saveSources[0]);
        Assert.Equal(1, fastShutdownCount);
        Assert.True(coordinator.HasCompletedAutoSave);
    }

    [Fact]
    public void HandleEndSession_WhenCancelled_DoesNotAutoSaveOrShutdown()
    {
        int autoSaveCount = 0;
        int fastShutdownCount = 0;

        var coordinator = new ShutdownSessionCoordinator(
            createBlockReason: _ => { },
            destroyBlockReason: () => { },
            performAutoSave: _ => autoSaveCount++,
            requestFastShutdown: () => fastShutdownCount++);

        coordinator.HandleEndSession(sessionEnding: false, source: "HotkeyWndProc.WM_ENDSESSION");

        Assert.Equal(0, autoSaveCount);
        Assert.Equal(0, fastShutdownCount);
        Assert.False(coordinator.HasCompletedAutoSave);
    }

    [Fact]
    public void EditingDialogScope_RefCountsNestedDialogsAndManagesBlockReason()
    {
        var createdReasons = new List<string>();
        int destroyBlockCount = 0;

        var coordinator = new ShutdownSessionCoordinator(
            createBlockReason: reason => createdReasons.Add(reason),
            destroyBlockReason: () => destroyBlockCount++,
            performAutoSave: _ => { },
            requestFastShutdown: () => { });

        var outerScope = coordinator.BeginEditingDialogScope();
        Assert.True(coordinator.HasActiveEditingDialogs);
        Assert.Equal(1, coordinator.ActiveEditingDialogCount);
        Assert.Single(createdReasons);
        Assert.Equal(ShutdownSessionCoordinator.DefaultBlockReason, createdReasons[0]);
        Assert.False(coordinator.HandleQueryEndSession());

        var innerScope = coordinator.BeginEditingDialogScope();
        Assert.Equal(2, coordinator.ActiveEditingDialogCount);
        Assert.Single(createdReasons); // Should not call Create twice

        innerScope.Dispose();
        innerScope.Dispose(); // Double-dispose should be safe
        Assert.Equal(1, coordinator.ActiveEditingDialogCount);
        Assert.Equal(0, destroyBlockCount);
        Assert.False(coordinator.HandleQueryEndSession());

        outerScope.Dispose();
        Assert.Equal(0, coordinator.ActiveEditingDialogCount);
        Assert.False(coordinator.HasActiveEditingDialogs);
        Assert.Equal(1, destroyBlockCount);
        Assert.True(coordinator.HandleQueryEndSession());
    }

    [Fact]
    public void HandleEndSession_WhenUserForcesShutdownWithEditingDialogOpen_ClearsBlockReasonAutoSavesAndExits()
    {
        int autoSaveCount = 0;
        int fastShutdownCount = 0;
        int destroyBlockCount = 0;

        var coordinator = new ShutdownSessionCoordinator(
            createBlockReason: _ => { },
            destroyBlockReason: () => destroyBlockCount++,
            performAutoSave: _ => autoSaveCount++,
            requestFastShutdown: () => fastShutdownCount++);

        using (coordinator.BeginEditingDialogScope())
        {
            Assert.False(coordinator.HandleQueryEndSession());

            // User chooses "Shut down anyway" in Windows UI -> WM_ENDSESSION(TRUE)
            coordinator.HandleEndSession(sessionEnding: true, source: "HotkeyWndProc.WM_ENDSESSION");

            Assert.Equal(1, destroyBlockCount);
            Assert.Equal(1, autoSaveCount);
            Assert.Equal(1, fastShutdownCount);
        }

        // Disposing scope after ClearBlockReason should not call Destroy again
        Assert.Equal(1, destroyBlockCount);
    }

    [Fact]
    public void HandleQueryEndSession_MarksSessionEndingPending_AndCancelledEndSessionClearsIt()
    {
        var coordinator = new ShutdownSessionCoordinator(
            createBlockReason: _ => { },
            destroyBlockReason: () => { },
            performAutoSave: _ => { },
            requestFastShutdown: () => { });

        Assert.False(coordinator.IsShutdownOrSessionEnding);

        Assert.True(coordinator.HandleQueryEndSession());
        Assert.True(coordinator.IsSessionEndingPending);
        Assert.True(coordinator.IsShutdownOrSessionEnding);

        coordinator.HandleEndSession(sessionEnding: false, source: "HotkeyWndProc.WM_ENDSESSION");
        Assert.False(coordinator.IsSessionEndingPending);
        Assert.False(coordinator.IsShutdownOrSessionEnding);
    }

    [Fact]
    public void HandleEndSession_WhenEnding_SetsShutdownInProgressBeforeCallbacks()
    {
        bool shutdownFlagDuringAutoSave = false;
        bool shutdownFlagDuringFastShutdown = false;
        ShutdownSessionCoordinator? coordinator = null;

        coordinator = new ShutdownSessionCoordinator(
            createBlockReason: _ => { },
            destroyBlockReason: () => { },
            performAutoSave: _ => shutdownFlagDuringAutoSave = coordinator!.IsShutdownOrSessionEnding,
            requestFastShutdown: () => shutdownFlagDuringFastShutdown = coordinator!.IsShutdownOrSessionEnding);

        coordinator.HandleEndSession(sessionEnding: true, source: "CharacterWindow.WM_ENDSESSION");

        Assert.True(shutdownFlagDuringAutoSave);
        Assert.True(shutdownFlagDuringFastShutdown);
        Assert.True(coordinator.IsShutdownInProgress);
        Assert.True(coordinator.IsShutdownOrSessionEnding);
    }
}
