// src/ChiikawaDesktopPet.Wpf.Tests/SelectableMarkdownBubbleTests.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using ChiikawaDesktopPet.Wpf;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class SelectableMarkdownBubbleTests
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

    private static List<Run> CollectRuns(FlowDocument doc)
    {
        var runs = new List<Run>();
        foreach (var para in doc.Blocks.OfType<Paragraph>())
        {
            CollectRunsFromInlines(para.Inlines, runs);
        }
        return runs;
    }

    private static void CollectRunsFromInlines(InlineCollection inlines, List<Run> runs)
    {
        foreach (var inline in inlines)
        {
            if (inline is Run r)
            {
                runs.Add(r);
            }
            else if (inline is Span s)
            {
                CollectRunsFromInlines(s.Inlines, runs);
            }
        }
    }

    [Fact]
    public void SelectAll_CopiesExactRawMarkdown()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            string md = "### 標題\n這是 **粗體** 與 [官方網站](https://example.com)\n- [x] 買牛奶\n- [ ] 寫程式";
            bubble.RenderMarkdown(md);
            bubble.SelectAll();

            Assert.Equal(md, bubble.GetSelectedMarkdownText());
        });
    }

    [Fact]
    public void PartialSelection_RestoresMarkdownFormattingAndCheckboxes()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            bubble.RenderMarkdown("這是 **非常重要的** 提醒與 [官方網站](https://example.com)");

            var boldRun = CollectRuns(bubble.Document).First(r => r.Text == "非常重要的");
            bubble.Selection.Select(boldRun.ContentStart, boldRun.ContentEnd);
            Assert.Equal("**非常重要的**", bubble.GetSelectedMarkdownText());

            var linkRun = CollectRuns(bubble.Document).First(r => r.Text == "官方網站");
            bubble.Selection.Select(linkRun.ContentStart, linkRun.ContentEnd);
            Assert.Equal("[官方網站](https://example.com)", bubble.GetSelectedMarkdownText());
        });
    }

    [Fact]
    public void PartialSelection_MixedStrikeBulletAndTaskCheckboxes_PreservesMarkdownSyntax()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            string md = "test\n~~sd~~\n- f\n- [x] done\n- [ ] todo";
            bubble.RenderMarkdown(md);

            var runs = CollectRuns(bubble.Document);
            var sdRun = runs.First(r => r.Text == "sd");
            var todoRun = runs.First(r => r.Text.Contains("todo"));

            bubble.Selection.Select(sdRun.ContentStart, todoRun.ContentEnd);
            Assert.Equal("~~sd~~\n- f\n- [x] done\n- [ ] todo", bubble.GetSelectedMarkdownText());
        });
    }

    [Fact]
    public void ShortText_ShrinksToFitInsteadOfStretchingToMaxWidth()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble
            {
                FontFamily = new System.Windows.Media.FontFamily("Microsoft JhengHei, Segoe UI, sans-serif"),
                FontSize = 13.0
            };
            bubble.RenderMarkdown("嗚拉!");
            bubble.Measure(new System.Windows.Size(340, 450));

            Assert.True(bubble.DesiredSize.Width < 120,
                $"Short bubble text should shrink-to-fit, but measured width was {bubble.DesiredSize.Width}");
            Assert.True(bubble.DesiredSize.Width > 10,
                $"Short bubble text width should be positive, got {bubble.DesiredSize.Width}");
        });
    }

    [Fact]
    public void ShortAsciiWord_InLoadedWindow_StaysOnSingleLine()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble
            {
                FontFamily = new System.Windows.Media.FontFamily("Microsoft JhengHei, Segoe UI, sans-serif"),
                FontSize = 13.0
            };
            var host = new Window
            {
                Width = 400,
                Height = 200,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                Left = -10000,
                Top = -10000,
                UseLayoutRounding = true,
                Content = new Border
                {
                    Padding = new Thickness(12, 7, 12, 7),
                    MaxWidth = 360,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = System.Windows.VerticalAlignment.Center,
                    Child = new ScrollViewer
                    {
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                        Content = bubble
                    }
                }
            };

            try
            {
                foreach (var sample in new[] { "test", "Hi", "吉伊卡哇", "**test**" })
                {
                    bubble.RenderMarkdown(sample, baseFontSize: 13.0, alignment: TextAlignment.Center);
                    if (!host.IsVisible)
                    {
                        host.Show();
                    }
                    host.UpdateLayout();

                    // Single line at FontSize=13 is ~17-24 DIP; wrapping to 2 lines jumps to >= 34 DIP
                    Assert.True(bubble.ActualHeight < 30.0,
                        $"Expected '{sample}' to stay on a single line, but ActualHeight={bubble.ActualHeight:0.##}, ActualWidth={bubble.ActualWidth:0.##}, PageWidth={bubble.Document.PageWidth:0.##}");
                }
            }
            finally
            {
                host.Close();
            }
        });
    }

    [Fact]
    public void ContextMenu_HasCopyAndSelectAllItems_WithCorrectEnabledState()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            bubble.RenderMarkdown("測試文字");

            Assert.NotNull(bubble.ContextMenu);
            var items = bubble.ContextMenu.Items.OfType<System.Windows.Controls.MenuItem>().ToList();
            Assert.Equal(2, items.Count);
            Assert.Equal("複製", items[0].Header);
            Assert.Equal("全選", items[1].Header);

            // Trigger menu state update with no selection
            bubble.OpenBubbleContextMenu();
            bubble.ContextMenu.IsOpen = false;
            Assert.False(items[0].IsEnabled);
            Assert.True(items[1].IsEnabled);

            // Select all and verify Copy becomes enabled
            bubble.SelectAll();
            bubble.OpenBubbleContextMenu();
            bubble.ContextMenu.IsOpen = false;
            Assert.True(items[0].IsEnabled);
            Assert.True(items[1].IsEnabled);
        });
    }

    [Fact]
    public void LostKeyboardFocus_ClearsSelection_UnlessContextMenuOpen()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            bubble.RenderMarkdown("測試文字");
            var other = new System.Windows.Controls.Button();

            void RaiseLostFocus() => bubble.RaiseEvent(new System.Windows.Input.KeyboardFocusChangedEventArgs(
                System.Windows.Input.Keyboard.PrimaryDevice, 0, bubble, other)
            { RoutedEvent = System.Windows.Input.Keyboard.LostKeyboardFocusEvent });

            bubble.SelectAll();
            bubble.ContextMenu.IsOpen = true;
            RaiseLostFocus();
            Assert.True(bubble.HasSelection);

            bubble.ContextMenu.IsOpen = false;
            RaiseLostFocus();
            Assert.False(bubble.HasSelection);
        });
    }

    [Fact]
    public void DataObjectCopying_DragDrop_IsNotIntercepted()
    {
        RunInSta(() =>
        {
            // 不選取任何文字，避免測試寫入真的剪貼簿
            var bubble = new SelectableMarkdownBubble();
            bubble.RenderMarkdown("測試文字");

            DataObjectCopyingEventArgs Raise(bool isDragDrop)
            {
                var args = new DataObjectCopyingEventArgs(new System.Windows.DataObject(), isDragDrop) { RoutedEvent = System.Windows.DataObject.CopyingEvent };
                bubble.RaiseEvent(args);
                return args;
            }

            Assert.False(Raise(isDragDrop: true).CommandCancelled);
            Assert.True(Raise(isDragDrop: false).CommandCancelled);
        });
    }

    [Fact]
    public void CharacterWindow_BubbleSelection_MarksInteractionActive()
    {
        RunInSta(() =>
        {
            var window = new CharacterWindow("hachiware");
            window.SetCustomText("哈囉 **吉伊**！");
            window.Show();

            Assert.False(window.BubbleText.HasSelection);
            Assert.False(window.IsBubbleInteractionActive);

            window.BubbleText.SelectAll();
            Assert.True(window.BubbleText.HasSelection);
            Assert.True(window.IsBubbleInteractionActive);
            Assert.Equal("哈囉 **吉伊**！", window.BubbleText.GetSelectedMarkdownText());

            window.BubbleText.ClearSelection();
            Assert.False(window.BubbleText.HasSelection);

            window.Close();
        });
    }

    [Fact]
    public void IndentedBubble_SelectAllAndPartialSelection_PreservesLeadingIndent()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            string md = "沒有縮排\n\t我有縮排\n\t\t- [ ] 子待辦";
            bubble.RenderMarkdown(md, baseFontSize: 13.0, alignment: TextAlignment.Left);

            bubble.SelectAll();
            Assert.Equal(md, bubble.GetSelectedMarkdownText());

            var runs = CollectRuns(bubble.Document);
            var indentedRun = runs.First(r => r.Text == "我有縮排");
            var taskRun = runs.First(r => r.Text.Contains("子待辦"));

            // Selecting from the start of paragraph 1 through paragraph 2 preserves both leading indents
            bubble.Selection.Select(indentedRun.ContentStart, taskRun.ContentEnd);
            Assert.Equal("\t我有縮排\n\t\t- [ ] 子待辦", bubble.GetSelectedMarkdownText());

            // Selecting only the middle of an indented line does not prepend leading tabs
            var midStart = indentedRun.ContentStart.GetPositionAtOffset(2);
            Assert.NotNull(midStart);
            bubble.Selection.Select(midStart!, indentedRun.ContentEnd);
            Assert.Equal("縮排", bubble.GetSelectedMarkdownText());
        });
    }

    [Fact]
    public void IndentedBubble_MeasureAccountsForLeftMargin()
    {
        RunInSta(() =>
        {
            var plainBubble = new SelectableMarkdownBubble
            {
                FontFamily = new System.Windows.Media.FontFamily("Microsoft JhengHei, Segoe UI, sans-serif"),
                FontSize = 13.0
            };
            plainBubble.RenderMarkdown("我有縮排", baseFontSize: 13.0, alignment: TextAlignment.Left);
            plainBubble.Measure(new System.Windows.Size(340, 450));

            var indentedBubble = new SelectableMarkdownBubble
            {
                FontFamily = new System.Windows.Media.FontFamily("Microsoft JhengHei, Segoe UI, sans-serif"),
                FontSize = 13.0
            };
            indentedBubble.RenderMarkdown("\t我有縮排", baseFontSize: 13.0, alignment: TextAlignment.Left);
            indentedBubble.Measure(new System.Windows.Size(340, 450));

            Assert.True(indentedBubble.DesiredSize.Width >= plainBubble.DesiredSize.Width + 24.0,
                $"Expected indented bubble width ({indentedBubble.DesiredSize.Width:0.##}) to exceed plain width ({plainBubble.DesiredSize.Width:0.##}) by ~26 DIP.");
        });
    }
}
