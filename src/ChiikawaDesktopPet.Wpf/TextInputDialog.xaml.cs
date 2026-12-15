// src/ChiikawaDesktopPet.Wpf/TextInputDialog.xaml.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ChiikawaDesktopPet.Wpf;

public partial class TextInputDialog : Window
{
    private const string IndentUnit = "  ";
    private readonly string _characterName;
    private readonly string _defaultQuote;
    private bool _isInitialized;

    public string ResultText { get; private set; } = string.Empty;
    public TextAlignment ResultAlignment { get; private set; } = TextAlignment.Center;
    public double ResultFontSize { get; private set; } = 13.0;
    public double ResultImageMaxWidth { get; private set; } = 260.0;
    public double ResultImageMaxHeight { get; private set; } = 200.0;

    public TextInputDialog(
        string characterName,
        string currentText,
        TextAlignment currentAlignment = TextAlignment.Center,
        double currentFontSize = 13.0,
        double currentImageMaxWidth = 260.0,
        double currentImageMaxHeight = 200.0,
        string? displayNameOverride = null)
    {
        InitializeComponent();
        App.ApplyWindowIcon(this);
        _characterName = characterName;
        _defaultQuote = CharacterQuotes.GetDefaultQuote(characterName);

        string displayName = !string.IsNullOrWhiteSpace(displayNameOverride)
            ? displayNameOverride
            : App.GetCharacterDisplayName(characterName);
        Title = $"設定【{displayName}】對話文字";
        PromptLabel.Text = $"請輸入【{displayName}】頭頂對話框要顯示的文字（支援 Markdown 與圖片語法）：";

        InputTextBox.Text = MarkdownBubbleRenderer.NormalizeLineBreaks(currentText, "\n");
        DataObject.AddPastingHandler(InputTextBox, OnInputTextBoxPasting);
        ResultAlignment = currentAlignment;
        AlignLeftRadio.IsChecked = currentAlignment == TextAlignment.Left;
        AlignCenterRadio.IsChecked = currentAlignment == TextAlignment.Center;
        AlignRightRadio.IsChecked = currentAlignment == TextAlignment.Right;

        FontSizeSlider.Value = Math.Clamp(currentFontSize, 9.0, 36.0);
        ResultFontSize = FontSizeSlider.Value;

        ImageWidthSlider.Value = Math.Clamp(currentImageMaxWidth, 100.0, 360.0);
        ImageHeightSlider.Value = Math.Clamp(currentImageMaxHeight, 80.0, 300.0);
        ResultImageMaxWidth = ImageWidthSlider.Value;
        ResultImageMaxHeight = ImageHeightSlider.Value;

        _isInitialized = true;
        UpdatePreview();

        InputTextBox.SelectAll();
        UpdateOutdentButtonState();
        Loaded += (_, _) => InputTextBox.Focus();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            NativeMethods.DisableMinimizeButton(hwnd);
        }
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
            Activate();
        }
    }

    private TextAlignment GetSelectedAlignment()
    {
        if (AlignLeftRadio.IsChecked == true) return TextAlignment.Left;
        if (AlignRightRadio.IsChecked == true) return TextAlignment.Right;
        return TextAlignment.Center;
    }

    private void UpdatePreview()
    {
        if (!_isInitialized || PreviewBubbleText == null || PreviewBubbleBorder == null) return;

        var alignment = GetSelectedAlignment();
        double fontSize = FontSizeSlider.Value;
        double maxW = ImageWidthSlider.Value;
        double maxH = ImageHeightSlider.Value;

        PreviewBubbleBorder.MaxWidth = Math.Max(280, maxW + 40);

        string text = InputTextBox.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            PreviewBubbleText.RenderMarkdown("(無內容)", fontSize, alignment);
            PreviewBubbleText.Document.Foreground = new SolidColorBrush(Color.FromRgb(150, 150, 150));
            PreviewBubbleText.Document.FontStyle = FontStyles.Italic;
            return;
        }

        // 與實際氣泡用同一個元件，預覽才會一致
        PreviewBubbleText.RenderMarkdown(
            text,
            fontSize,
            alignment,
            maxW,
            maxH,
            onImageLoaded: null,
            onCheckboxToggled: OnPreviewCheckboxToggled);
    }

    private void OnPreviewCheckboxToggled(int index)
    {
        string currentText = InputTextBox.Text;
        string newText = MarkdownBubbleRenderer.ToggleCheckboxAt(currentText, index);
        if (newText != currentText)
        {
            int selStart = InputTextBox.SelectionStart;
            int selLength = InputTextBox.SelectionLength;
            InputTextBox.Text = newText;
            InputTextBox.SelectionStart = Math.Min(selStart, newText.Length);
            InputTextBox.SelectionLength = Math.Min(selLength, newText.Length - InputTextBox.SelectionStart);
        }
    }

    private void OnInputTextBoxTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        UpdatePreview();
        UpdateOutdentButtonState();
    }

    private void OnInputTextBoxSelectionChanged(object sender, RoutedEventArgs e)
    {
        UpdateOutdentButtonState();
    }

    private void OnInputTextBoxPasting(object sender, DataObjectPastingEventArgs e)
    {
        string? format = e.DataObject.GetDataPresent(DataFormats.UnicodeText)
            ? DataFormats.UnicodeText
            : e.DataObject.GetDataPresent(DataFormats.Text)
                ? DataFormats.Text
                : null;
        if (format == null) return;

        if (e.DataObject.GetData(format) is not string pastedText || !ContainsNonStandardLineBreak(pastedText))
        {
            return;
        }

        string normalized = MarkdownBubbleRenderer.NormalizeLineBreaks(pastedText, Environment.NewLine);
        var dataObject = new DataObject();
        dataObject.SetData(DataFormats.UnicodeText, normalized);
        dataObject.SetData(DataFormats.Text, normalized);
        e.DataObject = dataObject;
    }

    private void UpdateOutdentButtonState()
    {
        if (!_isInitialized || OutdentButton == null || InputTextBox == null) return;

        string text = InputTextBox.Text;
        GetSelectedLineRange(text, InputTextBox.SelectionStart, InputTextBox.SelectionLength, out int lineRangeStart, out int lineRangeEnd);
        string block = text[lineRangeStart..lineRangeEnd];
        var segments = SplitLinesPreservingBreaks(block);

        bool canOutdent = false;
        foreach (var seg in segments)
        {
            if (CountOneOutdentChars(seg.Content) > 0)
            {
                canOutdent = true;
                break;
            }
        }

        OutdentButton.IsEnabled = canOutdent;
    }

    private void OnAlignmentChanged(object sender, RoutedEventArgs e)
    {
        UpdatePreview();
    }

    private void OnFontSizeSliderValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        UpdatePreview();
    }

    private void OnImageDimensionsChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        UpdatePreview();
    }

    private void OnInputTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            e.Handled = true;
            OnOkClicked(sender, e);
            return;
        }

        if (e.Key == Key.Tab && (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) == ModifierKeys.None)
        {
            e.Handled = true;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
            {
                OutdentSelection();
            }
            else
            {
                IndentSelection();
            }
        }
    }

    private void OnBoldClicked(object sender, RoutedEventArgs e) => WrapSelection("**", "**", "粗體文字");
    private void OnItalicClicked(object sender, RoutedEventArgs e) => WrapSelection("*", "*", "斜體文字");
    private void OnStrikethroughClicked(object sender, RoutedEventArgs e) => WrapSelection("~~", "~~", "刪除線文字");
    private void OnHeadingClicked(object sender, RoutedEventArgs e) => InsertLinePrefix("### ");
    private void OnListClicked(object sender, RoutedEventArgs e) => InsertLinePrefix("- ");
    private void OnTaskListClicked(object sender, RoutedEventArgs e) => InsertLinePrefix("- [ ] ");
    private void OnIndentClicked(object sender, RoutedEventArgs e) => IndentSelection();
    private void OnOutdentClicked(object sender, RoutedEventArgs e) => OutdentSelection();
    private void OnQuoteClicked(object sender, RoutedEventArgs e) => InsertLinePrefix("> ");
    private void OnCodeClicked(object sender, RoutedEventArgs e) => WrapSelection("`", "`", "代碼");

    private void OnInsertLinkClicked(object sender, RoutedEventArgs e)
    {
        string title = InputTextBox.SelectionLength > 0 ? InputTextBox.SelectedText : "連結文字";
        InsertTextAtCursor($"[{title}](https://)");
    }

    private void OnInsertLocalImageClicked(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "選取本機圖片",
            Filter = "圖片檔案 (*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp|所有檔案 (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) == true)
        {
            string path = dialog.FileName;
            string alt = Path.GetFileNameWithoutExtension(path);
            string formattedPath = path.Contains(' ') ? $"<{path}>" : path;
            InsertTextAtCursor($"![{alt}]({formattedPath})");
        }
    }

    private void OnInsertWebImageClicked(object sender, RoutedEventArgs e)
    {
        InsertTextAtCursor("![圖片說明](https://example.com/image.png)");
    }

    private void WrapSelection(string prefix, string suffix, string fallbackText)
    {
        int selStart = InputTextBox.SelectionStart;
        int selLen = InputTextBox.SelectionLength;
        string selectedText = InputTextBox.SelectedText;

        if (selLen > 0)
        {
            InputTextBox.SelectedText = prefix + selectedText + suffix;
            InputTextBox.SelectionStart = selStart + prefix.Length;
            InputTextBox.SelectionLength = selectedText.Length;
        }
        else
        {
            InputTextBox.SelectedText = prefix + fallbackText + suffix;
            InputTextBox.SelectionStart = selStart + prefix.Length;
            InputTextBox.SelectionLength = fallbackText.Length;
        }
        InputTextBox.Focus();
    }

    private void IndentSelection()
    {
        string text = InputTextBox.Text;
        int selStart = InputTextBox.SelectionStart;
        int selLen = InputTextBox.SelectionLength;

        GetSelectedLineRange(text, selStart, selLen, out int lineRangeStart, out int lineRangeEnd);
        string block = text[lineRangeStart..lineRangeEnd];
        var segments = SplitLinesPreservingBreaks(block);
        var sb = new StringBuilder(block.Length + segments.Count * IndentUnit.Length);
        foreach (var seg in segments)
        {
            sb.Append(IndentUnit);
            sb.Append(seg.Content);
            sb.Append(seg.LineBreak);
        }

        string replacement = sb.ToString();
        if (text.Length - block.Length + replacement.Length > InputTextBox.MaxLength)
        {
            InputTextBox.Focus();
            return;
        }

        InputTextBox.Select(lineRangeStart, lineRangeEnd - lineRangeStart);
        InputTextBox.SelectedText = replacement;

        InputTextBox.Select(selStart + IndentUnit.Length, selLen + (segments.Count - 1) * IndentUnit.Length);

        // 預設「置中」時縮排視覺偏移會減半，自動切為「靠左」（使用者仍可手動切回）
        if (AlignCenterRadio.IsChecked == true)
        {
            AlignLeftRadio.IsChecked = true;
        }

        UpdateOutdentButtonState();
        InputTextBox.Focus();
    }

    private void OutdentSelection()
    {
        string text = InputTextBox.Text;
        int selStart = InputTextBox.SelectionStart;
        int selLen = InputTextBox.SelectionLength;

        GetSelectedLineRange(text, selStart, selLen, out int lineRangeStart, out int lineRangeEnd);
        string block = text[lineRangeStart..lineRangeEnd];
        var segments = SplitLinesPreservingBreaks(block);

        int totalRemoved = 0;
        int firstLineRemoved = 0;
        int lastLineRemoved = 0;
        int lastLineStart = lineRangeStart;
        var sb = new StringBuilder(block.Length);
        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            int removed = CountOneOutdentChars(seg.Content);
            if (i == 0)
            {
                firstLineRemoved = removed;
            }
            if (i == segments.Count - 1)
            {
                lastLineRemoved = removed;
                lastLineStart = lineRangeStart + seg.StartOffsetInBlock;
            }
            if (removed > 0)
            {
                sb.Append(seg.Content, removed, seg.Content.Length - removed);
                totalRemoved += removed;
            }
            else
            {
                sb.Append(seg.Content);
            }
            sb.Append(seg.LineBreak);
        }

        if (totalRemoved == 0)
        {
            UpdateOutdentButtonState();
            InputTextBox.Focus();
            return;
        }

        string replacement = sb.ToString();
        InputTextBox.Select(lineRangeStart, lineRangeEnd - lineRangeStart);
        InputTextBox.SelectedText = replacement;

        int offsetInFirstLine = selStart - lineRangeStart;
        int removedBeforeStart = Math.Min(firstLineRemoved, offsetInFirstLine);
        int newStart = selStart - removedBeforeStart;

        if (selLen == 0)
        {
            InputTextBox.Select(newStart, 0);
        }
        else
        {
            int selEnd = selStart + selLen;
            int offsetOfEndInLastLine = Math.Max(0, selEnd - lastLineStart);
            int removedAfterEnd = Math.Max(0, lastLineRemoved - offsetOfEndInLastLine);
            int newEnd = selEnd - (totalRemoved - removedAfterEnd);
            InputTextBox.Select(newStart, Math.Max(0, newEnd - newStart));
        }

        UpdateOutdentButtonState();
        InputTextBox.Focus();
    }

    private readonly record struct LineSegment(string Content, string LineBreak, int StartOffsetInBlock);

    private static bool IsLineBreakChar(char c)
        => c == '\n' || c == '\r' || c == '\v' || c == '\u0085' || c == '\u2028' || c == '\u2029';

    private static bool ContainsNonStandardLineBreak(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                    continue;
                }
                return true;
            }
            if (c == '\v' || c == '\u0085' || c == '\u2028' || c == '\u2029')
            {
                return true;
            }
        }
        return false;
    }

    private static List<LineSegment> SplitLinesPreservingBreaks(string text)
    {
        var segments = new List<LineSegment>();
        int lineStart = 0;
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (IsLineBreakChar(c))
            {
                int breakLen = (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') ? 2 : 1;
                segments.Add(new LineSegment(text[lineStart..i], text[i..(i + breakLen)], lineStart));
                i += breakLen;
                lineStart = i;
            }
            else
            {
                i++;
            }
        }
        segments.Add(new LineSegment(text[lineStart..], string.Empty, lineStart));
        return segments;
    }

    private static void GetSelectedLineRange(string text, int selStart, int selLen, out int lineRangeStart, out int lineRangeEnd)
    {
        int clampedStart = Math.Clamp(selStart, 0, text.Length);
        int clampedLen = Math.Clamp(selLen, 0, text.Length - clampedStart);

        // If caret somehow sits between '\r' and '\n', treat it as end of the preceding line
        int scanStart = clampedStart - 1;
        if (clampedStart > 0 && clampedStart < text.Length && text[clampedStart] == '\n' && text[clampedStart - 1] == '\r')
        {
            scanStart--;
        }

        lineRangeStart = 0;
        for (int i = scanStart; i >= 0; i--)
        {
            if (IsLineBreakChar(text[i]))
            {
                lineRangeStart = i + 1;
                break;
            }
        }

        int effectiveEnd = clampedStart + clampedLen;
        if (clampedLen > 0 && effectiveEnd > lineRangeStart && IsLineBreakChar(text[effectiveEnd - 1]))
        {
            char lastChar = text[effectiveEnd - 1];
            effectiveEnd--;
            if (lastChar == '\n' && effectiveEnd > lineRangeStart && text[effectiveEnd - 1] == '\r')
            {
                effectiveEnd--;
            }
        }

        lineRangeEnd = text.Length;
        for (int i = effectiveEnd; i < text.Length; i++)
        {
            if (IsLineBreakChar(text[i]))
            {
                lineRangeEnd = i;
                break;
            }
        }
    }

    private static int CountOneOutdentChars(string line)
    {
        if (string.IsNullOrEmpty(line)) return 0;
        if (line[0] == '\t' || line[0] == '\u3000') return 1;
        if (line.Length >= 2 && line[0] == ' ' && line[1] == ' ') return 2;
        if (line[0] == ' ') return 1;
        return 0;
    }

    private static int GetLeadingIndentLength(string line)
    {
        int i = 0;
        while (i < line.Length && (line[i] == ' ' || line[i] == '\t' || line[i] == '\u3000'))
        {
            i++;
        }
        return i;
    }

    private void InsertLinePrefix(string prefix)
    {
        int selStart = InputTextBox.SelectionStart;
        int selLen = InputTextBox.SelectionLength;
        string text = InputTextBox.Text;

        if (selLen > 0)
        {
            string selectedText = InputTextBox.SelectedText;
            var segments = SplitLinesPreservingBreaks(selectedText);
            var sb = new StringBuilder(selectedText.Length + segments.Count * prefix.Length);
            foreach (var seg in segments)
            {
                int indentLen = GetLeadingIndentLength(seg.Content);
                sb.Append(seg.Content, 0, indentLen);
                sb.Append(prefix);
                sb.Append(seg.Content, indentLen, seg.Content.Length - indentLen);
                sb.Append(seg.LineBreak);
            }
            string replacement = sb.ToString();
            InputTextBox.SelectedText = replacement;
            InputTextBox.Select(selStart, replacement.Length);
        }
        else
        {
            GetSelectedLineRange(text, selStart, 0, out int lineBegin, out _);
            int insertPos = lineBegin;
            while (insertPos < text.Length && (text[insertPos] == ' ' || text[insertPos] == '\t' || text[insertPos] == '\u3000'))
            {
                insertPos++;
            }

            InputTextBox.Select(insertPos, 0);
            InputTextBox.SelectedText = prefix;
            InputTextBox.Select(selStart >= insertPos ? selStart + prefix.Length : insertPos + prefix.Length, 0);
        }
        InputTextBox.Focus();
    }

    private void InsertTextAtCursor(string text)
    {
        int selStart = InputTextBox.SelectionStart;
        InputTextBox.SelectedText = text;
        InputTextBox.SelectionStart = selStart + text.Length;
        InputTextBox.SelectionLength = 0;
        InputTextBox.Focus();
    }

    private void OnResetClicked(object sender, RoutedEventArgs e)
    {
        InputTextBox.Text = _defaultQuote;
        AlignCenterRadio.IsChecked = true;
        FontSizeSlider.Value = 13.0;
        ImageWidthSlider.Value = 260.0;
        ImageHeightSlider.Value = 200.0;
        InputTextBox.SelectAll();
        InputTextBox.Focus();
        UpdatePreview();
    }

    private void OnOkClicked(object sender, RoutedEventArgs e)
    {
        string text = MarkdownBubbleRenderer.NormalizeDialogueText(InputTextBox.Text);
        ResultText = text;
        ResultFontSize = FontSizeSlider.Value;
        ResultAlignment = GetSelectedAlignment();
        ResultImageMaxWidth = ImageWidthSlider.Value;
        ResultImageMaxHeight = ImageHeightSlider.Value;

        DialogResult = true;
        Close();
    }

    private void OnCancelClicked(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
