using System.Net;
using System.Text.RegularExpressions;

namespace RichContent;

public sealed record RichContentOptions(
    int MaxVisibleCharacters = 2000,
    int MaxStoredCharacters = 10000
);

public sealed record SanitizedRichContent(string Html, string PlainText);

public static partial class RichContentSanitizer
{
    private static readonly HashSet<string> AllowedTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "p",
        "br",
        "strong",
        "em",
        "ul",
        "ol",
        "li",
    };

    public static SanitizedRichContent Sanitize(string? value, RichContentOptions? options = null)
    {
        options ??= new RichContentOptions();
        if (string.IsNullOrWhiteSpace(value))
            return new("", "");

        var input = value.Trim();
        var html = input.Contains('<') ? SanitizeHtml(input) : PlainTextToHtml(input);
        html = NormalizeWhitespace(html);
        var plainText = VisibleText(html);

        if (html.Length > options.MaxStoredCharacters)
            throw new RichContentValidationException(
                $"El contenido supera {options.MaxStoredCharacters} caracteres almacenados."
            );
        if (plainText.Length > options.MaxVisibleCharacters)
            throw new RichContentValidationException(
                $"El contenido supera {options.MaxVisibleCharacters} caracteres visibles."
            );
        if (string.IsNullOrWhiteSpace(plainText))
            return new("", "");

        return new(html, plainText);
    }

    private static string SanitizeHtml(string input)
    {
        return TagRegex()
            .Replace(
                input,
                match =>
                {
                    var token = match.Value;
                    var nameMatch = TagNameRegex().Match(token);
                    if (!nameMatch.Success || !AllowedTags.Contains(nameMatch.Groups[1].Value))
                        return WebUtility.HtmlEncode(token);

                    var name = nameMatch.Groups[1].Value.ToLowerInvariant();
                    var closing = token.StartsWith("</", StringComparison.Ordinal) ? "</" : "<";
                    return closing + name + ">";
                }
            );
    }

    // Los relatos viejos venían de un textarea: según el navegador traen \r\n o \n solo.
    private static string PlainTextToHtml(string input) =>
        string.Join(
            "<br>",
            input.Split(["\r\n", "\n", "\r"], StringSplitOptions.None).Select(WebUtility.HtmlEncode)
        );

    private static string NormalizeWhitespace(string html) =>
        html.Replace("<br />", "<br>", StringComparison.OrdinalIgnoreCase)
            .Replace("<br/>", "<br>", StringComparison.OrdinalIgnoreCase);

    private static string VisibleText(string html)
    {
        var text = TagRegex().Replace(html, " ");
        return WebUtility.HtmlDecode(text).Replace('\u00a0', ' ').Trim();
    }

    // Un tag es `<nombre ...>` o `</nombre>`; un `<` o `>` suelto ("2 < 3") también matchea,
    // pero solo, para que se escape y no se trague hasta el próximo `>`.
    [GeneratedRegex(
        "</?[a-zA-Z][a-zA-Z0-9]*[^<>]*>|[<>]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex TagRegex();

    [GeneratedRegex("^</?\\s*([a-zA-Z][a-zA-Z0-9]*)", RegexOptions.CultureInvariant)]
    private static partial Regex TagNameRegex();
}

public sealed class RichContentValidationException(string message) : Exception(message);
