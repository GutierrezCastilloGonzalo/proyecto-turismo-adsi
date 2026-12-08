using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace RichContent;

public sealed record RichInlineSpan(string Text, bool Bold = false, bool Italic = false);

public abstract record RichBlock;

public sealed record RichParagraphBlock(IReadOnlyList<RichInlineSpan> Spans) : RichBlock;

public sealed record RichListItem(IReadOnlyList<RichBlock> Blocks);

public sealed record RichListBlock(bool Ordered, IReadOnlyList<RichListItem> Items) : RichBlock;

/// <summary>
/// Parses sanitized RichContent HTML (<c>p</c>, <c>br</c>, <c>strong</c>, <c>em</c>, <c>ul</c>,
/// <c>ol</c>, <c>li</c>) or legacy plain text into structured blocks while preserving inline formatting.
/// </summary>
public static partial class RichContentParser
{
    public static IReadOnlyList<RichBlock> Parse(string? htmlOrText)
    {
        if (string.IsNullOrWhiteSpace(htmlOrText))
            return [];

        if (!ContainsHtmlTag(htmlOrText))
            return ParsePlainText(htmlOrText);

        var parser = new HtmlBlockBuilder();
        parser.Parse(htmlOrText);
        return parser.Build();
    }

    public static string ToPlainText(IReadOnlyList<RichInlineSpan> spans)
    {
        if (spans.Count == 0)
            return string.Empty;

        var sb = new StringBuilder();
        foreach (var span in spans)
            sb.Append(span.Text);
        return sb.ToString();
    }

    public static string ToPlainText(IReadOnlyList<RichBlock> blocks)
    {
        if (blocks.Count == 0)
            return string.Empty;

        var lines = new List<string>();
        AppendPlainLines(blocks, lines, numberedPrefix: null);
        return string.Join('\n', lines);
    }

    public static string ToCleanText(string? htmlOrText) => ToPlainText(Parse(htmlOrText));

    public static IReadOnlyList<RichInlineSpan> SliceSpans(
        IReadOnlyList<RichInlineSpan> spans,
        int startIndex
    )
    {
        if (startIndex <= 0)
            return TrimBoundaryWhitespace(spans);

        var result = new List<RichInlineSpan>();
        var cursor = 0;

        foreach (var span in spans)
        {
            var len = span.Text.Length;
            if (cursor + len <= startIndex)
            {
                cursor += len;
                continue;
            }

            if (cursor < startIndex)
            {
                var slice = span.Text[(startIndex - cursor)..];
                if (!string.IsNullOrEmpty(slice))
                    result.Add(span with { Text = slice });
            }
            else
            {
                result.Add(span);
            }

            cursor += len;
        }

        return TrimBoundaryWhitespace(result);
    }

    private static IReadOnlyList<RichBlock> ParsePlainText(string input)
    {
        var lines = input.Split(["\r\n", "\n", "\r"], StringSplitOptions.None);
        var blocks = new List<RichBlock>();

        foreach (var rawLine in lines)
        {
            var line = CollapseSpaces(WebUtility.HtmlDecode(rawLine).Replace('\u00a0', ' ')).Trim();
            if (!string.IsNullOrEmpty(line))
                blocks.Add(new RichParagraphBlock([new RichInlineSpan(line)]));
        }

        return blocks;
    }

    private static void AppendPlainLines(
        IReadOnlyList<RichBlock> blocks,
        List<string> lines,
        string? numberedPrefix
    )
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case RichParagraphBlock p:
                    var text = ToPlainText(p.Spans).Trim();
                    if (!string.IsNullOrEmpty(text))
                        lines.Add(numberedPrefix is not null ? $"{numberedPrefix}{text}" : text);
                    break;

