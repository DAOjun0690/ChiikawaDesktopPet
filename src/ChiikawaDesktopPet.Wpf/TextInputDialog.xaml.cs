// src/ChiikawaDesktopPet.Wpf/TextInputDialog.xaml.cs
using System;
using System.IO;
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

        InputTextBox.Text = currentText;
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

    private void UpdateOutdentButtonState()
    {
        if (!_isInitialized || OutdentButton == null || InputTextBox == null) return;

        string text = InputTextBox.Text;
        GetSelectedLineRange(text, InputTextBox.SelectionStart, InputTextBox.SelectionLength, out int lineRangeStart, out int lineRangeEnd);
        string block = text[lineRangeStart..lineRangeEnd];
        string[] lines = block.Split('\n');

        bool canOutdent = false;
        foreach (string line in lines)
        {
            if (CountOneOutdentChars(line) > 0)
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
        string[] lines = block.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = IndentUnit + lines[i];
        }

        string replacement = string.Join('\n', lines);
        if (text.Length - block.Length + replacement.Length > InputTextBox.MaxLength)
        {
            InputTextBox.Focus();
            return;
        }

        InputTextBox.Select(lineRangeStart, lineRangeEnd - lineRangeStart);
        InputTextBox.SelectedText = replacement;

        InputTextBox.SelectionStart = selStart + IndentUnit.Length;
        InputTextBox.SelectionLength = selLen + (lines.Length - 1) * IndentUnit.Length;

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
        string[] lines = block.Split('\n');

        int totalRemoved = 0;
        int firstLineRemoved = 0;
        int lastLineRemoved = 0;
        int lastLineStart = lineRangeStart;
        int currentLineStart = lineRangeStart;
        for (int i = 0; i < lines.Length; i++)
        {
            int originalLineLen = lines[i].Length;
            int removed = CountOneOutdentChars(lines[i]);
            if (i == 0)
            {
                firstLineRemoved = removed;
            }
            if (i == lines.Length - 1)
            {
                lastLineRemoved = removed;
                lastLineStart = currentLineStart;
            }
            if (removed > 0)
            {
                lines[i] = lines[i][removed..];
                totalRemoved += removed;
            }
            currentLineStart += originalLineLen + 1;
        }

        if (totalRemoved == 0)
        {
            UpdateOutdentButtonState();
            InputTextBox.Focus();
            return;
        }

        string replacement = string.Join('\n', lines);
        InputTextBox.Select(lineRangeStart, lineRangeEnd - lineRangeStart);
        InputTextBox.SelectedText = replacement;

        int offsetInFirstLine = selStart - lineRangeStart;
        int removedBeforeStart = Math.Min(firstLineRemoved, offsetInFirstLine);
        int newStart = selStart - removedBeforeStart;

        if (selLen == 0)
        {
            InputTextBox.SelectionStart = newStart;
            InputTextBox.SelectionLength = 0;
        }
        else
        {
            int selEnd = selStart + selLen;
            int offsetOfEndInLastLine = Math.Max(0, selEnd - lastLineStart);
            int removedAfterEnd = Math.Max(0, lastLineRemoved - offsetOfEndInLastLine);
            int newEnd = selEnd - (totalRemoved - removedAfterEnd);
            InputTextBox.SelectionStart = newStart;
            InputTextBox.SelectionLength = Math.Max(0, newEnd - newStart);
        }

        UpdateOutdentButtonState();
        InputTextBox.Focus();
    }

    private static void GetSelectedLineRange(string text, int selStart, int selLen, out int lineRangeStart, out int lineRangeEnd)
    {
        int prevNewline = selStart > 0 ? text.LastIndexOf('\n', selStart - 1) : -1;
        lineRangeStart = prevNewline < 0 ? 0 : prevNewline + 1;

        int effectiveEnd = selStart + selLen;
        if (selLen > 0 && effectiveEnd > lineRangeStart && text[effectiveEnd - 1] == '\n')
        {
            effectiveEnd--;
            if (effectiveEnd > lineRangeStart && text[effectiveEnd - 1] == '\r')
            {
                effectiveEnd--;
            }
        }

        int nextNewline = effectiveEnd < text.Length ? text.IndexOf('\n', effectiveEnd) : -1;
        lineRangeEnd = nextNewline < 0 ? text.Length : nextNewline;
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
            var lines = selectedText.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int indentLen = GetLeadingIndentLength(lines[i]);
                lines[i] = lines[i][..indentLen] + prefix + lines[i][indentLen..];
            }
            string replacement = string.Join('\n', lines);
            InputTextBox.SelectedText = replacement;
            InputTextBox.SelectionStart = selStart;
            InputTextBox.SelectionLength = replacement.Length;
        }
        else
        {
            int lineStart = selStart > 0 ? text.LastIndexOf('\n', selStart - 1) : -1;
            int lineBegin = lineStart < 0 ? 0 : lineStart + 1;
            int insertPos = lineBegin;
            while (insertPos < text.Length && (text[insertPos] == ' ' || text[insertPos] == '\t' || text[insertPos] == '\u3000'))
            {
                insertPos++;
            }

            InputTextBox.Text = text.Insert(insertPos, prefix);
            InputTextBox.SelectionStart = selStart >= insertPos ? selStart + prefix.Length : insertPos + prefix.Length;
            InputTextBox.SelectionLength = 0;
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
