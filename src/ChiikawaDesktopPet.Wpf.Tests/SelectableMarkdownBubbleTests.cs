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
    public void BoldSelection_FullVsPartial_MapsRawMarkdownCorrectly()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            string md = "這是 **非常重要的** 提醒";
            bubble.RenderMarkdown(md);

            var boldRun = CollectRuns(bubble.Document).First(r => r.Text == "非常重要的");

            // Full bold text selected -> preserves **...**
            bubble.Selection.Select(boldRun.ContentStart, boldRun.ContentEnd);
            Assert.Equal("**非常重要的**", bubble.GetSelectedMarkdownText());

            // Partial bold text ("重要") selected -> plain substring without **
            var start = boldRun.ContentStart.GetPositionAtOffset(2);
            var end = boldRun.ContentStart.GetPositionAtOffset(4);
            Assert.NotNull(start);
            Assert.NotNull(end);
            bubble.Selection.Select(start, end);
            Assert.Equal("重要", bubble.GetSelectedMarkdownText());
        });
    }

    [Fact]
    public void HyperlinkSelection_FullVsPartial_MapsRawMarkdownCorrectly()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            string md = "請看 [官方網站](https://example.com) 說明";
            bubble.RenderMarkdown(md);

            var linkRun = CollectRuns(bubble.Document).First(r => r.Text == "官方網站");

            // Full link text -> preserves [官方網站](https://example.com)
            bubble.Selection.Select(linkRun.ContentStart, linkRun.ContentEnd);
            Assert.Equal("[官方網站](https://example.com)", bubble.GetSelectedMarkdownText());

            // Partial link text ("官方") -> plain substring
            var end = linkRun.ContentStart.GetPositionAtOffset(2);
            Assert.NotNull(end);
            bubble.Selection.Select(linkRun.ContentStart, end);
            Assert.Equal("官方", bubble.GetSelectedMarkdownText());
        });
    }

    [Fact]
    public void InlineCodeSelection_FullVsPartial_MapsRawMarkdownCorrectly()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            string md = "執行 `dotnet test` 測試";
            bubble.RenderMarkdown(md);

            var codeRun = CollectRuns(bubble.Document).First(r => r.Text == "dotnet test");

            // Full inline code -> preserves backticks
            bubble.Selection.Select(codeRun.ContentStart, codeRun.ContentEnd);
            Assert.Equal("`dotnet test`", bubble.GetSelectedMarkdownText());

            // Partial inline code ("dotnet") -> plain substring
            var end = codeRun.ContentStart.GetPositionAtOffset(6);
            Assert.NotNull(end);
            bubble.Selection.Select(codeRun.ContentStart, end);
            Assert.Equal("dotnet", bubble.GetSelectedMarkdownText());
        });
    }

    [Fact]
    public void FencedCodeBlock_IsSelectableAndMapsRawMarkdown()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            string md = "範例：\n```csharp\nvar x = 1;\n```";
            bubble.RenderMarkdown(md);

            var codeRun = CollectRuns(bubble.Document).First(r => r.Text == "var x = 1;");

            // Partial selection inside code block
            var end = codeRun.ContentStart.GetPositionAtOffset(5);
            Assert.NotNull(end);
            bubble.Selection.Select(codeRun.ContentStart, end);
            Assert.Equal("var x", bubble.GetSelectedMarkdownText());

            // Full code block selected -> preserves fenced syntax
            bubble.Selection.Select(codeRun.ContentStart, codeRun.ContentEnd);
            Assert.Equal("```csharp\nvar x = 1;\n```", bubble.GetSelectedMarkdownText());
        });
    }

    [Fact]
    public void TaskListSelection_TextOnlyVsWholeItem_MapsRawMarkdownCorrectly()
    {
        RunInSta(() =>
        {
            var bubble = new SelectableMarkdownBubble();
            string md = "- [x] 買牛奶\n- [ ] 寫程式";
            bubble.RenderMarkdown(md);

            var milkRun = CollectRuns(bubble.Document).First(r => r.Text.Contains("買牛奶"));
            // Selecting just the text without checkbox -> plain text
            bubble.Selection.Select(milkRun.ContentStart, milkRun.ContentEnd);
            Assert.Equal("買牛奶", bubble.GetSelectedMarkdownText().Trim());

            // Selecting from start of document through end of first item -> includes "- [x] 買牛奶"
            bubble.Selection.Select(bubble.Document.ContentStart, milkRun.ContentEnd);
            Assert.Equal("- [x] 買牛奶", bubble.GetSelectedMarkdownText());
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
}