                case RichListBlock list:
                    for (var i = 0; i < list.Items.Count; i++)
                    {
                        var marker = list.Ordered ? $"{i + 1}. " : "• ";
                        var itemLines = new List<string>();
                        AppendPlainLines(list.Items[i].Blocks, itemLines, numberedPrefix: null);
                        if (itemLines.Count > 0)
                        {
                            lines.Add($"{marker}{itemLines[0]}");
                            for (var j = 1; j < itemLines.Count; j++)
                                lines.Add(itemLines[j]);
                        }
                    }
                    break;
            }
        }
    }

    private static bool ContainsHtmlTag(string value) =>
        value.Contains('<') && RecognizedHtmlTagRegex().IsMatch(value);

    private static string CollapseSpaces(string text) => WhitespaceRunRegex().Replace(text, " ");

    private static IReadOnlyList<RichInlineSpan> TrimBoundaryWhitespace(
        IReadOnlyList<RichInlineSpan> spans
    )
    {
        if (spans.Count == 0)
            return [];

        var merged = new List<RichInlineSpan>(spans.Count);
        foreach (var span in spans)
        {
            if (string.IsNullOrEmpty(span.Text))
                continue;

            if (
                merged.Count > 0
                && merged[^1].Bold == span.Bold
                && merged[^1].Italic == span.Italic
            )
            {
                merged[^1] = merged[^1] with { Text = merged[^1].Text + span.Text };
            }
            else
            {
                merged.Add(span);
            }
        }

        while (merged.Count > 0)
        {
            var trimmed = merged[0].Text.TrimStart();
            if (trimmed.Length == 0)
                merged.RemoveAt(0);
            else
            {
                merged[0] = merged[0] with { Text = trimmed };
                break;
            }
        }

        while (merged.Count > 0)
        {
            var trimmed = merged[^1].Text.TrimEnd();
            if (trimmed.Length == 0)
                merged.RemoveAt(merged.Count - 1);
            else
            {
                merged[^1] = merged[^1] with { Text = trimmed };
                break;
            }
        }

        return merged;
    }

    private sealed class HtmlBlockBuilder
    {
        private readonly List<RichBlock> _rootBlocks = [];
        private readonly Stack<object> _containers = new();
        private readonly List<RichInlineSpan> _currentSpans = [];
        private int _boldDepth;
        private int _italicDepth;

        private sealed class ListContainer(bool ordered)
        {
            public bool Ordered { get; } = ordered;
            public List<RichListItem> Items { get; } = [];
        }

        private sealed class ListItemContainer
        {
            public List<RichBlock> Blocks { get; } = [];
        }

        public void Parse(string html)
        {
            var pos = 0;
            foreach (Match match in HtmlTagTokenRegex().Matches(html))
            {
                if (match.Index > pos)
                    AppendText(html[pos..match.Index]);

                HandleTag(
                    match.Groups[1].Value,
                    match.Value.StartsWith("</", StringComparison.Ordinal)
                );
                pos = match.Index + match.Length;
            }

            if (pos < html.Length)
                AppendText(html[pos..]);

            FlushParagraph();
            while (_containers.Count > 0)
            {
                if (_containers.Peek() is ListItemContainer)
                    CloseListItem();
                else
                    CloseList();
            }
        }

        public IReadOnlyList<RichBlock> Build() => _rootBlocks;

        private void HandleTag(string rawTagName, bool isClosing)
        {
            var tag = rawTagName.ToLowerInvariant();
            switch (tag)
            {
                case "p":
                case "div":
                    FlushParagraph();
                    break;

                case "h1":
                case "h2":
                case "h3":
                case "h4":
                case "h5":
                case "h6":
                    FlushParagraph();
                    if (!isClosing)
                        _boldDepth++;
                    else if (_boldDepth > 0)
                        _boldDepth--;
                    break;

                case "br":
                    FlushParagraph();
                    break;

                case "strong":
                case "b":
                    if (!isClosing)
                        _boldDepth++;
                    else if (_boldDepth > 0)
                        _boldDepth--;
                    break;

                case "em":
                case "i":
                    if (!isClosing)
                        _italicDepth++;
                    else if (_italicDepth > 0)
                        _italicDepth--;
                    break;

                case "ul":
                case "ol":
                    if (!isClosing)
                    {
                        FlushParagraph();
                        _containers.Push(new ListContainer(tag == "ol"));
                    }
                    else
                    {
                        FlushParagraph();
                        if (_containers.Count > 0 && _containers.Peek() is ListItemContainer)
                            CloseListItem();
                        if (_containers.Count > 0 && _containers.Peek() is ListContainer)
                            CloseList();
                    }
                    break;

                case "li":
                    if (!isClosing)
                    {
                        FlushParagraph();
                        if (_containers.Count > 0 && _containers.Peek() is ListItemContainer)
                            CloseListItem();
                        if (_containers.Count == 0 || _containers.Peek() is not ListContainer)
                            _containers.Push(new ListContainer(ordered: false));
                        _containers.Push(new ListItemContainer());
                    }
                    else
                    {
                        FlushParagraph();
                        if (_containers.Count > 0 && _containers.Peek() is ListItemContainer)
                            CloseListItem();
                    }
                    break;
            }
        }

        private void AppendText(string rawText)
        {
            var decoded = WebUtility.HtmlDecode(rawText).Replace('\u00a0', ' ');
            var normalized = CollapseSpaces(decoded);

            if (string.IsNullOrEmpty(normalized))
                return;

            // Ignore formatting whitespace between <ul>/<ol> and <li> tags.
            if (
                string.IsNullOrWhiteSpace(normalized)
                && _containers.Count > 0
                && _containers.Peek() is ListContainer
            )
            {
                return;
            }

            if (_currentSpans.Count == 0)
            {
                normalized = normalized.TrimStart();
                if (normalized.Length == 0)
                    return;
            }

            _currentSpans.Add(new RichInlineSpan(normalized, _boldDepth > 0, _italicDepth > 0));
        }

        private void FlushParagraph()
        {
            if (_currentSpans.Count == 0)
                return;

            var spans = TrimBoundaryWhitespace(_currentSpans);
            _currentSpans.Clear();

            if (spans.Count == 0)
                return;

            var block = new RichParagraphBlock(spans);
            if (_containers.Count > 0 && _containers.Peek() is ListItemContainer item)
                item.Blocks.Add(block);
            else if (_containers.Count > 0 && _containers.Peek() is ListContainer orphanList)
                orphanList.Items.Add(new RichListItem([block]));
            else
                _rootBlocks.Add(block);
        }

        private void CloseListItem()
        {
            if (_containers.Pop() is not ListItemContainer item)
                return;

            if (item.Blocks.Count == 0)
                return;

            var richItem = new RichListItem(item.Blocks);
            if (_containers.Count > 0 && _containers.Peek() is ListContainer list)
                list.Items.Add(richItem);
            else
                _rootBlocks.AddRange(item.Blocks);
        }

        private void CloseList()
        {
            if (_containers.Pop() is not ListContainer list || list.Items.Count == 0)
                return;

            var listBlock = new RichListBlock(list.Ordered, list.Items);
            if (_containers.Count > 0 && _containers.Peek() is ListItemContainer parentItem)
                parentItem.Blocks.Add(listBlock);
            else
                _rootBlocks.Add(listBlock);
        }
    }

    [GeneratedRegex(
        "</?(p|br|strong|b|em|i|ul|ol|li|div|h[1-6])(?:\\s+[^<>]*)?/?>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex RecognizedHtmlTagRegex();

    [GeneratedRegex(
        "</?([a-zA-Z][a-zA-Z0-9]*)(?:\\s+[^<>]*)?/?>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex HtmlTagTokenRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRunRegex();
}
