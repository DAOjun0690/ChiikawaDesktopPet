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

    [Fact]
    public void CharacterWindow_ToggleBubbleCheckbox_UpdatesTextAndRaisesProfileChanged()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("chiikawa", 1);
            window.SetCustomText("- [ ] 買牛奶\n- [ ] 寫測試");

            int eventCount = 0;
            window.ProfileChanged += () => eventCount++;

            var toggleMethod = typeof(CharacterWindow).GetMethod(
                "OnBubbleCheckboxToggled",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.NotNull(toggleMethod);

            toggleMethod.Invoke(window, new object[] { 0 });

            Assert.Equal(1, eventCount);
            var item = window.ToProfileItem();
            Assert.Equal("- [x] 買牛奶\n- [ ] 寫測試", item.DialogueText);

            window.Close();
        });
    }

    [Fact]
    public void CharacterWindow_ToProfileItem_WithFinitePosition_CapturesPositionAndMonitor()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("chiikawa", 1);
            window.Left = 240;
            window.Top = 300;
            window.Width = 150;
            window.Height = 150;

            var item = window.ToProfileItem();

            Assert.Equal(240, item.PositionX);
            Assert.False(string.IsNullOrWhiteSpace(item.MonitorDeviceName));
            Assert.NotNull(item.MonitorRelativeX);
            Assert.InRange(item.MonitorRelativeX!.Value, 0.0, 1.0);

            window.Close();
        });
    }

    [Fact]
    public void CharacterWindow_SpawnWithSavedPosition_RestoresDirectlyOnGroundWithoutDropping()
    {
        RunInSta(() =>
        {
            var monitors = CharacterWindow.GetAllMonitorWorkAreasInDips();
            Assert.NotEmpty(monitors);
            var primary = monitors[0];
            foreach (var m in monitors)
            {
                if (m.IsPrimary)
                {
                    primary = m;
                    break;
                }
            }

            double expectedX = Math.Round(primary.Left + Math.Min(180, Math.Max(0, primary.Width - 250)));
            var savedProfile = new CharacterProfileItem
            {
                CharacterName = "chiikawa",
                ScaleRatio = 1.0,
                RandomAnimationsEnabled = false,
                MonitorDeviceName = primary.DeviceName,
                PositionX = expectedX,
                MonitorRelativeX = 0.25
            };

            var window = new CharacterWindow("chiikawa", 1);
            window.Spawn(initialX: 10, restoreProfile: savedProfile);

            try
            {
                Assert.True(Math.Abs(window.Left - expectedX) <= 2.0, $"Expected Left near {expectedX}, actual {window.Left}");
                Assert.True(window.Top > primary.Top, $"Expected pet restored on ground, not at top ({window.Top})");
                double expectedBottom = primary.Bottom;
                Assert.True(Math.Abs((window.Top + window.Height) - expectedBottom) <= 2.0,
                    $"Expected bottom near {expectedBottom}, actual {window.Top + window.Height}");
            }
            finally
            {
                window.Shutdown();
            }
        });
    }
}
