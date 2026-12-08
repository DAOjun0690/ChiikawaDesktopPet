// src/ChiikawaDesktopPet.Wpf/MarkdownBubbleRenderer.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace ChiikawaDesktopPet.Wpf;

public readonly record struct MarkdownSourceSpan(int Start, int End)
{
    public bool IsValid => Start >= 0 && End >= Start;
    public int Length => IsValid ? End - Start : 0;
}

public static class MarkdownBubbleRenderer
{
    public static readonly DependencyProperty InnerSourceSpanProperty =
        DependencyProperty.RegisterAttached(
            "InnerSourceSpan",
            typeof(MarkdownSourceSpan?),
            typeof(MarkdownBubbleRenderer),
            new PropertyMetadata(null));

    public static readonly DependencyProperty OuterSourceSpanProperty =
        DependencyProperty.RegisterAttached(
            "OuterSourceSpan",
            typeof(MarkdownSourceSpan?),
            typeof(MarkdownBubbleRenderer),
            new PropertyMetadata(null));

    public static MarkdownSourceSpan? GetInnerSourceSpan(DependencyObject element) =>
        (MarkdownSourceSpan?)element.GetValue(InnerSourceSpanProperty);

    public static void SetInnerSourceSpan(DependencyObject element, MarkdownSourceSpan? value) =>
        element.SetValue(InnerSourceSpanProperty, value);

    public static MarkdownSourceSpan? GetOuterSourceSpan(DependencyObject element) =>
        (MarkdownSourceSpan?)element.GetValue(OuterSourceSpanProperty);

    public static void SetOuterSourceSpan(DependencyObject element, MarkdownSourceSpan? value) =>
        element.SetValue(OuterSourceSpanProperty, value);

    private sealed class SourceMap
    {
        public string Original { get; }
        public string Normalized { get; }
        public int[] StartMap { get; }
        public int[] EndMap { get; }

        public SourceMap(string original, string normalized, int[] startMap, int[] endMap)
        {
            Original = original;
            Normalized = normalized;
            StartMap = startMap;
            EndMap = endMap;
        }

        public MarkdownSourceSpan? MapSpan(SourceSpan span)
        {
            if (span.IsEmpty || Normalized.Length == 0) return null;
            int s = Math.Clamp(span.Start, 0, Normalized.Length - 1);
            int e = Math.Clamp(span.End, s, Normalized.Length - 1);
            int origStart = StartMap[s];
            int origEnd = EndMap[e];
            if (origEnd < origStart) origEnd = origStart;
            return new MarkdownSourceSpan(origStart, origEnd);
        }

        public MarkdownSourceSpan? MapRange(int normStart, int normEndInclusive)
        {
            if (Normalized.Length == 0 || normStart > normEndInclusive) return null;
            int s = Math.Clamp(normStart, 0, Normalized.Length - 1);
            int e = Math.Clamp(normEndInclusive, s, Normalized.Length - 1);
            int origStart = StartMap[s];
            int origEnd = EndMap[e];
            if (origEnd < origStart) origEnd = origStart;
            return new MarkdownSourceSpan(origStart, origEnd);
        }
    }

    private sealed class MappedTextBuilder
    {
        private readonly StringBuilder _sb = new();
        private readonly List<int> _starts = [];
        private readonly List<int> _ends = [];

        public void AppendSlice(string text, int[] starts, int[] ends, int index, int length)
        {
            for (int i = 0; i < length; i++)
            {
                _sb.Append(text[index + i]);
                _starts.Add(starts[index + i]);
                _ends.Add(ends[index + i]);
            }
        }

        public void AppendSynthetic(string text, int origPos)
        {
            for (int i = 0; i < text.Length; i++)
            {
                _sb.Append(text[i]);
                _starts.Add(origPos);
                _ends.Add(origPos);
            }
        }

        public void AppendToken(char token, int origStart, int origEnd)
        {
            _sb.Append(token);
            _starts.Add(origStart);
            _ends.Add(origEnd);
        }

        public (string Text, int[] Starts, int[] Ends) Build() =>
            (_sb.ToString(), _starts.ToArray(), _ends.ToArray());
    }
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePreciseSourceLocation()
        .UseEmphasisExtras()
        .UseTaskLists()
        .Build();

