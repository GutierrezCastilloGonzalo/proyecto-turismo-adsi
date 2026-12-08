using System.Text.RegularExpressions;

namespace RichContent;

public sealed record ItineraryActivitySection(string Title, IReadOnlyList<RichBlock> Content);

/// <summary>
/// Converts itinerary day descriptions (HTML or legacy plain text) into a single
/// itinerary section for PDF rendering while preserving all HTML formatting, paragraphs,
/// and lists as editable body content.
/// </summary>
public static partial class ItineraryActivityParser
{
    public static IReadOnlyList<ItineraryActivitySection> Parse(
        string? description,
        bool isEn,
        string? emptyMessage = null
    )
    {
        var sectionTitle = isEn ? "Itinerary" : "Itinerario";
        var rawBlocks = RichContentParser.Parse(description);
        if (rawBlocks.Count == 0)
        {
            var fallbackText =
                emptyMessage
                ?? (
                    isEn
                        ? "Free time or activities coordinated with your tour guide."
                        : "Tiempo libre o actividades coordinadas con su guía."
                );

            return
            [
                new ItineraryActivitySection(
                    sectionTitle,
                    [new RichParagraphBlock([new RichInlineSpan(fallbackText)])]
                ),
            ];
        }

        var normalizedBlocks = NormalizePlainBullets(rawBlocks);
        return
        [
            new ItineraryActivitySection(sectionTitle, EmphasizeTimePrefixes(normalizedBlocks)),
        ];
    }

    private static IReadOnlyList<RichBlock> NormalizePlainBullets(IReadOnlyList<RichBlock> blocks)
    {
        var result = new List<RichBlock>(blocks.Count);
        var pendingBullets = new List<RichListItem>();

        void FlushBullets()
        {
            if (pendingBullets.Count == 0)
                return;

            result.Add(new RichListBlock(Ordered: false, [.. pendingBullets]));
            pendingBullets.Clear();
        }

        foreach (var block in blocks)
        {
            if (
                block is RichParagraphBlock p
                && TryGetLeadingBulletOffset(RichContentParser.ToPlainText(p.Spans), out var offset)
            )
            {
                var sliced = RichContentParser.SliceSpans(p.Spans, offset);
                if (sliced.Count > 0)
                    pendingBullets.Add(new RichListItem([new RichParagraphBlock(sliced)]));
                continue;
            }

            FlushBullets();
            result.Add(block);
        }

        FlushBullets();
        return result;
    }

    private static bool TryGetLeadingBulletOffset(string text, out int contentOffset)
    {
        contentOffset = 0;
        if (string.IsNullOrEmpty(text))
            return false;

        var idx = 0;
        while (idx < text.Length && char.IsWhiteSpace(text[idx]))
            idx++;

        if (idx >= text.Length)
            return false;

        if (text[idx] == '•')
        {
            idx++;
            while (idx < text.Length && char.IsWhiteSpace(text[idx]))
                idx++;
            contentOffset = idx;
            return idx < text.Length;
        }

        if (
            (text[idx] == '-' || text[idx] == '*')
            && idx + 1 < text.Length
            && char.IsWhiteSpace(text[idx + 1])
        )
        {
            idx += 2;
            while (idx < text.Length && char.IsWhiteSpace(text[idx]))
                idx++;
            contentOffset = idx;
            return idx < text.Length;
        }

        return false;
    }

    private static IReadOnlyList<RichBlock> EmphasizeTimePrefixes(IReadOnlyList<RichBlock> blocks)
    {
        if (blocks.Count == 0)
            return blocks;

        var result = new List<RichBlock>(blocks.Count);
        foreach (var block in blocks)
        {
            switch (block)
            {
                case RichParagraphBlock paragraph:
                    result.Add(EmphasizeParagraphTimePrefix(paragraph));
                    break;

                case RichListBlock list:
                    var items = list
                        .Items.Select(item => new RichListItem(EmphasizeTimePrefixes(item.Blocks)))
                        .ToList();
                    result.Add(new RichListBlock(list.Ordered, items));
                    break;

                default:
                    result.Add(block);
                    break;
            }
        }

        return result;
    }

    private static RichParagraphBlock EmphasizeParagraphTimePrefix(RichParagraphBlock paragraph)
    {
        var plain = RichContentParser.ToPlainText(paragraph.Spans);
        var match = TimePatternRegex().Match(plain);
        if (!match.Success)
            return paragraph;

        var boldEnd = match.Groups[1].Index + match.Groups[1].Length;
        if (boldEnd <= 0)
            return paragraph;

        var updated = new List<RichInlineSpan>(paragraph.Spans.Count + 1);
        var cursor = 0;

        foreach (var span in paragraph.Spans)
        {
            var spanEnd = cursor + span.Text.Length;
            if (spanEnd <= boldEnd)
            {
                updated.Add(span with { Bold = true });
            }
            else if (cursor < boldEnd)
            {
                var splitAt = boldEnd - cursor;
                updated.Add(span with { Text = span.Text[..splitAt], Bold = true });
                updated.Add(span with { Text = span.Text[splitAt..] });
            }
            else
            {
                updated.Add(span);
            }

            cursor = spanEnd;
        }

        return new RichParagraphBlock(updated);
    }

    [GeneratedRegex(
        @"^(\d{1,2}:\d{2}(?:\s*(?:[AaPp]\.?[Mm]\.?|hrs|horas|h))?(?:\s*(?:-|–|—|a|al|to)\s*\d{1,2}:\d{2}(?:\s*(?:[AaPp]\.?[Mm]\.?|hrs|horas|h))?)?)(?:(?:\s*[:\-–—]\s*|\s+)(.*)|$)$",
        RegexOptions.Compiled
    )]
    private static partial Regex TimePatternRegex();
}
