// src/ChiikawaDesktopPet.Wpf/MarkdownBubbleRenderer.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig;
using Markdig.Extensions.TaskLists;
using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace ChiikawaDesktopPet.Wpf;

public static class MarkdownBubbleRenderer
{
    public static readonly DependencyProperty MarkdownPrefixProperty = DependencyProperty.RegisterAttached(
        "MarkdownPrefix",
        typeof(string),
        typeof(MarkdownBubbleRenderer),
        new PropertyMetadata(null));

    public static readonly DependencyProperty MarkdownSuffixProperty = DependencyProperty.RegisterAttached(
        "MarkdownSuffix",
        typeof(string),
        typeof(MarkdownBubbleRenderer),
        new PropertyMetadata(null));

    public static readonly DependencyProperty MarkdownReplacementProperty = DependencyProperty.RegisterAttached(
        "MarkdownReplacement",
        typeof(string),
        typeof(MarkdownBubbleRenderer),
        new PropertyMetadata(null));

    public static string? GetMarkdownPrefix(DependencyObject obj) => (string?)obj.GetValue(MarkdownPrefixProperty);
    public static void SetMarkdownPrefix(DependencyObject obj, string? value) => obj.SetValue(MarkdownPrefixProperty, value);

    public static string? GetMarkdownSuffix(DependencyObject obj) => (string?)obj.GetValue(MarkdownSuffixProperty);
    public static void SetMarkdownSuffix(DependencyObject obj, string? value) => obj.SetValue(MarkdownSuffixProperty, value);

    public static string? GetMarkdownReplacement(DependencyObject obj) => (string?)obj.GetValue(MarkdownReplacementProperty);
    public static void SetMarkdownReplacement(DependencyObject obj, string? value) => obj.SetValue(MarkdownReplacementProperty, value);
    public const int MaxIndentLevel = 5;
    public const double IndentWidthFactor = 2.0;

    private static readonly MarkdownPipeline Pipeline = BuildPipeline();

    private static MarkdownPipeline BuildPipeline()
    {
        var builder = new MarkdownPipelineBuilder()
            .UsePreciseSourceLocation()
            .UseEmphasisExtras()
            .UseTaskLists();
        // 停用 Indented Code Block，讓行首 Tab / 空白固定作為縮排使用（程式碼區塊統一使用 ```）
        builder.BlockParsers.TryRemove<IndentedCodeBlockParser>();
        return builder.Build();
    }

    private static readonly Regex ImagePatternRegex = new(@"!\[.*?\]\(.*?\)", RegexOptions.Compiled);

    private static readonly Regex UnbracketedLinkWithSpacesRegex = new(
        @"(?<prefix>!?\[(?<alt>[^\]]*)\]\()(?<url>[^<>\r\n)]+)(?<suffix>\))",
        RegexOptions.Compiled);

    private static readonly Regex StandaloneCheckboxRegex = new(
        @"(?m)^([ \t\u3000]*)\[([ xX])\](?:\s+|$)",
        RegexOptions.Compiled);