    private static readonly Regex ImagePatternRegex = new(@"!\[.*?\]\(.*?\)", RegexOptions.Compiled);

    private static readonly Regex UnbracketedLinkWithSpacesRegex = new(
        @"(?<prefix>!?\[(?<alt>[^\]]*)\]\()(?<url>[^<>\r\n)]+)(?<suffix>\))",
        RegexOptions.Compiled);

    private static readonly Regex StandaloneCheckboxRegex = new(
        @"(?m)^([ \t]*)\[([ xX])\](?:\s+|$)",
        RegexOptions.Compiled);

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

        var matches = CheckboxPatternRegex.Matches(markdownText);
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

    public static string NormalizeMarkdown(string? markdownText)
    {
        if (string.IsNullOrWhiteSpace(markdownText)) return markdownText ?? string.Empty;
        return NormalizeMarkdownWithMap(markdownText).Normalized;
    }

    private static SourceMap NormalizeMarkdownWithMap(string markdownText)
    {
        int len = markdownText.Length;
        var starts = new int[len];
        var ends = new int[len];
        for (int i = 0; i < len; i++)
        {
            starts[i] = i;
            ends[i] = i + 1;
        }

        string current = markdownText;

        // Pass 1: UnbracketedLinkWithSpacesRegex
        {
            var b = new MappedTextBuilder();
            int last = 0;
            foreach (Match match in UnbracketedLinkWithSpacesRegex.Matches(current))
            {
                b.AppendSlice(current, starts, ends, last, match.Index - last);

                var prefixGroup = match.Groups["prefix"];
                var urlGroup = match.Groups["url"];
                var suffixGroup = match.Groups["suffix"];

                string rawUrl = urlGroup.Value;
                string inner = rawUrl.Trim();
                if (!inner.Contains(' '))
                {
                    b.AppendSlice(current, starts, ends, match.Index, match.Length);
                }
                else
                {
                    int leadingWs = rawUrl.Length - rawUrl.TrimStart().Length;
                    int innerStartInCurrent = urlGroup.Index + leadingWs;
                    int quoteIndex = inner.IndexOfAny(new[] { '"', '\'' });
                    if (quoteIndex > 0)
                    {
                        string pathPart = inner[..quoteIndex].Trim();
                        string titlePart = inner[quoteIndex..].Trim();
                        int pathStart = innerStartInCurrent + (inner[..quoteIndex].Length - inner[..quoteIndex].TrimStart().Length);
                        int titleStart = innerStartInCurrent + quoteIndex + (inner[quoteIndex..].Length - inner[quoteIndex..].TrimStart().Length);

                        b.AppendSlice(current, starts, ends, prefixGroup.Index, prefixGroup.Length);
                        b.AppendSynthetic("<", starts[pathStart]);
                        b.AppendSlice(current, starts, ends, pathStart, pathPart.Length);
                        b.AppendSynthetic("> ", ends[pathStart + pathPart.Length - 1]);
                        b.AppendSlice(current, starts, ends, titleStart, titlePart.Length);
                        b.AppendSlice(current, starts, ends, suffixGroup.Index, suffixGroup.Length);
                    }
                    else if (quoteIndex < 0)
                    {
                        b.AppendSlice(current, starts, ends, prefixGroup.Index, prefixGroup.Length);
                        b.AppendSynthetic("<", starts[innerStartInCurrent]);
                        b.AppendSlice(current, starts, ends, innerStartInCurrent, inner.Length);
                        b.AppendSynthetic(">", ends[innerStartInCurrent + inner.Length - 1]);
                        b.AppendSlice(current, starts, ends, suffixGroup.Index, suffixGroup.Length);
                    }
                    else
                    {
                        b.AppendSlice(current, starts, ends, match.Index, match.Length);
                    }
                }

                last = match.Index + match.Length;
            }
            b.AppendSlice(current, starts, ends, last, current.Length - last);
            (current, starts, ends) = b.Build();
        }

        // Pass 2: StandaloneCheckboxRegex -> "$1- [$2] "
        {
            var b = new MappedTextBuilder();
            int last = 0;
            foreach (Match match in StandaloneCheckboxRegex.Matches(current))
            {
                b.AppendSlice(current, starts, ends, last, match.Index - last);

                var indentGroup = match.Groups[1];
                var checkGroup = match.Groups[2];
                int openBracketIdx = checkGroup.Index - 1;
                int closeBracketIdx = checkGroup.Index + checkGroup.Length;

                b.AppendSlice(current, starts, ends, indentGroup.Index, indentGroup.Length);
                b.AppendSynthetic("- ", starts[openBracketIdx]);
                b.AppendSlice(current, starts, ends, openBracketIdx, 3); // "[ ]" or "[x]"
                if (closeBracketIdx + 1 < match.Index + match.Length)
                {
                    b.AppendSlice(current, starts, ends, closeBracketIdx + 1, 1);
                }
                else
                {
                    b.AppendSynthetic(" ", ends[closeBracketIdx]);
                }

                last = match.Index + match.Length;
            }
            b.AppendSlice(current, starts, ends, last, current.Length - last);
            (current, starts, ends) = b.Build();
        }

        // Pass 3: GeneralCheckboxRegex -> \uE000 / \uE001
        {
            var b = new MappedTextBuilder();
            int last = 0;
            foreach (Match match in GeneralCheckboxRegex.Matches(current))
            {
                b.AppendSlice(current, starts, ends, last, match.Index - last);
                char token = match.Groups[1].Value.Equals("x", StringComparison.OrdinalIgnoreCase) ? '\uE001' : '\uE000';
                b.AppendToken(token, starts[match.Index], ends[match.Index + match.Length - 1]);
                last = match.Index + match.Length;
            }
            b.AppendSlice(current, starts, ends, last, current.Length - last);
            (current, starts, ends) = b.Build();
        }

        return new SourceMap(markdownText, current, starts, ends);
    }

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
        TextBlock target,
        string? markdownText,
        double baseFontSize = 13.0,
        TextAlignment alignment = TextAlignment.Center,
        double maxImageWidth = 260.0,
        double maxImageHeight = 200.0,
        Action? onImageLoaded = null,
        Action<int>? onCheckboxToggled = null)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.Inlines.Clear();
        target.TextAlignment = alignment;
        target.FontSize = baseFontSize;

        if (string.IsNullOrWhiteSpace(markdownText))
        {
            return;
        }

        var sourceMap = NormalizeMarkdownWithMap(markdownText);
        MarkdownDocument doc;
        try
        {
            doc = Markdown.Parse(sourceMap.Normalized, Pipeline);
        }
        catch
        {
            // Fallback to plain text on unexpected parser error
            target.Inlines.Add(new Run(markdownText));
            return;
        }

        int checkboxCounter = 0;
        bool isFirstBlock = true;
        foreach (var block in doc)
        {
            if (!isFirstBlock)
            {
                target.Inlines.Add(new LineBreak());
            }

            RenderBlock(block, target.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks: false);
            isFirstBlock = false;
        }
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

        var paragraph = new Paragraph
        {
            Margin = new Thickness(0),
            Padding = new Thickness(0),
            TextAlignment = alignment,
            FontSize = baseFontSize
        };
        document.Blocks.Add(paragraph);

        if (string.IsNullOrWhiteSpace(markdownText))
        {
            return;
        }

        var sourceMap = NormalizeMarkdownWithMap(markdownText);
        MarkdownDocument doc;
        try
        {
            doc = Markdown.Parse(sourceMap.Normalized, Pipeline);
        }
        catch
        {
            var fallbackRun = new Run(markdownText);
            SetInnerSourceSpan(fallbackRun, new MarkdownSourceSpan(0, markdownText.Length));
            paragraph.Inlines.Add(fallbackRun);
            return;
        }

        int checkboxCounter = 0;
        bool isFirstBlock = true;
        foreach (var block in doc)
        {
            if (!isFirstBlock)
            {
                paragraph.Inlines.Add(new LineBreak());
            }

            RenderBlock(block, paragraph.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks: true);
            isFirstBlock = false;
        }
    }

    public static string ExtractMarkdownForSelection(
        FlowDocument document,
        TextPointer selStart,
        TextPointer selEnd,
        string? rawMarkdown)
    {
        if (document == null || selStart == null || selEnd == null || selStart.CompareTo(selEnd) >= 0)
        {
            return string.Empty;
        }

        if (string.IsNullOrEmpty(rawMarkdown))
        {
            return new TextRange(selStart, selEnd).Text;
        }

        var leaves = new List<(TextElement Element, bool IsFull, MarkdownSourceSpan? Slice)>();
        CollectLeafSelectionStates(document, selStart, selEnd, leaves);

        if (leaves.Count == 0)
        {
            return string.Empty;
        }

        bool anySelected = false;
        bool allFull = true;
        int minStart = int.MaxValue;
        int maxEnd = -1;

        foreach (var leaf in leaves)
        {
            if (leaf.Slice is { IsValid: true } slice)
            {
                anySelected = true;
                if (slice.Start < minStart) minStart = slice.Start;
                if (slice.End > maxEnd) maxEnd = slice.End;
                if (!leaf.IsFull) allFull = false;
            }
            else
            {
                allFull = false;
            }
        }

        if (!anySelected)
        {
            return new TextRange(selStart, selEnd).Text;
        }

        if (allFull)
        {
            return rawMarkdown;
        }

        // Expand to any enclosing wrapper element whose leaves are ALL fully selected
        ExpandFullySelectedWrappers(document, selStart, selEnd, ref minStart, ref maxEnd);

        if (minStart < 0 || maxEnd < minStart || minStart > rawMarkdown.Length)
        {
            return new TextRange(selStart, selEnd).Text;
        }

        int clampedStart = Math.Clamp(minStart, 0, rawMarkdown.Length);
        int clampedEnd = Math.Clamp(maxEnd, clampedStart, rawMarkdown.Length);
        return rawMarkdown.Substring(clampedStart, clampedEnd - clampedStart);
    }

    private static void CollectLeafSelectionStates(
        FlowDocument document,
        TextPointer selStart,
        TextPointer selEnd,
        List<(TextElement Element, bool IsFull, MarkdownSourceSpan? Slice)> leaves)
    {
        foreach (var block in document.Blocks)
        {
            if (block is Paragraph para)
            {
                CollectInlinesLeafStates(para.Inlines, selStart, selEnd, leaves);
            }
        }
    }

    private static void CollectInlinesLeafStates(
        InlineCollection inlines,
        TextPointer selStart,
        TextPointer selEnd,
        List<(TextElement Element, bool IsFull, MarkdownSourceSpan? Slice)> leaves)
    {
        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case Run run when !string.IsNullOrEmpty(run.Text):
                {
                    var slice = GetRunSelectedSourceSpan(run, selStart, selEnd, out bool isFull);
                    leaves.Add((run, isFull, slice));
                    break;
                }
                case InlineUIContainer uic:
                {
                    bool selected = selStart.CompareTo(uic.ElementEnd) < 0 && selEnd.CompareTo(uic.ElementStart) > 0;
                    var outer = GetOuterSourceSpan(uic);
                    leaves.Add((uic, selected, selected ? outer : null));
                    break;
                }
                case Span span:
                {
                    CollectInlinesLeafStates(span.Inlines, selStart, selEnd, leaves);
                    break;
                }
            }
        }
    }

    private static MarkdownSourceSpan? GetRunSelectedSourceSpan(
        Run run,
        TextPointer selStart,
        TextPointer selEnd,
        out bool isFull)
    {
        isFull = false;
        if (selEnd.CompareTo(run.ContentStart) <= 0 || selStart.CompareTo(run.ContentEnd) >= 0)
        {
            return null;
        }

        int runLen = run.Text.Length;
        int offsetStart = selStart.CompareTo(run.ContentStart) <= 0
            ? 0
            : Math.Clamp(new TextRange(run.ContentStart, selStart).Text.Length, 0, runLen);
        int offsetEnd = selEnd.CompareTo(run.ContentEnd) >= 0
            ? runLen
            : Math.Clamp(new TextRange(run.ContentStart, selEnd).Text.Length, 0, runLen);

        if (offsetEnd <= offsetStart)
        {
            return null;
        }

        isFull = offsetStart == 0 && offsetEnd == runLen;

        var outerSpan = GetOuterSourceSpan(run);
        var innerSpan = GetInnerSourceSpan(run);

        if (isFull && outerSpan is { IsValid: true })
        {
            return outerSpan;
        }

        if (innerSpan is { IsValid: true } inner)
        {
            if (isFull)
            {
                return inner;
            }

            if (inner.Length == runLen)
            {
                return new MarkdownSourceSpan(inner.Start + offsetStart, inner.Start + offsetEnd);
            }

            // Proportional fallback if decoded text length differs from raw length
            int mappedStart = inner.Start + Math.Min(offsetStart, inner.Length);
            int mappedEnd = inner.Start + Math.Min(offsetEnd, inner.Length);
            return new MarkdownSourceSpan(mappedStart, Math.Max(mappedStart, mappedEnd));
        }

        return outerSpan;
    }

    private static void ExpandFullySelectedWrappers(
        FlowDocument document,
        TextPointer selStart,
        TextPointer selEnd,
        ref int minStart,
        ref int maxEnd)
    {
        foreach (var block in document.Blocks)
        {
            if (block is Paragraph para)
            {
                ExpandInlinesWrappers(para.Inlines, selStart, selEnd, ref minStart, ref maxEnd);
            }
        }
    }

    private static (bool HasLeaves, bool AllFull) ExpandInlinesWrappers(
        InlineCollection inlines,
        TextPointer selStart,
        TextPointer selEnd,
        ref int minStart,
        ref int maxEnd)
    {
        bool hasAny = false;
        bool allFull = true;

        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case Run run when !string.IsNullOrEmpty(run.Text):
                {
                    hasAny = true;
                    GetRunSelectedSourceSpan(run, selStart, selEnd, out bool isFull);
                    if (!isFull) allFull = false;
                    break;
                }
                case InlineUIContainer uic:
                {
                    hasAny = true;
                    bool selected = selStart.CompareTo(uic.ElementEnd) < 0 && selEnd.CompareTo(uic.ElementStart) > 0;
                    if (!selected) allFull = false;
                    break;
                }
                case Span span:
                {
                    var childState = ExpandInlinesWrappers(span.Inlines, selStart, selEnd, ref minStart, ref maxEnd);
                    if (childState.HasLeaves)
                    {
                        hasAny = true;
                        if (childState.AllFull)
                        {
                            if (GetOuterSourceSpan(span) is { IsValid: true } outer)
                            {
                                if (outer.Start < minStart) minStart = outer.Start;
                                if (outer.End > maxEnd) maxEnd = outer.End;
                            }
                        }
                        else
                        {
                            allFull = false;
                        }
                    }
                    break;
                }
            }
        }

        return (hasAny, hasAny && allFull);
    }

    private static void RenderBlock(
        Markdig.Syntax.Block block,
        InlineCollection inlines,
        double baseFontSize,
        double maxImageWidth,
        double maxImageHeight,
        Action? onImageLoaded,
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled,
        SourceMap sourceMap,
        bool selectableCodeBlocks)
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
                SetOuterSourceSpan(headingSpan, sourceMap.MapSpan(heading.Span));
                if (heading.Inline != null)
                {
                    RenderInlines(heading.Inline, headingSpan.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
                }
                inlines.Add(headingSpan);
                break;

            case ParagraphBlock paragraph:
                if (paragraph.Inline != null)
                {
                    RenderInlines(paragraph.Inline, inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
                }
                break;

            case QuoteBlock quote:
                var quoteSpan = new Span
                {
                    FontStyle = FontStyles.Italic,
                    Foreground = new SolidColorBrush(Color.FromRgb(90, 90, 90))
                };
                SetOuterSourceSpan(quoteSpan, sourceMap.MapSpan(quote.Span));
                var quotePrefix = new Run("▎ ");
                var quoteOuter = sourceMap.MapSpan(quote.Span);
                if (quoteOuter is { IsValid: true } qo)
                {
                    SetOuterSourceSpan(quotePrefix, new MarkdownSourceSpan(qo.Start, Math.Min(qo.Start + 2, qo.End)));
                }
                quoteSpan.Inlines.Add(quotePrefix);
                bool firstChild = true;
                foreach (var child in quote)
                {
                    if (!firstChild) quoteSpan.Inlines.Add(new LineBreak());
                    RenderBlock(child, quoteSpan.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
                    firstChild = false;
                }
                inlines.Add(quoteSpan);
                break;

            case ListBlock list:
                int itemIndex = 1;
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
                        Span? itemSpan = null;
                        if (selectableCodeBlocks)
                        {
                            itemSpan = new Span();
                            SetOuterSourceSpan(itemSpan, sourceMap.MapSpan(listItem.Span));
                            itemTarget = itemSpan.Inlines;
                        }

                        if (!isTaskList)
                        {
                            string prefix = isOrdered ? $"{itemIndex++}. " : "• ";
                            var prefixRun = new Run(prefix) { FontWeight = FontWeights.Bold };
                            var itemOuter = sourceMap.MapSpan(listItem.Span);
                            if (itemOuter is { IsValid: true } io)
                            {
                                SetOuterSourceSpan(prefixRun, new MarkdownSourceSpan(io.Start, Math.Min(io.Start + prefix.Length, io.End)));
                            }
                            itemTarget.Add(prefixRun);
                        }
                        else if (isOrdered)
                        {
                            string prefix = $"{itemIndex++}. ";
                            var prefixRun = new Run(prefix) { FontWeight = FontWeights.Bold };
                            var itemOuter = sourceMap.MapSpan(listItem.Span);
                            if (itemOuter is { IsValid: true } io)
                            {
                                SetOuterSourceSpan(prefixRun, new MarkdownSourceSpan(io.Start, Math.Min(io.Start + prefix.Length, io.End)));
                            }
                            itemTarget.Add(prefixRun);
                        }

                        RenderListItem(listItem, itemTarget, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, isTaskList, isTaskChecked, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);

                        if (itemSpan != null)
                        {
                            inlines.Add(itemSpan);
                        }
                    }
                }
                break;

            case FencedCodeBlock codeBlock:
                RenderCodeBlock(codeBlock, inlines, sourceMap, selectableCodeBlocks);
                break;

            case CodeBlock plainCodeBlock:
                RenderCodeBlock(plainCodeBlock, inlines, sourceMap, selectableCodeBlocks);
                break;

            default:
                if (block is LeafBlock leaf && leaf.Inline != null)
                {
                    RenderInlines(leaf.Inline, inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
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
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled,
        SourceMap sourceMap,
        bool selectableCodeBlocks)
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
                    SetOuterSourceSpan(checkboxContainer, sourceMap.MapSpan(taskList.Span));
                    inlines.Add(checkboxContainer);

                    Span taskSpan = new Span();
                    if (isTaskChecked)
                    {
                        taskSpan.TextDecorations = TextDecorations.Strikethrough;
                        taskSpan.Foreground = new SolidColorBrush(Color.FromRgb(140, 140, 140));
                    }

                    for (var sibling = firstInline.NextSibling; sibling != null; sibling = sibling.NextSibling)
                    {
                        RenderInline(sibling, taskSpan.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
                    }

                    inlines.Add(taskSpan);
                    continue;
                }
            }

            RenderBlock(subBlock, inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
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

    private static void RenderCodeBlock(CodeBlock codeBlock, InlineCollection inlines, SourceMap sourceMap, bool selectableCodeBlocks)
    {
        string codeText = codeBlock.Lines.ToString().TrimEnd();
        if (selectableCodeBlocks)
        {
            var codeSpan = new Span
            {
                FontFamily = new FontFamily("Consolas, Cascadia Code, Courier New, monospace"),
                FontSize = 11.5,
                Background = new SolidColorBrush(Color.FromArgb(25, 0, 0, 0))
            };
            SetOuterSourceSpan(codeSpan, sourceMap.MapSpan(codeBlock.Span));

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
                if (line.Slice.Length > 0)
                {
                    SetInnerSourceSpan(lineRun, sourceMap.MapRange(line.Slice.Start, line.Slice.End));
                }
                codeSpan.Inlines.Add(lineRun);
            }

            inlines.Add(codeSpan);
            return;
        }

        var border = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(25, 0, 0, 0)),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 4, 6, 4),
            Margin = new Thickness(0, 2, 0, 2),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var tb = new TextBlock
        {
            Text = codeText,
            FontFamily = new FontFamily("Consolas, Cascadia Code, Courier New, monospace"),
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap
        };
        border.Child = tb;
        var uic = new InlineUIContainer(border);
        SetOuterSourceSpan(uic, sourceMap.MapSpan(codeBlock.Span));
        inlines.Add(uic);
    }

    private static void RenderInlines(
        ContainerInline container,
        InlineCollection targetInlines,
        double baseFontSize,
        double maxImageWidth,
        double maxImageHeight,
        Action? onImageLoaded,
        ref int checkboxCounter,
        Action<int>? onCheckboxToggled,
        SourceMap sourceMap,
        bool selectableCodeBlocks)
    {
        foreach (var inline in container)
        {
            RenderInline(inline, targetInlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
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
        Action<int>? onCheckboxToggled,
        SourceMap sourceMap,
        bool selectableCodeBlocks)
    {
        switch (inline)
        {
            case TaskList taskList:
                int currentTaskIdx = checkboxCounter++;
                var taskContainer = CreateCheckboxInline(taskList.Checked, baseFontSize, currentTaskIdx, onCheckboxToggled);
                SetOuterSourceSpan(taskContainer, sourceMap.MapSpan(taskList.Span));
                targetInlines.Add(taskContainer);
                break;

            case LiteralInline literal:
                string text = literal.Content.ToString();
                int litStart = literal.Span.Start;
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
                                SetInnerSourceSpan(partRun, sourceMap.MapRange(litStart + lastPos, litStart + i - 1));
                                targetInlines.Add(partRun);
                            }
                            int inlineCheckIdx = checkboxCounter++;
                            var inlineCheckbox = CreateCheckboxInline(c == '\uE001', baseFontSize, inlineCheckIdx, onCheckboxToggled);
                            SetOuterSourceSpan(inlineCheckbox, sourceMap.MapRange(litStart + i, litStart + i));
                            targetInlines.Add(inlineCheckbox);
                            lastPos = i + 1;
                        }
                    }
                    if (lastPos < text.Length)
                    {
                        var tailRun = new Run(text.Substring(lastPos));
                        SetInnerSourceSpan(tailRun, sourceMap.MapRange(litStart + lastPos, litStart + text.Length - 1));
                        targetInlines.Add(tailRun);
                    }
                }
                else
                {
                    var litRun = new Run(text);
                    SetInnerSourceSpan(litRun, sourceMap.MapSpan(literal.Span));
                    targetInlines.Add(litRun);
                }
                break;

            case LineBreakInline:
                targetInlines.Add(new LineBreak());
                break;

            case EmphasisInline emphasis:
                Span span = new Span();
                SetOuterSourceSpan(span, sourceMap.MapSpan(emphasis.Span));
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
                RenderInlines(emphasis, span.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
                targetInlines.Add(span);
                break;

            case CodeInline code:
                var codeRun = new Run(code.Content)
                {
                    FontFamily = new FontFamily("Consolas, Cascadia Code, Courier New, monospace"),
                    Background = new SolidColorBrush(Color.FromArgb(30, 0, 0, 0))
                };
                SetOuterSourceSpan(codeRun, sourceMap.MapSpan(code.Span));
                int codeInnerStart = code.Span.Start + code.DelimiterCount;
                int codeInnerEnd = code.Span.End - code.DelimiterCount;
                if (codeInnerStart <= codeInnerEnd && codeInnerEnd < sourceMap.Normalized.Length)
                {
                    int contentIdx = sourceMap.Normalized.IndexOf(code.Content, codeInnerStart, codeInnerEnd - codeInnerStart + 1, StringComparison.Ordinal);
                    if (contentIdx >= 0 && code.Content.Length > 0)
                    {
                        SetInnerSourceSpan(codeRun, sourceMap.MapRange(contentIdx, contentIdx + code.Content.Length - 1));
                    }
                    else
                    {
                        SetInnerSourceSpan(codeRun, sourceMap.MapRange(codeInnerStart, codeInnerEnd));
                    }
                }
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
                SetOuterSourceSpan(container, sourceMap.MapSpan(link.Span));
                targetInlines.Add(container);
                break;

            case LinkInline link:
                var hyperlink = new Hyperlink
                {
                    Foreground = new SolidColorBrush(Color.FromRgb(25, 118, 210)),
                    TextDecorations = TextDecorations.Underline,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                SetOuterSourceSpan(hyperlink, sourceMap.MapSpan(link.Span));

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

                RenderInlines(link, hyperlink.Inlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
                targetInlines.Add(hyperlink);
                break;

            case ContainerInline nested:
                RenderInlines(nested, targetInlines, baseFontSize, maxImageWidth, maxImageHeight, onImageLoaded, ref checkboxCounter, onCheckboxToggled, sourceMap, selectableCodeBlocks);
                break;

            default:
                // Fallback: literal string representation
                var fallbackRun = new Run(inline.ToString());
                SetInnerSourceSpan(fallbackRun, sourceMap.MapSpan(inline.Span));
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
