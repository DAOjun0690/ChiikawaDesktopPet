// src/ChiikawaDesktopPet.Wpf.Tests/ProfileWpfTests.cs
using System;
using System.IO;
using System.Threading;
using System.Windows;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Wpf;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class ProfileWpfTests
{
    private static readonly object StaLock = new();

    private static void RunInSta(Action action)
    {
        lock (StaLock)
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
    }

    [Fact]
    public void CharacterWindow_ToProfileItem_CapturesCurrentState()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("momonga", 2);
            window.SetCustomText("誇獎我！", TextAlignment.Right, 16.0);
            window.SetAlwaysShowBubble(true);
            window.SetScaleRatio(1.5);
            window.SetDefaultAnimation("cheer");
            window.SetRandomAnimationsEnabled(false);
            window.SetJumpEnabled(false);
            window.SetWalkEnabled(false);
            window.SetOpacity(0.7, false);
            window.SetClickThrough(true);

            var profileItem = window.ToProfileItem();

            Assert.NotNull(profileItem);
            Assert.Equal("momonga", profileItem.CharacterName);
            Assert.Equal("誇獎我！", profileItem.DialogueText);
            Assert.Equal("Right", profileItem.DialogueAlignment);
            Assert.Equal(16.0, profileItem.DialogueFontSize);
            Assert.True(profileItem.AlwaysShowBubble);
            Assert.Equal(1.5, profileItem.ScaleRatio);
            Assert.Equal("cheer", profileItem.DefaultAnimation);
            Assert.False(profileItem.RandomAnimationsEnabled);
            Assert.False(profileItem.JumpEnabled);
            Assert.False(profileItem.WalkEnabled);
            Assert.Equal(0.7, profileItem.Opacity);
            Assert.False(profileItem.SyncBubbleOpacity);
            Assert.True(profileItem.ClickThrough);

            window.Close();
        });
    }

    [Fact]
    public void CharacterWindow_ApplyProfile_RestoresAllConfiguredProperties()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("hachiware", 1);
            var item = new CharacterProfileItem
            {
                CharacterName = "hachiware",
                DialogueText = "なんとかなれーッ！",
                DialogueAlignment = "Left",
                DialogueFontSize = 15.0,
                AlwaysShowBubble = true,
                ScaleRatio = 1.25,
                DefaultAnimation = "dance",
                RandomAnimationsEnabled = false,
                JumpEnabled = false,
                WalkEnabled = false,
                Opacity = 0.45,
                SyncBubbleOpacity = true,
                ClickThrough = true
            };

            window.ApplyProfile(item);

            Assert.Equal("なんとかなれーッ！", window.CurrentDialogueText);
            Assert.Equal(TextAlignment.Left, window.DialogueAlignment);
            Assert.Equal(15.0, window.DialogueFontSize);
            Assert.True(window.AlwaysShowBubble);
            Assert.Equal(1.25, window.ScaleRatio);
            Assert.Equal("dance", window.DefaultAnimation);
            Assert.False(window.RandomAnimationsEnabled);
            Assert.False(window.JumpEnabled);
            Assert.False(window.WalkEnabled);
            Assert.Equal(0.45, window.PetOpacity);
            Assert.True(window.SyncBubbleOpacity);
            Assert.True(window.ClickThrough);

            window.Close();
        });
    }

    [Fact]
    public void CharacterWindow_ApplyProfile_WithEmptyText_ClearsDialogue()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("chiikawa", 1);
            window.SetCustomText("原本有文字");

            var item = new CharacterProfileItem
            {
                CharacterName = "chiikawa",
                DialogueText = "",
                ScaleRatio = 1.0
            };

            window.ApplyProfile(item);

            Assert.False(window.HasCustomText);
            Assert.Equal(string.Empty, window.CurrentDialogueText);

            window.Close();
        });
    }

    [Fact]
    public void CharacterWindow_ProfileChanged_FiresOnStateChanges()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("chiikawa", 1);
            int eventCount = 0;
            window.ProfileChanged += () => eventCount++;

            window.SetScaleRatio(1.2);
            Assert.Equal(1, eventCount);

            window.SetCustomText("測試變更");
            Assert.Equal(2, eventCount);

            window.SetAlwaysShowBubble(true);
            Assert.Equal(3, eventCount);

            window.Close();
        });
    }
}
