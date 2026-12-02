// src/ChiikawaDesktopPet.Wpf.Tests/BongoBananaTreeTests.cs
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChiikawaDesktopPet.Core;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class BongoBananaTreeTests
{
    [Fact]
    public void SkinManager_ExcludesSharedFolder_AndLoadsBananaTreeAndMonkeyEatFrames()
    {
        var manager = new BongoSkinManager();
        var skins = manager.DiscoverSkins();

        Assert.DoesNotContain(skins, s => s.Key.StartsWith("_", StringComparison.OrdinalIgnoreCase));

        var treeAssets = manager.LoadBananaTreeAssets();
        Assert.NotNull(treeAssets.TreeBase);
        Assert.NotNull(treeAssets.Stage1Sprout);
        Assert.NotNull(treeAssets.Stage2Small);
        Assert.NotNull(treeAssets.Stage3Medium);
        Assert.NotNull(treeAssets.Stage4Ripe);

        var monkey = manager.LoadSkin("chesthair_monkey");
        Assert.Equal(20, monkey.EatFrames.Count);

        var chiikawa = manager.LoadSkin("chiikawa");
        Assert.Empty(chiikawa.EatFrames);
    }

    [Fact]
    public void BongoWindow_BananaGrowthAndMonkeyEatingFlow_WorksEndToEnd()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var config = new BongoConfig
                {
                    IsEnabled = true,
                    CurrentSkinKey = "chiikawa",
                    BananaThreshold = 4
                };
                var skinManager = new BongoSkinManager();
                using var keyboardHook = new GlobalKeyboardHook();
                using var mouseHook = new GlobalMouseHook();
                var window = new BongoWindow(config, skinManager, keyboardHook, mouseHook);
                window.ApplySkin("chiikawa");

                int statsSavedCount = 0;
                window.BananaStatsChanged += () => statsSavedCount++;

                // Non-monkey skin (chiikawa): banana tree is collapsed and Ctrl+C/V is NOT tracked
                Assert.False(window.HasBananaTreeForCurrentSkin);
                Assert.False(window.CanCurrentSkinEatBanana);
                Assert.Equal(Visibility.Collapsed, window.BananaTreeContainer.Visibility);
                Assert.Equal(Visibility.Collapsed, window.BananaFruitImage.Visibility);
                Assert.Null(window.BananaTreeContainer.ToolTip);

                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkLControl);
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkC);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkC);
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkV);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkV);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkLControl);
                Assert.Equal(0, window.BananaTracker.CurrentProgress);
                Assert.Equal(0, window.BananaTracker.TodayCopyPasteCount);
                Assert.Equal(0, window.BananaTracker.TotalCopyPasteCount);
                Assert.Equal(BananaGrowthStage.Empty, window.CurrentBananaStage);
                Assert.False(window.TryEatRipeBanana());

                // Switch to chesthair_monkey -> banana tree appears and tracks Ctrl+C / Ctrl+V
                window.ApplySkin("chesthair_monkey");
                Assert.True(window.HasBananaTreeForCurrentSkin);
                Assert.True(window.CanCurrentSkinEatBanana);
                Assert.Equal(Visibility.Visible, window.BananaTreeContainer.Visibility);
                Assert.Equal(Visibility.Collapsed, window.BananaFruitImage.Visibility);

                // Simulate 4 Ctrl+C / Ctrl+V presses (with a repeated C key-down that must be ignored)
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkLControl);
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkC);
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkC); // key-repeat ignored
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkC);
                Assert.Equal(1, window.BananaTracker.CurrentProgress);
                Assert.Equal(1, window.BananaTracker.TodayCopyPasteCount);
                Assert.Equal(BananaGrowthStage.Sprout, window.CurrentBananaStage);
                Assert.Equal(Visibility.Visible, window.BananaFruitImage.Visibility);

                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkV);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkV);
                Assert.Equal(BananaGrowthStage.Small, window.CurrentBananaStage);

                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkC);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkC);
                Assert.Equal(BananaGrowthStage.Medium, window.CurrentBananaStage);

                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkV);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkV);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkLControl);
                Assert.Equal(BananaGrowthStage.Ripe, window.CurrentBananaStage);
                Assert.Equal(4, config.BananaCopyPasteProgress);
                Assert.Equal(4, config.DailyCopyPasteCount);
                Assert.Equal(4, config.TotalCopyPasteCount);
                Assert.Contains("左鍵點擊餵猴子吃", window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty);

                // Switching to non-monkey hides tree, pauses tracking, and preserves monkey's ripe progress
                window.ApplySkin("chiikawa");
                Assert.Equal(Visibility.Collapsed, window.BananaTreeContainer.Visibility);
                Assert.False(window.TryEatRipeBanana());
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkLControl);
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkC);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkC);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkLControl);
                Assert.Equal(4, config.TotalCopyPasteCount);
                Assert.Equal(4, config.BananaCopyPasteProgress);

                // Switch back to chesthair_monkey -> ripe banana is preserved and can be eaten!
                window.ApplySkin("chesthair_monkey");
                Assert.Equal(Visibility.Visible, window.BananaTreeContainer.Visibility);
                Assert.True(window.CanCurrentSkinEatBanana);
                Assert.Contains("左鍵點擊餵猴子吃", window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty);

                Assert.True(window.TryEatRipeBanana());
                Assert.True(window.IsEatingBanana);
                Assert.Equal(BananaGrowthStage.Empty, window.CurrentBananaStage);
                Assert.Equal(0, config.BananaCopyPasteProgress);
                Assert.Equal(1, config.TotalBananasEaten);
                Assert.Equal(1, statsSavedCount);

                // While eating, eat image is visible and typing paws/face are hidden
                Assert.Equal(Visibility.Visible, window.EatAnimationImage.Visibility);
                Assert.Equal(Visibility.Collapsed, window.FaceImage.Visibility);
                Assert.Equal(Visibility.Collapsed, window.LeftPawImage.Visibility);
                Assert.Equal(Visibility.Collapsed, window.RightPawImage.Visibility);

                // Typing during eating must NOT interrupt the eating animation
                window.ProcessKeyDownOnUiThread(0x41); // 'A'
                window.ProcessKeyUpOnUiThread(0x41);
                Assert.True(window.IsEatingBanana);
                Assert.Equal(Visibility.Visible, window.EatAnimationImage.Visibility);

                // Advance through 2 full loops (20 frames * 2 = 40 ticks) -> returns to typing state
                for (int i = 0; i < 40; i++)
                {
                    window.AdvanceEatAnimationFrame();
                }

                Assert.False(window.IsEatingBanana);
                Assert.Equal(Visibility.Collapsed, window.EatAnimationImage.Visibility);
                Assert.Equal(Visibility.Visible, window.FaceImage.Visibility);
                Assert.Equal(Visibility.Visible, window.LeftPawImage.Visibility);
                Assert.Equal(Visibility.Visible, window.RightPawImage.Visibility);

                window.Close();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    [Fact]
    public void BongoWindow_BananaEatWritesJsonlLog_AndTooltipRefreshesAcrossLocalMidnight()
    {
        Exception? failure = null;
        string tempLogDir = Path.Combine(Path.GetTempPath(), $"yaha_wpf_banana_log_{Guid.NewGuid():N}");
        string tempLogPath = Path.Combine(tempLogDir, "banana.log");
        var thread = new Thread(() =>
        {
            try
            {
                var currentNow = new DateTimeOffset(2026, 11, 30, 23, 59, 0, TimeSpan.FromHours(8));
                var config = new BongoConfig
                {
                    IsEnabled = true,
                    CurrentSkinKey = "chesthair_monkey",
                    BananaThreshold = 2
                };
                var skinManager = new BongoSkinManager();
                using var keyboardHook = new GlobalKeyboardHook();
                using var mouseHook = new GlobalMouseHook();
                var window = new BongoWindow(
                    config,
                    skinManager,
                    keyboardHook,
                    mouseHook,
                    nowProvider: () => currentNow,
                    bananaLogPath: tempLogPath);
                window.ApplySkin("chesthair_monkey");

                // Grow to ripe and eat on 2026-11-30
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkLControl);
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkC);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkC);
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkV);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkV);
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkLControl);

                Assert.True(window.TryEatRipeBanana());
                Assert.Equal(1, config.DailyBananasEatenCount);
                Assert.Equal(2, config.DailyCopyPasteCount);
                Assert.Equal("2026-11-30", config.DailyBananasEatenDate);
                string beforeMidnightTooltip = window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty;
                Assert.Contains("今日複製貼上：2 次｜累計複製貼上：2 次", beforeMidnightTooltip);
                Assert.Contains("今日吃掉：1 根｜累計吃掉：1 根", beforeMidnightTooltip);

                // Verify JSONL log entry was written
                Assert.True(File.Exists(tempLogPath));
                string[] lines = File.ReadAllLines(tempLogPath);
                Assert.Single(lines);
                var entry = System.Text.Json.JsonSerializer.Deserialize(lines[0], BananaLogJsonContext.Default.BananaEatLogEntry);
                Assert.NotNull(entry);
                Assert.Equal("2026-11-30T23:59:00+08:00", entry.Timestamp);
                Assert.Equal("2026-11-30", entry.Date);
                Assert.Equal(1, entry.TodayCount);
                Assert.Equal(1, entry.TotalCount);
                Assert.Equal(2, entry.TotalCopyPaste);
                Assert.Equal("chesthair_monkey", entry.Skin);

                // Roll over past local midnight -> RefreshBananaTooltip resets daily counts to 0
                currentNow = new DateTimeOffset(2026, 12, 1, 0, 1, 0, TimeSpan.FromHours(8));
                int statsSavedAfterRollover = 0;
                window.BananaStatsChanged += () => statsSavedAfterRollover++;
                window.RefreshBananaTooltip();

                Assert.Equal(0, config.DailyBananasEatenCount);
                Assert.Equal(0, config.DailyCopyPasteCount);
                Assert.Equal("2026-12-01", config.DailyBananasEatenDate);
                Assert.Equal(1, config.TotalBananasEaten);
                Assert.Equal(2, config.TotalCopyPasteCount);
                Assert.Equal(1, statsSavedAfterRollover);
                string afterMidnightTooltip = window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty;
                Assert.Contains("今日複製貼上：0 次｜累計複製貼上：2 次", afterMidnightTooltip);
                Assert.Contains("今日吃掉：0 根｜累計吃掉：1 根", afterMidnightTooltip);

                window.Close();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        try
        {
            if (Directory.Exists(tempLogDir)) Directory.Delete(tempLogDir, recursive: true);
        }
        catch { }
        Assert.Null(failure);
    }

    [Fact]
    public void BongoWindow_SwitchingBetweenMonkeyAndOtherSkin_AnchorsPetPosition()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var config = new BongoConfig
                {
                    IsEnabled = true,
                    CurrentSkinKey = "chesthair_monkey",
                    Scale = 1.0
                };
                var skinManager = new BongoSkinManager();
                using var keyboardHook = new GlobalKeyboardHook();
                using var mouseHook = new GlobalMouseHook();
                var window = new BongoWindow(config, skinManager, keyboardHook, mouseHook);
                window.ApplyScale(1.0);
                window.ApplySkin("chesthair_monkey");
                window.Left = 500;
                window.Top = 300;

                Assert.Equal(Visibility.Visible, window.BananaTreeContainer.Visibility);

                // Switch to non-monkey skin: tree collapses (118 * 1.0 * 0.5 = 59 DIP), so Left shifts right by 59 to keep pet anchored
                window.ApplySkin("chiikawa");
                Assert.Equal(Visibility.Collapsed, window.BananaTreeContainer.Visibility);
                Assert.Equal(559.0, window.Left, precision: 1);

                // Switch back to monkey: tree reappears, so Left shifts back to 500
                window.ApplySkin("chesthair_monkey");
                Assert.Equal(Visibility.Visible, window.BananaTreeContainer.Visibility);
                Assert.Equal(500.0, window.Left, precision: 1);

                window.Close();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    [Fact]
    public void BongoWindow_RenderVerificationScreenshots_ProducesNonEmptyImages()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                string outDir = Environment.GetEnvironmentVariable("BONGO_SCREENSHOT_DIR")
                    ?? Path.Combine(Path.GetTempPath(), "yaha_pet_banana_screenshots");
                Directory.CreateDirectory(outDir);

                var config = new BongoConfig
                {
                    IsEnabled = true,
                    CurrentSkinKey = "chesthair_monkey",
                    Scale = 2.0, // 1:1 visual scale (2.0 * BaseVisualScale 0.5 = 1.0) for crisp screenshots
                    BananaThreshold = 20
                };
                var skinManager = new BongoSkinManager();
                using var keyboardHook = new GlobalKeyboardHook();
                using var mouseHook = new GlobalMouseHook();
                var window = new BongoWindow(config, skinManager, keyboardHook, mouseHook);
                window.ApplyScale(2.0);
                window.ApplySkin("chesthair_monkey");

                // 1. Stage 0 (Empty tree)
                RenderVisualToPng(window.PetVisualContainer, Path.Combine(outDir, "01_stage_empty.png"));

                // 2. Stage 2 (Small banana: 10/20)
                for (int i = 0; i < 10; i++)
                {
                    window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkLControl);
                    window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkC);
                    window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkC);
                    window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkLControl);
                }
                RenderVisualToPng(window.PetVisualContainer, Path.Combine(outDir, "02_stage_small.png"));

                // 3. Stage 4 (Ripe glowing banana: 20/20)
                for (int i = 0; i < 10; i++)
                {
                    window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkLControl);
                    window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkV);
                    window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkV);
                    window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkLControl);
                }
                Assert.Equal(BananaGrowthStage.Ripe, window.CurrentBananaStage);
                RenderVisualToPng(window.PetVisualContainer, Path.Combine(outDir, "03_stage_ripe.png"));

                // 4. Eating banana state (after clicking ripe banana)
                Assert.True(window.TryEatRipeBanana());
                RenderVisualToPng(window.PetVisualContainer, Path.Combine(outDir, "04_monkey_eating.png"));

                Assert.True(new FileInfo(Path.Combine(outDir, "01_stage_empty.png")).Length > 1000);
                Assert.True(new FileInfo(Path.Combine(outDir, "02_stage_small.png")).Length > 1000);
                Assert.True(new FileInfo(Path.Combine(outDir, "03_stage_ripe.png")).Length > 1000);
                Assert.True(new FileInfo(Path.Combine(outDir, "04_monkey_eating.png")).Length > 1000);

                window.Close();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    [Fact]
    public void BongoWindow_UsagiSpringGrowthAndPizzaBunEatingFlow_WorksEndToEnd()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var config = new BongoConfig
                {
                    IsEnabled = true,
                    CurrentSkinKey = "usagi",
                    BananaThreshold = 4
                };
                var skinManager = new BongoSkinManager();
                var usagiSkin = skinManager.LoadSkin("usagi");
                Assert.NotNull(usagiSkin.SidePropAssets);
                Assert.True(usagiSkin.SidePropAssets!.UsesVerticalBobAnimation);
                Assert.NotNull(usagiSkin.SidePropAssets.TreeBase);
                Assert.NotNull(usagiSkin.SidePropAssets.Stage1Sprout);
                Assert.NotNull(usagiSkin.SidePropAssets.Stage2Small);
                Assert.NotNull(usagiSkin.SidePropAssets.Stage3Medium);
                Assert.NotNull(usagiSkin.SidePropAssets.Stage4Ripe);
                Assert.Equal(35, usagiSkin.EatFrames.Count);
                Assert.Equal(1, usagiSkin.EatAnimationLoops);

                using var keyboardHook = new GlobalKeyboardHook();
                using var mouseHook = new GlobalMouseHook();
                var window = new BongoWindow(config, skinManager, keyboardHook, mouseHook);
                window.ApplySkin("usagi");

                Assert.True(window.HasBananaTreeForCurrentSkin);
                Assert.True(window.CanCurrentSkinEatBanana);
                Assert.Equal(Visibility.Visible, window.BananaTreeContainer.Visibility);
                Assert.Same(usagiSkin.SidePropAssets.TreeBase, window.BananaTreeBaseImage.Source);
                Assert.Contains("⛲ 湧泉", window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty);
                Assert.Contains("顆", window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty);

                // Grow through 4 stages
                window.ProcessKeyDownOnUiThread(BongoBananaTracker.VkLControl);
                for (int i = 0; i < 4; i++)
                {
                    int key = i % 2 == 0 ? BongoBananaTracker.VkC : BongoBananaTracker.VkV;
                    window.ProcessKeyDownOnUiThread(key);
                    window.ProcessKeyUpOnUiThread(key);
                }
                window.ProcessKeyUpOnUiThread(BongoBananaTracker.VkLControl);

                Assert.Equal(BananaGrowthStage.Ripe, window.CurrentBananaStage);
                Assert.Same(usagiSkin.SidePropAssets.Stage4Ripe, window.BananaFruitImage.Source);
                Assert.Contains("披薩饅頭湧出來了！（左鍵點擊餵烏薩奇吃）", window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty);

                // Switch to monkey -> shares ripe progress, swaps tooltip & tree base
                window.ApplySkin("chesthair_monkey");
                Assert.Equal(BananaGrowthStage.Ripe, window.CurrentBananaStage);
                Assert.Contains("左鍵點擊餵猴子吃", window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty);
                Assert.Contains("根", window.BananaTreeContainer.ToolTip?.ToString() ?? string.Empty);

                // Switch back to usagi -> eat the pizza bun!
                window.ApplySkin("usagi");
                Assert.True(window.TryEatRipeBanana());
                Assert.True(window.IsEatingBanana);
                Assert.Equal(BananaGrowthStage.Empty, window.CurrentBananaStage);
                Assert.Equal(1, config.TotalBananasEaten);
                Assert.Equal(Visibility.Visible, window.EatAnimationImage.Visibility);
                Assert.Equal(Visibility.Collapsed, window.FaceImage.Visibility);

                // Usagi plays 1 full narrative loop (35 frames)
                for (int i = 0; i < 34; i++)
                {
                    window.AdvanceEatAnimationFrame();
                    Assert.True(window.IsEatingBanana);
                }
                window.AdvanceEatAnimationFrame();
                Assert.False(window.IsEatingBanana);
                Assert.Equal(Visibility.Collapsed, window.EatAnimationImage.Visibility);
                Assert.Equal(Visibility.Visible, window.FaceImage.Visibility);

                window.Close();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    [Fact]
    public void BongoWindow_BananaToolTip_IsReusableTopPlacedClickThrough_AndGuardsWindowAnchor()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var config = new BongoConfig
                {
                    IsEnabled = true,
                    CurrentSkinKey = "chesthair_monkey",
                    BananaThreshold = 2
                };
                var skinManager = new BongoSkinManager();
                using var keyboardHook = new GlobalKeyboardHook();
                using var mouseHook = new GlobalMouseHook();
                var window = new BongoWindow(config, skinManager, keyboardHook, mouseHook);
                window.ApplySkin("chesthair_monkey");

                // BananaTreeContainer must sit above BongoPetLayers in Z-order so right-edge clicks are not stolen
                Assert.True(
                    System.Windows.Controls.Panel.GetZIndex(window.BananaTreeContainer) >
                    System.Windows.Controls.Panel.GetZIndex(window.BongoPetLayers));

                // ToolTip must be a reusable Top-placed, non-hit-testable ToolTip instance
                var tooltip = Assert.IsType<System.Windows.Controls.ToolTip>(window.BananaTreeContainer.ToolTip);
                Assert.Equal(System.Windows.Controls.Primitives.PlacementMode.Top, tooltip.Placement);
                Assert.Same(window.BananaTreeContainer, tooltip.PlacementTarget);
                Assert.False(tooltip.IsHitTestVisible);

                // RefreshBananaTooltip must reuse the same ToolTip instance rather than replacing it
                window.RefreshBananaTooltip();
                Assert.Same(tooltip, window.BananaTreeContainer.ToolTip);

                // Position anchor guard: simulate ToolTip opening and an unexpected OS/DPI upward shift
                window.Show();
                window.Left = 400;
                window.Top = 300;
                double expectedLeft = window.Left;
                double expectedTop = window.Top;

                var openingMethod = typeof(BongoWindow).GetMethod("OnBananaTreeToolTipOpening",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.NotNull(openingMethod);
                openingMethod.Invoke(window, new object?[] { window.BananaTreeContainer, null });

                tooltip.IsOpen = true;
                window.Top = expectedTop - 40;
                Assert.Equal(expectedTop, window.Top, precision: 1);
                Assert.Equal(expectedLeft, window.Left, precision: 1);

                tooltip.IsOpen = false;
                window.Close();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    private static void RenderVisualToPng(FrameworkElement element, string filePath)
    {
        element.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        element.Arrange(new Rect(element.DesiredSize));
        element.UpdateLayout();

        int width = Math.Max(1, (int)Math.Ceiling(element.ActualWidth));
        int height = Math.Max(1, (int)Math.Ceiling(element.ActualHeight));

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            // Light neutral backdrop so transparency & glow read clearly in screenshots
            dc.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 246, 250)), null, new Rect(0, 0, width, height));
            var brush = new VisualBrush(element) { Stretch = Stretch.None };
            dc.DrawRectangle(brush, null, new Rect(0, 0, width, height));
        }

        var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(filePath);
        encoder.Save(fs);
    }
}
