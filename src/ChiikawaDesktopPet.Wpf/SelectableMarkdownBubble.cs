// src/ChiikawaDesktopPet.Wpf/SelectableMarkdownBubble.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace ChiikawaDesktopPet.Wpf;

/// <summary>
/// Read-only Markdown speech bubble control based on RichTextBox that supports
/// shrink-to-fit sizing, text selection, independent Copy/Select-All context menu,
/// and plain-text clipboard copying (raw Markdown when everything is selected).
/// </summary>
public class SelectableMarkdownBubble : RichTextBox
{
    private readonly ContextMenu _bubbleContextMenu;
    private readonly MenuItem _copyMenuItem;
    private readonly MenuItem _selectAllMenuItem;
    private bool _isContextMenuOpen;
    private bool _hadSelection;

    public string RawMarkdown { get; private set; } = string.Empty;
    public bool HasSelection => !Selection.IsEmpty;
    public bool IsContextMenuOpen => _isContextMenuOpen;

    public event Action? InteractionStateChanged;

    /// <summary>
    /// Exposes the rendered FlowDocument inlines for inspection and test compatibility.
    /// </summary>
    public IEnumerable<Inline> Inlines
    {
        get
        {
            if (Document == null) yield break;
            foreach (var para in Document.Blocks.OfType<Paragraph>())
            {
                foreach (var inline in para.Inlines)
                {
                    yield return inline;
                }
            }
        }
    }