    public static string NormalizeDialogueText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return NormalizeLineBreaks(text, "\n").TrimStart('\n').TrimEnd();
    }

    internal static string NormalizeLineBreaks(string text, string newLine = "\n")
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }
                sb.Append(newLine);
            }
            else if (c == '\n' || c == '\v' || c == '\u0085' || c == '\u2028' || c == '\u2029')
            {
                sb.Append(newLine);
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    public static double GetIndentPixels(int indentLevel, double baseFontSize)
    {
        int clamped = Math.Clamp(indentLevel, 0, MaxIndentLevel);
        return clamped * baseFontSize * IndentWidthFactor;
    }

    internal static int ParseLeadingIndent(string line, out string rawIndent, out string content)
    {
        int i = 0;
        int levels = 0;
        int pendingSpaces = 0;

        while (i < line.Length)
        {
            char c = line[i];
            if (c == '\t' || c == '\u3000')
            {
                levels += 1 + (pendingSpaces / 2);
                pendingSpaces = 0;
                i++;
            }
            else if (c == ' ')
            {
                pendingSpaces++;
                i++;
            }
            else
            {
                break;
            }
        }

        levels += pendingSpaces / 2;

        if (levels == 0)
        {
            rawIndent = string.Empty;
            content = line;
            return 0;
        }

        rawIndent = line[..i];
        content = line[i..];
        return levels;
    }

    private static bool TryMatchFenceOpen(string content, out char fenceChar, out int fenceLength)
    {
        fenceChar = '\0';
        fenceLength = 0;
        if (content.Length < 3) return false;

        char c = content[0];
        if (c != '`' && c != '~') return false;

        int count = 0;
        while (count < content.Length && content[count] == c)
        {
            count++;
        }

        if (count < 3) return false;

        // CommonMark: backtick fence info string cannot contain backticks
        if (c == '`' && content.IndexOf('`', count) >= 0) return false;

        fenceChar = c;
        fenceLength = count;
        return true;
    }

    private static bool IsFenceClose(string content, char fenceChar, int minLength)
    {
        int count = 0;
        while (count < content.Length && content[count] == fenceChar)
        {
            count++;
        }

        if (count < minLength) return false;

        for (int i = count; i < content.Length; i++)
        {
            if (content[i] != ' ' && content[i] != '\t')
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasAnyIndentedLineOutsideFences(string text)
    {
        string[] lines = NormalizeLineBreaks(text, "\n").Split('\n');
        bool inFence = false;
        char fenceChar = '\0';
        int fenceLength = 0;

        foreach (string line in lines)
        {
            int level = ParseLeadingIndent(line, out _, out string content);
            if (inFence)
            {
                if (IsFenceClose(content, fenceChar, fenceLength))
                {
                    inFence = false;
                }
                continue;
            }

            if (TryMatchFenceOpen(content, out char openChar, out int openLen))
            {
                if (level > 0) return true;
                inFence = true;
                fenceChar = openChar;
                fenceLength = openLen;
                continue;
            }

            if (level > 0 && !string.IsNullOrWhiteSpace(content))
            {
                return true;
            }
        }

        return false;
    }

    private static readonly Regex GeneralCheckboxRegex = new(
        @"(?<![-*+]\s*)(?<!\d+\.\s*)(?<!\!)(?<!\[)\[([ xX])\](?!\()",
        RegexOptions.Compiled);

    private static readonly Regex CheckboxPatternRegex = new(
        @"(?<!\!)(?<!\[)\[([ xX])\](?!\()",
        RegexOptions.Compiled);

    public static string ToggleCheckboxAt(string? markdownText, int targetIndex)
    {
        if (string.IsNullOrEmpty(markdownText) || targetIndex < 0)
        {
            return markdownText ?? string.Empty;
        }

        var codeSpans = FindCodeSpans(markdownText);
        var matches = CheckboxPatternRegex.Matches(markdownText)
            .Where(m => !IsInCode(codeSpans, m.Groups[1].Index))
            .ToList();
        if (targetIndex >= matches.Count)
        {
            return markdownText;
        }

        var match = matches[targetIndex];
        int charIndex = match.Groups[1].Index;
        char currentChar = markdownText[charIndex];
        char newChar = (currentChar == 'x' || currentChar == 'X') ? ' ' : 'x';

        var chars = markdownText.ToCharArray();
        chars[charIndex] = newChar;
        return new string(chars);
    }

    private static string NormalizeMarkdown(string markdownText)
    {
        string normalized = UnbracketedLinkWithSpacesRegex.Replace(markdownText, match =>
        {
            string inner = match.Groups["url"].Value.Trim();
            if (!inner.Contains(' ')) return match.Value;

            int quoteIndex = inner.IndexOfAny(new[] { '"', '\'' });
            if (quoteIndex > 0)
            {
                string pathPart = inner[..quoteIndex].Trim();
                string titlePart = inner[quoteIndex..].Trim();
                return $"{match.Groups["prefix"].Value}<{pathPart}> {titlePart}{match.Groups["suffix"].Value}";
            }
            else if (quoteIndex < 0)
            {
                return $"{match.Groups["prefix"].Value}<{inner}>{match.Groups["suffix"].Value}";
            }

            return match.Value;
        });

        // Normalize standalone line-starting [ ] or [x] to standard list - [ ] / - [x]
        var codeSpans = FindCodeSpans(normalized);
        normalized = StandaloneCheckboxRegex.Replace(normalized, m =>
            IsInCode(codeSpans, m.Groups[2].Index) ? m.Value : m.Result("$1- [$2] "));

        // Normalize any remaining inline checkboxes to special private-use tokens
        codeSpans = FindCodeSpans(normalized);
        return GeneralCheckboxRegex.Replace(normalized, m =>
            IsInCode(codeSpans, m.Groups[1].Index) ? m.Value :
            m.Groups[1].Value.Equals("x", StringComparison.OrdinalIgnoreCase) ? "\uE001" : "\uE000");
    }

    // 程式碼裡的 [ ] 不是待辦：正規化與勾選計數都略過，兩邊的索引才對得上
    private static List<SourceSpan> FindCodeSpans(string markdownText) =>
        Markdown.Parse(markdownText, Pipeline).Descendants()
            .Where(node => node is CodeBlock or CodeInline)
            .Select(node => node.Span)
            .ToList();

    private static bool IsInCode(List<SourceSpan> codeSpans, int index) =>
        codeSpans.Exists(span => index >= span.Start && index <= span.End);

    public static bool ContainsImages(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        return ImagePatternRegex.IsMatch(text);
    }

    public static bool ShouldExtendDisplayDuration(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (ContainsImages(text)) return true;
        return text.Trim().Length > 30;
    }

    public static void Render(
        FlowDocument document,
        string? markdownText,
        double baseFontSize = 13.0,
        TextAlignment alignment = TextAlignment.Center,
        double maxImageWidth = 260.0,
        double maxImageHeight = 200.0,
        Action? onImageLoaded = null,
        Action<int>? onCheckboxToggled = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        document.Blocks.Clear();
        document.PagePadding = new Thickness(0);
        document.FontSize = baseFontSize;
        document.TextAlignment = alignment;

        if (string.IsNullOrWhiteSpace(markdownText))
        {
            var emptyParagraph = CreateParagraph(baseFontSize, alignment, 0);
            document.Blocks.Add(emptyParagraph);
            return;
        }

        string normalizedMarkdown = NormalizeLineBreaks(markdownText, "\n");
        int checkboxCounter = 0;
        if (!HasAnyIndentedLineOutsideFences(normalizedMarkdown))
        {
            var paragraph = CreateParagraph(baseFontSize, alignment, 0);
            document.Blocks.Add(paragraph);
            RenderMarkdownIntoInlines(
                normalizedMarkdown,
                paragraph.Inlines,
                baseFontSize,
                maxImageWidth,
                maxImageHeight,
                onImageLoaded,
                ref checkboxCounter,
                onCheckboxToggled);
            return;
        }

        RenderIndentedLines(
            document,
            normalizedMarkdown,
            baseFontSize,
            alignment,
            maxImageWidth,
            maxImageHeight,
            onImageLoaded,
            ref checkboxCounter,
            onCheckboxToggled);
    }

    private static Paragraph CreateParagraph(double baseFontSize, TextAlignment alignment, int indentLevel, string? rawIndent = null)
    {
        double indentPx = GetIndentPixels(indentLevel, baseFontSize);
        var paragraph = new Paragraph
        {
            Margin = new Thickness(indentPx, 0, 0, 0),
            Padding = new Thickness(0),
            TextAlignment = alignment,
            FontSize = baseFontSize
        };
        if (!string.IsNullOrEmpty(rawIndent))
        {
            SetMarkdownPrefix(paragraph, rawIndent);
        }
        return paragraph;
    }

    private static void RenderMarkdownIntoInlines(
        string markdownText,
        InlineCollection targetInlines,
        double baseFontSize,
        double maxImageWidth,
        double maxImageHeight,
        Action? onImageLoaded,
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled)
    {
        string normalized = NormalizeMarkdown(markdownText);
        MarkdownDocument doc;
        try
        {
            doc = Markdown.Parse(normalized, Pipeline);
        }
        catch
        {
            targetInlines.Add(new Run(markdownText));
            return;
        }

        bool isFirstBlock = true;
        foreach (var block in doc)
        {
            if (!isFirstBlock)
            {
                targetInlines.Add(new LineBreak());
            }

            RenderBlock(block, targetInlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
            isFirstBlock = false;
        }
    }

    private static void RenderIndentedLines(
        FlowDocument document,
        string markdownText,
        double baseFontSize,
        TextAlignment alignment,
        double maxImageWidth,
        double maxImageHeight,
        Action? onImageLoaded,
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled)
    {
        string[] lines = NormalizeLineBreaks(markdownText, "\n").Split('\n');
        int i = 0;
        while (i < lines.Length)
        {
            string line = lines[i];
            int indentLevel = ParseLeadingIndent(line, out string rawIndent, out string content);

            if (string.IsNullOrWhiteSpace(content))
            {
                i++;
                continue;
            }

            if (TryMatchFenceOpen(content, out char fenceChar, out int fenceLen))
            {
                var fenceLines = new List<string> { content };
                i++;
                while (i < lines.Length)
                {
                    string nextLine = lines[i];
                    ParseLeadingIndent(nextLine, out _, out string nextContent);
                    if (IsFenceClose(nextContent, fenceChar, fenceLen))
                    {
                        fenceLines.Add(nextContent);
                        i++;
                        break;
                    }
                    fenceLines.Add(nextLine);
                    i++;
                }

                var codeParagraph = CreateParagraph(baseFontSize, alignment, indentLevel, rawIndent);
                document.Blocks.Add(codeParagraph);
                RenderMarkdownIntoInlines(
                    string.Join('\n', fenceLines),
                    codeParagraph.Inlines,
                    baseFontSize,
                    maxImageWidth,
                    maxImageHeight,
                    onImageLoaded,
                    ref checkboxCounter,
                    onCheckboxToggled);
                continue;
            }

            var lineParagraph = CreateParagraph(baseFontSize, alignment, indentLevel, rawIndent);
            document.Blocks.Add(lineParagraph);
            RenderMarkdownIntoInlines(
                content,
                lineParagraph.Inlines,
                baseFontSize,
                maxImageWidth,
                maxImageHeight,
                onImageLoaded,
                ref checkboxCounter,
                onCheckboxToggled);
            i++;
        }

        if (document.Blocks.Count == 0)
        {
            document.Blocks.Add(CreateParagraph(baseFontSize, alignment, 0));
        }
    }

    private static void RenderBlock(
        Markdig.Syntax.Block block,
        InlineCollection inlines,
        double baseFontSize,
        double maxImageWidth,
        double maxImageHeight,
        Action? onImageLoaded,
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled)
    {
        switch (block)
        {
            case HeadingBlock heading:
                double headingFactor = heading.Level switch
                {
                    1 => 1.35,
                    2 => 1.25,
                    3 => 1.15,
                    _ => 1.05
                };
                var headingSpan = new Span { FontWeight = FontWeights.Bold, FontSize = baseFontSize * headingFactor };
                SetMarkdownPrefix(headingSpan, new string('#', Math.Clamp(heading.Level, 1, 6)) + " ");
                if (heading.Inline != null)
                {
                    RenderInlines(heading.Inline, headingSpan.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
                }
                inlines.Add(headingSpan);
                break;

            case ParagraphBlock paragraph:
                if (paragraph.Inline != null)
                {
                    RenderInlines(paragraph.Inline, inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
                }
                break;

            case QuoteBlock quote:
                var quoteSpan = new Span
                {
                    FontStyle = FontStyles.Italic,
                    Foreground = new SolidColorBrush(Color.FromRgb(90, 90, 90))
                };
                var quotePrefix = new Run("▎ ");
                SetMarkdownReplacement(quotePrefix, "> ");
                quoteSpan.Inlines.Add(quotePrefix);
                bool firstChild = true;
                foreach (var child in quote)
                {
                    if (!firstChild) quoteSpan.Inlines.Add(new LineBreak());
                    RenderBlock(child, quoteSpan.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
                    firstChild = false;
                }
                inlines.Add(quoteSpan);
                break;

            case ListBlock list:
                int itemIndex = int.TryParse(list.OrderedStart, out int parsedStart) ? parsedStart : 1;
                bool isOrdered = list.IsOrdered;
                bool firstItem = true;
                foreach (var item in list)
                {
                    if (!firstItem) inlines.Add(new LineBreak());
                    firstItem = false;

                    bool isTaskChecked = false;
                    bool isTaskList = item is ListItemBlock li && TryGetTaskList(li, out isTaskChecked);

                    if (item is ListItemBlock listItem)
                    {
                        InlineCollection itemTarget = inlines;

                        if (!isTaskList)
                        {
                            string prefix = isOrdered ? $"{itemIndex++}. " : "• ";
                            var prefixRun = new Run(prefix) { FontWeight = FontWeights.Bold };
                            if (!isOrdered)
                            {
                                SetMarkdownReplacement(prefixRun, "- ");
                            }
                            itemTarget.Add(prefixRun);
                        }
                        else if (isOrdered)
                        {
                            string prefix = $"{itemIndex++}. ";
                            var prefixRun = new Run(prefix) { FontWeight = FontWeights.Bold };
                            itemTarget.Add(prefixRun);
                        }

                        RenderListItem(listItem, itemTarget, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, isTaskList, isTaskChecked, isOrdered, ref checkboxCounter, onCheckboxToggled);
                    }
                }
                break;

            case FencedCodeBlock codeBlock:
                RenderCodeBlock(codeBlock, inlines);
                break;

            case CodeBlock plainCodeBlock:
                RenderCodeBlock(plainCodeBlock, inlines);
                break;

            default:
                if (block is LeafBlock leaf && leaf.Inline != null)
                {
                    RenderInlines(leaf.Inline, inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
                }
                break;
        }
    }

    private static void RenderListItem(
        ListItemBlock listItem,
        InlineCollection inlines,
        double baseFontSize,
        double maxImageWidth,
        double maxImageHeight,
        Action? onImageLoaded,
        bool isTaskList,
        bool isTaskChecked,
        bool isOrdered,
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled)
    {
        bool firstSub = true;
        foreach (var subBlock in listItem)
        {
            if (!firstSub) inlines.Add(new LineBreak());
            firstSub = false;

            if (isTaskList && subBlock is ParagraphBlock para && para.Inline != null)
            {
                var firstInline = para.Inline.FirstChild;
                if (firstInline is TaskList taskList)
                {
                    int currentCheckboxIndex = checkboxCounter++;
                    var checkboxContainer = CreateCheckboxInline(taskList.Checked, baseFontSize, currentCheckboxIndex, onCheckboxToggled);
                    bool nextStartsWithSpace = firstInline.NextSibling is LiteralInline nextLit &&
                        nextLit.Content.ToString().StartsWith(' ');
                    string checkToken = taskList.Checked ? "[x]" : "[ ]";
                    string listLead = isOrdered ? string.Empty : "- ";
                    SetMarkdownReplacement(checkboxContainer, nextStartsWithSpace ? $"{listLead}{checkToken}" : $"{listLead}{checkToken} ");
                    inlines.Add(checkboxContainer);

                    Span taskSpan = new Span();
                    if (isTaskChecked)
                    {
                        taskSpan.TextDecorations = TextDecorations.Strikethrough;
                        taskSpan.Foreground = new SolidColorBrush(Color.FromRgb(140, 140, 140));
                    }

                    for (var sibling = firstInline.NextSibling; sibling != null; sibling = sibling.NextSibling)
                    {
                        RenderInline(sibling, taskSpan.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
                    }

                    inlines.Add(taskSpan);
                    continue;
                }
            }

            RenderBlock(subBlock, inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
        }
    }

    private static bool TryGetTaskList(ListItemBlock listItem, out bool isChecked)
    {
        isChecked = false;
        foreach (var sub in listItem)
        {
            if (sub is ParagraphBlock para && para.Inline != null)
            {
                foreach (var inline in para.Inline)
                {
                    if (inline is TaskList taskList)
                    {
                        isChecked = taskList.Checked;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private static void RenderCodeBlock(CodeBlock codeBlock, InlineCollection inlines)
    {
        var codeSpan = new Span
        {
            FontFamily = new FontFamily("Consolas, Cascadia Code, Courier New, monospace"),
            FontSize = 11.5,
            Background = new SolidColorBrush(Color.FromArgb(25, 0, 0, 0))
        };
        string info = (codeBlock as FencedCodeBlock)?.Info ?? string.Empty;
        SetMarkdownPrefix(codeSpan, $"```{info}\n");
        SetMarkdownSuffix(codeSpan, "\n```");

        var lines = codeBlock.Lines;
        int count = lines.Count;
        while (count > 0 && string.IsNullOrWhiteSpace(lines.Lines[count - 1].Slice.ToString()))
        {
            count--;
        }

        for (int i = 0; i < count; i++)
        {
            if (i > 0) codeSpan.Inlines.Add(new LineBreak());
            var line = lines.Lines[i];
            string lineText = line.Slice.ToString();
            var lineRun = new Run(lineText);
            codeSpan.Inlines.Add(lineRun);
        }

        inlines.Add(codeSpan);
    }

    private static void RenderInlines(
        ContainerInline container,
        InlineCollection targetInlines,
        double baseFontSize,
        double maxImageWidth,
        double maxImageHeight,
        Action? onImageLoaded,
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled)
    {
        foreach (var inline in container)
        {
            RenderInline(inline, targetInlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
        }
    }

    private static void RenderInline(
        Markdig.Syntax.Inlines.Inline inline,
        InlineCollection targetInlines,
        double baseFontSize,
        double maxImageWidth,
        double maxImageHeight,
        Action? onImageLoaded,
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled)
    {
        switch (inline)
        {
            case TaskList taskList:
                int currentTaskIdx = checkboxCounter++;
                var taskContainer = CreateCheckboxInline(taskList.Checked, baseFontSize, currentTaskIdx, onCheckboxToggled);
                SetMarkdownReplacement(taskContainer, taskList.Checked ? "[x]" : "[ ]");
                targetInlines.Add(taskContainer);
                break;

            case LiteralInline literal:
                string text = literal.Content.ToString();
                if (text.Contains('\uE000') || text.Contains('\uE001'))
                {
                    int lastPos = 0;
                    for (int i = 0; i < text.Length; i++)
                    {
                        char c = text[i];
                        if (c == '\uE000' || c == '\uE001')
                        {
                            if (i > lastPos)
                            {
                                var partRun = new Run(text.Substring(lastPos, i - lastPos));
                                targetInlines.Add(partRun);
                            }
                            int inlineCheckIdx = checkboxCounter++;
                            bool isInlineChecked = c == '\uE001';
                            var inlineCheckbox = CreateCheckboxInline(isInlineChecked, baseFontSize, inlineCheckIdx, onCheckboxToggled);
                            SetMarkdownReplacement(inlineCheckbox, isInlineChecked ? "[x]" : "[ ]");
                            targetInlines.Add(inlineCheckbox);
                            lastPos = i + 1;
                        }
                    }
                    if (lastPos < text.Length)
                    {
                        var tailRun = new Run(text.Substring(lastPos));
                        targetInlines.Add(tailRun);
                    }
                }
                else
                {
                    var litRun = new Run(text);
                    targetInlines.Add(litRun);
                }
                break;

            case LineBreakInline:
                targetInlines.Add(new LineBreak());
                break;

            case EmphasisInline emphasis:
                Span span = new Span();
                string delimiter = new string(emphasis.DelimiterChar, Math.Max(1, emphasis.DelimiterCount));
                SetMarkdownPrefix(span, delimiter);
                SetMarkdownSuffix(span, delimiter);
                if (emphasis.DelimiterChar == '~')
                {
                    span.TextDecorations = TextDecorations.Strikethrough;
                }
                else
                {
                    if (emphasis.DelimiterCount >= 2)
                    {
                        span.FontWeight = FontWeights.Bold;
                    }
                    if (emphasis.DelimiterCount % 2 != 0)
                    {
                        span.FontStyle = FontStyles.Italic;
                    }
                }
                RenderInlines(emphasis, span.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
                targetInlines.Add(span);
                break;

            case CodeInline code:
                var codeRun = new Run(code.Content)
                {
                    FontFamily = new FontFamily("Consolas, Cascadia Code, Courier New, monospace"),
                    Background = new SolidColorBrush(Color.FromArgb(30, 0, 0, 0))
                };
                string ticks = code.Content.Contains('`') ? "``" : "`";
                SetMarkdownPrefix(codeRun, ticks);
                SetMarkdownSuffix(codeRun, ticks);
                targetInlines.Add(codeRun);
                break;

            case LinkInline link when link.IsImage:
                string alt = link.FirstChild is LiteralInline lit ? lit.Content.ToString() : (link.Title ?? "");
                string url = link.Url ?? string.Empty;
                var imgControl = new DialogueImageControl(url, alt, maxImageWidth, maxImageHeight, onImageLoaded);
                if (onImageLoaded != null)
                {
                    imgControl.ImageLoaded += onImageLoaded;
                }
                var container = new InlineUIContainer(imgControl)
                {
                    BaselineAlignment = BaselineAlignment.Center
                };
                SetMarkdownReplacement(container, $"![{alt}]({url})");
                targetInlines.Add(container);
                break;

            case LinkInline link:
                var hyperlink = new Hyperlink
                {
                    Foreground = new SolidColorBrush(Color.FromRgb(25, 118, 210)),
                    TextDecorations = TextDecorations.Underline,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                SetMarkdownPrefix(hyperlink, "[");
                SetMarkdownSuffix(hyperlink, $"]({link.Url ?? string.Empty})");

                if (Uri.TryCreate(link.Url, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    hyperlink.NavigateUri = uri;
                    hyperlink.RequestNavigate += (sender, args) =>
                    {
                        try
                        {
                            if (args.Uri.Scheme == Uri.UriSchemeHttp || args.Uri.Scheme == Uri.UriSchemeHttps)
                            {
                                Process.Start(new ProcessStartInfo(args.Uri.AbsoluteUri) { UseShellExecute = true });
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"[MarkdownBubbleRenderer] Hyperlink open failed: {ex.Message}");
                        }
                        args.Handled = true;
                    };
                }

                RenderInlines(link, hyperlink.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
                targetInlines.Add(hyperlink);
                break;

            case ContainerInline nested:
                RenderInlines(nested, targetInlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled);
                break;

            default:
                // Fallback: literal string representation
                var fallbackRun = new Run(inline.ToString());
                targetInlines.Add(fallbackRun);
                break;
        }
    }

    private static InlineUIContainer CreateCheckboxInline(
        bool isChecked,
        double baseFontSize,
        int checkboxIndex,
        Action<int>? onCheckboxToggled)
    {
        double size = Math.Round(Math.Clamp(baseFontSize * 1.05, 13.0, 22.0));
        var border = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(3.5),
            BorderThickness = new Thickness(1.5),
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = onCheckboxToggled != null,
            Cursor = onCheckboxToggled != null ? System.Windows.Input.Cursors.Hand : System.Windows.Input.Cursors.Arrow,
            Focusable = false,
            Background = isChecked ? new SolidColorBrush(Color.FromRgb(46, 125, 50)) : Brushes.White,
            BorderBrush = isChecked ? new SolidColorBrush(Color.FromRgb(46, 125, 50)) : new SolidColorBrush(Color.FromRgb(150, 150, 150))
        };

        if (isChecked)
        {
            var checkmark = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 2,6 L 5,9 L 10,2"),
                Stroke = Brushes.White,
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(2),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            border.Child = checkmark;
        }

        if (onCheckboxToggled != null)
        {
            var defaultBorderBrush = border.BorderBrush;
            var defaultBackground = border.Background;
            var hoverBorderBrush = isChecked
                ? new SolidColorBrush(Color.FromRgb(30, 95, 35))
                : new SolidColorBrush(Color.FromRgb(70, 70, 70));
            var hoverBackground = isChecked
                ? new SolidColorBrush(Color.FromRgb(38, 110, 42))
                : new SolidColorBrush(Color.FromRgb(240, 240, 240));

            border.MouseEnter += (s, e) =>
            {
                border.BorderBrush = hoverBorderBrush;
                border.Background = hoverBackground;
            };
            border.MouseLeave += (s, e) =>
            {
                border.BorderBrush = defaultBorderBrush;
                border.Background = defaultBackground;
            };
            border.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                onCheckboxToggled(checkboxIndex);
            };
        }

        return new InlineUIContainer(border)
        {
            BaselineAlignment = BaselineAlignment.Center
        };
    }
}
