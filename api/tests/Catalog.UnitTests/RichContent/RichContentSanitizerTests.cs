using RichContent;

namespace Catalog.UnitTests.RichContent;

public sealed class RichContentSanitizerTests
{
    [Fact]
    public void Keeps_formatting_and_lists()
    {
        var result = RichContentSanitizer.Sanitize(
            "<p>Hola <strong>viajero</strong></p><ul><li>Primero</li></ul>"
        );

        Assert.Contains("<strong>viajero</strong>", result.Html);
        Assert.Contains("<ul>", result.Html);
        Assert.Contains("Primero", result.PlainText);
    }

    [Fact]
    public void Removes_tags_and_attributes_outside_the_allowlist()
    {
        var result = RichContentSanitizer.Sanitize(
            "<script>alert(1)</script><p onclick=\"x\">Seguro</p>"
        );

        Assert.DoesNotContain("<script", result.Html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onclick", result.Html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Seguro", result.Html);
    }

    [Fact]
    public void Converts_plain_text_line_breaks_to_html()
    {
        var result = RichContentSanitizer.Sanitize("Uno\r\nDos");

        Assert.Equal("Uno Dos", result.PlainText);
        Assert.Contains("<br>", result.Html);
    }

    [Fact]
    public void Converts_unix_line_breaks_too()
    {
        var result = RichContentSanitizer.Sanitize("Uno\nDos\rTres");

        Assert.Equal("Uno<br>Dos<br>Tres", result.Html);
    }

    [Fact]
    public void Escapes_a_stray_less_than_without_eating_the_next_tag()
    {
        var result = RichContentSanitizer.Sanitize("<p>2 < 3</p><p>Sigue</p>");

        Assert.Equal("<p>2 &lt; 3</p><p>Sigue</p>", result.Html);
        Assert.Contains("2 < 3", result.PlainText);
        Assert.Contains("Sigue", result.PlainText);
    }

    [Fact]
    public void Enforces_visible_character_limit()
    {
        Assert.Throws<RichContentValidationException>(() =>
            RichContentSanitizer.Sanitize(new string('x', 2001))
        );
    }
}