    public SelectableMarkdownBubble()
    {
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        IsDocumentEnabled = true;
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(0);
        Margin = new Thickness(0);
        Focusable = true;
        Cursor = Cursors.IBeam;
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        SelectionBrush = new SolidColorBrush(Color.FromRgb(51, 153, 255));
        SelectionOpacity = 0.4;
        Document = new FlowDocument
        {
            PagePadding = new Thickness(0)
        };

        // Override Copy command to write plain-text raw Markdown only
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, OnCopyExecuted, OnCopyCanExecute));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.SelectAll, OnSelectAllExecuted, OnSelectAllCanExecute));

        // Safety net: strip rich formats if WPF initiates a copy via DataObject
        DataObject.AddCopyingHandler(this, OnDataObjectCopying);

        _copyMenuItem = new MenuItem
        {
            Header = "複製",
            InputGestureText = "Ctrl+C"
        };
        _copyMenuItem.Click += (_, _) => CopySelectionAsPlainText();

        _selectAllMenuItem = new MenuItem
        {
            Header = "全選",
            InputGestureText = "Ctrl+A"
        };
        _selectAllMenuItem.Click += (_, _) =>
        {
            Focus();
            SelectAll();
        };

        _bubbleContextMenu = new ContextMenu();
        _bubbleContextMenu.Items.Add(_copyMenuItem);
        _bubbleContextMenu.Items.Add(_selectAllMenuItem);
        _bubbleContextMenu.Opened += (_, _) =>
        {
            _isContextMenuOpen = true;
            UpdateContextMenuItems();
            InteractionStateChanged?.Invoke();
        };
        _bubbleContextMenu.Closed += (_, _) =>
        {
            _isContextMenuOpen = false;
            InteractionStateChanged?.Invoke();
        };

        ContextMenu = _bubbleContextMenu;
        ContextMenuOpening += (_, _) => UpdateContextMenuItems();

        SelectionChanged += (_, _) =>
        {
            bool hasSelection = HasSelection;
            if (hasSelection != _hadSelection)
            {
                _hadSelection = hasSelection;
                InteractionStateChanged?.Invoke();
            }
        };
    }

    public void RenderMarkdown(
        string? markdownText,
        double baseFontSize = 13.0,
        TextAlignment alignment = TextAlignment.Center,
        double maxImageWidth = 260.0,
        double maxImageHeight = 200.0,
        Action? onImageLoaded = null,
        Action<int>? onCheckboxToggled = null)
    {
        RawMarkdown = markdownText ?? string.Empty;
        FontSize = baseFontSize;

        var doc = new FlowDocument
        {
            PagePadding = new Thickness(0),
            FontFamily = FontFamily,
            FontSize = baseFontSize,
            Foreground = Foreground,
            TextAlignment = alignment
        };

        MarkdownBubbleRenderer.Render(
            doc,
            markdownText,
            baseFontSize,
            alignment,
            maxImageWidth,
            maxImageHeight,
            onImageLoaded,
            onCheckboxToggled);

        Document = doc;
        ClearSelection();
        InvalidateMeasure();
    }

    public void ClearSelection()
    {
        if (Document != null && !Selection.IsEmpty)
        {
            Selection.Select(Document.ContentStart, Document.ContentStart);
        }
    }

    // 全選複製原始 Markdown；部分選取沿 Inline 樹還原對應的 Markdown 語法與勾選框（[ ] / [x]）
    public string GetSelectedMarkdownText()
    {
        if (Document == null || Selection.IsEmpty)
        {
            return string.Empty;
        }

        bool isAll = Selection.Start.CompareTo(Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward)) <= 0
            && Selection.End.CompareTo(Document.ContentEnd.GetInsertionPosition(LogicalDirection.Backward)) >= 0;
        if (isAll)
        {
            return RawMarkdown;
        }

        var sb = new System.Text.StringBuilder();
        bool firstParagraph = true;
        foreach (var para in Document.Blocks.OfType<Paragraph>())
        {
            if (para.ElementEnd.CompareTo(Selection.Start) <= 0 || para.ElementStart.CompareTo(Selection.End) >= 0)
            {
                continue;
            }

            var paraSb = new System.Text.StringBuilder();
            AppendSelectedInlines(para.Inlines, Selection.Start, Selection.End, paraSb);
            if (paraSb.Length == 0)
            {
                continue;
            }

            if (!firstParagraph) sb.Append('\n');
            firstParagraph = false;

            string? paraPrefix = MarkdownBubbleRenderer.GetMarkdownPrefix(para);
            if (!string.IsNullOrEmpty(paraPrefix))
            {
                var firstInsertionPos = para.ContentStart.GetInsertionPosition(LogicalDirection.Forward) ?? para.ContentStart;
                if (Selection.Start.CompareTo(firstInsertionPos) <= 0)
                {
                    sb.Append(paraPrefix);
                }
            }

            sb.Append(paraSb);
        }

        return sb.Length > 0 ? sb.ToString() : Selection.Text;
    }

    private static void AppendSelectedInlines(
        InlineCollection inlines,
        TextPointer selStart,
        TextPointer selEnd,
        System.Text.StringBuilder sb)
    {
        foreach (var inline in inlines)
        {
            if (inline.ElementEnd.CompareTo(selStart) <= 0 || inline.ElementStart.CompareTo(selEnd) >= 0)
            {
                continue;
            }

            switch (inline)
            {
                case LineBreak:
                    sb.Append('\n');
                    break;

                case InlineUIContainer uic:
                {
                    string? replacement = MarkdownBubbleRenderer.GetMarkdownReplacement(uic);
                    if (!string.IsNullOrEmpty(replacement))
                    {
                        sb.Append(replacement);
                    }
                    break;
                }

                case Run run:
                {
                    var start = selStart.CompareTo(run.ContentStart) > 0 ? selStart : run.ContentStart;
                    var end = selEnd.CompareTo(run.ContentEnd) < 0 ? selEnd : run.ContentEnd;
                    if (start.CompareTo(end) >= 0) break;

                    string selectedText = new TextRange(start, end).Text;
                    if (string.IsNullOrEmpty(selectedText)) break;

                    string? replacement = MarkdownBubbleRenderer.GetMarkdownReplacement(run);
                    if (!string.IsNullOrEmpty(replacement) &&
                        start.CompareTo(run.ContentStart) <= 0 &&
                        end.CompareTo(run.ContentEnd) >= 0)
                    {
                        sb.Append(replacement);
                    }
                    else
                    {
                        string? prefix = MarkdownBubbleRenderer.GetMarkdownPrefix(run);
                        string? suffix = MarkdownBubbleRenderer.GetMarkdownSuffix(run);
                        if (!string.IsNullOrEmpty(prefix)) sb.Append(prefix);
                        sb.Append(selectedText);
                        if (!string.IsNullOrEmpty(suffix)) sb.Append(suffix);
                    }
                    break;
                }

                case Span span:
                {
                    var innerSb = new System.Text.StringBuilder();
                    AppendSelectedInlines(span.Inlines, selStart, selEnd, innerSb);
                    if (innerSb.Length == 0) break;

                    string? prefix = MarkdownBubbleRenderer.GetMarkdownPrefix(span);
                    string? suffix = MarkdownBubbleRenderer.GetMarkdownSuffix(span);
                    if (!string.IsNullOrEmpty(prefix)) sb.Append(prefix);
                    sb.Append(innerSb);
                    if (!string.IsNullOrEmpty(suffix)) sb.Append(suffix);
                    break;
                }
            }
        }
    }

    public bool CopySelectionAsPlainText()
    {
        string text = GetSelectedMarkdownText();
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        return TrySetClipboardPlainText(text);
    }

    public void OpenBubbleContextMenu()
    {
        if (!IsKeyboardFocusWithin)
        {
            Focus();
        }
        UpdateContextMenuItems();
        _bubbleContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        _bubbleContextMenu.IsOpen = true;
    }

    public static bool IsElementInside(object? source, DependencyObject ancestor)
    {
        var current = source as DependencyObject;
        while (current != null)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }

            if (current is Visual or System.Windows.Media.Media3D.Visual3D)
            {
                current = VisualTreeHelper.GetParent(current);
            }
            else
            {
                current = LogicalTreeHelper.GetParent(current);
            }
        }
        return false;
    }

    private void UpdateContextMenuItems()
    {
        _copyMenuItem.IsEnabled = HasSelection;
        _selectAllMenuItem.IsEnabled = !string.IsNullOrEmpty(RawMarkdown);
    }

    private void OnCopyCanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = HasSelection;
        e.Handled = true;
    }

    private void OnCopyExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        CopySelectionAsPlainText();
        e.Handled = true;
    }

    private void OnSelectAllCanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = !string.IsNullOrEmpty(RawMarkdown);
        e.Handled = true;
    }

    private void OnSelectAllExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        SelectAll();
        e.Handled = true;
    }

    private void OnDataObjectCopying(object sender, DataObjectCopyingEventArgs e)
    {
        // 拖放也會觸發這個事件，不能趁機改寫使用者的剪貼簿
        if (e.IsDragDrop) return;

        string plainText = GetSelectedMarkdownText();
        e.CancelCommand();
        e.Handled = true;

        if (!string.IsNullOrEmpty(plainText))
        {
            TrySetClipboardPlainText(plainText);
        }
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        // Let clicks inside the bubble focus this control so Ctrl+C / Ctrl+A work immediately
        if (!IsKeyboardFocusWithin)
        {
            Focus();
        }
        base.OnPreviewMouseLeftButtonDown(e);
    }

    protected override void OnPreviewMouseRightButtonDown(MouseButtonEventArgs e)
    {
        // Preserve existing text selection when right-clicking to open the Copy/Select-All menu
        if (!IsKeyboardFocusWithin)
        {
            Focus();
        }
        base.OnPreviewMouseRightButtonDown(e);
    }

    // 失焦就清掉選取，否則 HasSelection 一直為真，氣泡計時器永遠暫停；右鍵選單開啟時除外
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (_bubbleContextMenu.IsOpen
            || IsElementInside(e.NewFocus, this)
            || IsElementInside(e.NewFocus, _bubbleContextMenu))
        {
            return;
        }
        ClearSelection();
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (Document == null)
        {
            return base.MeasureOverride(constraint);
        }

        double maxWidth = double.IsInfinity(constraint.Width) || double.IsNaN(constraint.Width)
            ? 360.0
            : Math.Max(1.0, constraint.Width);

        double naturalWidth = MeasureNaturalContentWidth(maxWidth);
        // WPF RichTextBox's FlowDocumentView reserves ~10 DIP (5px left + 5px right) for caret/editing inset;
        // add 14 DIP total (10 DIP inset + 4 DIP subpixel/layout-rounding buffer) so single-line text never wraps prematurely.
        double targetWidth = Math.Min(maxWidth, Math.Max(1.0, Math.Ceiling(naturalWidth) + 14.0));

        Document.PageWidth = targetWidth;
        var measured = base.MeasureOverride(new Size(targetWidth, constraint.Height));
        return new Size(Math.Min(targetWidth, measured.Width), measured.Height);
    }

    private double MeasureNaturalContentWidth(double maxWidth)
    {
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double maxLineWidth = 0.0;

        foreach (var block in Document.Blocks)
        {
            if (block is Paragraph para)
            {
                if (para.Inlines.Count == 0)
                {
                    continue;
                }

                double horizontalMargin = Math.Max(0.0, para.Margin.Left) + Math.Max(0.0, para.Margin.Right);
                double availableInlineWidth = Math.Max(1.0, maxWidth - horizontalMargin);
                double currentLineWidth = horizontalMargin;
                MeasureInlinesWidth(
                    para.Inlines,
                    para.FontFamily ?? FontFamily,
                    para.FontStyle,
                    para.FontWeight,
                    para.FontStretch,
                    para.FontSize > 0 ? para.FontSize : FontSize,
                    availableInlineWidth,
                    horizontalMargin,
                    dpi,
                    ref currentLineWidth,
                    ref maxLineWidth);
                if (currentLineWidth > maxLineWidth)
                {
                    maxLineWidth = currentLineWidth;
                }
            }
        }

        return maxLineWidth;
    }

    private static void MeasureInlinesWidth(
        InlineCollection inlines,
        FontFamily fontFamily,
        FontStyle fontStyle,
        FontWeight fontWeight,
        FontStretch fontStretch,
        double fontSize,
        double maxWidth,
        double lineStartMargin,
        double dpi,
        ref double currentLineWidth,
        ref double maxLineWidth)
    {
        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case LineBreak:
                    if (currentLineWidth > maxLineWidth) maxLineWidth = currentLineWidth;
                    currentLineWidth = lineStartMargin;
                    break;

                case Run run when !string.IsNullOrEmpty(run.Text):
                {
                    var typeface = new Typeface(
                        run.FontFamily ?? fontFamily,
                        run.FontStyle,
                        run.FontWeight,
                        run.FontStretch);
                    double size = run.FontSize > 0 ? run.FontSize : fontSize;
                    var ft = new FormattedText(
                        run.Text,
                        CultureInfo.CurrentUICulture,
                        FlowDirection.LeftToRight,
                        typeface,
                        size,
                        Brushes.Black,
                        dpi);
                    currentLineWidth += ft.WidthIncludingTrailingWhitespace;
                    break;
                }

                case InlineUIContainer uic when uic.Child != null:
                {
                    uic.Child.Measure(new Size(maxWidth, double.PositiveInfinity));
                    double childW = uic.Child.DesiredSize.Width;
                    if (double.IsFinite(childW))
                    {
                        currentLineWidth += childW;
                    }
                    break;
                }

                case Span span:
                {
                    MeasureInlinesWidth(
                        span.Inlines,
                        span.FontFamily ?? fontFamily,
                        span.FontStyle,
                        span.FontWeight,
                        span.FontStretch,
                        span.FontSize > 0 ? span.FontSize : fontSize,
                        maxWidth,
                        lineStartMargin,
                        dpi,
                        ref currentLineWidth,
                        ref maxLineWidth);
                    break;
                }
            }
        }
    }

    private static bool TrySetClipboardPlainText(string text)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                Clipboard.SetText(text, TextDataFormat.UnicodeText);
                return true;
            }
            catch (COMException)
            {
                if (attempt == 2) return false;
                System.Threading.Thread.Sleep(20);
            }
        }

        return false;
    }
}
