using RichContent;
using Xunit;

namespace Catalog.UnitTests.RichContent;

public sealed class RichContentDocumentTests
{
    [Fact]
    public void Parse_PreservesMixedHtmlFormattingListsAndParagraphs()
    {
        const string html =
            "<p><strong>titulo</strong></p><p><em>este el s el contenido</em></p><ul><li><p>1fasgag</p></li><li><p>gasgag</p></li><li><p>gag</p></li></ul><p>no</p><ol><li><p>fsafa</p></li><li><p>fasfas</p></li><li><p>afaf</p></li></ol><p></p>";

        var sections = ItineraryActivityParser.Parse(html, isEn: false);

        var section = Assert.Single(sections);
        Assert.Equal("Itinerario", section.Title);
        Assert.Equal(5, section.Content.Count);

        var boldPara = Assert.IsType<RichParagraphBlock>(section.Content[0]);
        var boldSpan = Assert.Single(boldPara.Spans);
        Assert.Equal("titulo", boldSpan.Text);
        Assert.True(boldSpan.Bold);
        Assert.False(boldSpan.Italic);

        var italicPara = Assert.IsType<RichParagraphBlock>(section.Content[1]);
        var italicSpan = Assert.Single(italicPara.Spans);
        Assert.Equal("este el s el contenido", italicSpan.Text);
        Assert.False(italicSpan.Bold);
        Assert.True(italicSpan.Italic);

        var bullets = Assert.IsType<RichListBlock>(section.Content[2]);
        Assert.False(bullets.Ordered);
        Assert.Equal(3, bullets.Items.Count);
        Assert.Equal("1fasgag", RichContentParser.ToPlainText(bullets.Items[0].Blocks));
        Assert.Equal("gag", RichContentParser.ToPlainText(bullets.Items[2].Blocks));

        var midPara = Assert.IsType<RichParagraphBlock>(section.Content[3]);
        Assert.Equal("no", RichContentParser.ToPlainText(midPara.Spans));

        var ordered = Assert.IsType<RichListBlock>(section.Content[4]);
        Assert.True(ordered.Ordered);
        Assert.Equal(3, ordered.Items.Count);
        Assert.Equal("fsafa", RichContentParser.ToPlainText(ordered.Items[0].Blocks));
        Assert.Equal("afaf", RichContentParser.ToPlainText(ordered.Items[2].Blocks));
    }

    [Fact]
    public void Parse_KeepsBoldHeadingsAndTaggedLinesAsBodyContentUnderSingleItineraryTitle()
    {
        const string html =
            "<p><strong>Mañana</strong></p>"
            + "<p>Visita guiada</p>"
            + "<p><strong>Tarde:</strong> Almuerzo libre</p>";

        var sections = ItineraryActivityParser.Parse(html, isEn: true);

        var section = Assert.Single(sections);
        Assert.Equal("Itinerary", section.Title);
        Assert.Equal(3, section.Content.Count);

        var morningHeading = Assert.IsType<RichParagraphBlock>(section.Content[0]);
        Assert.Contains(morningHeading.Spans, s => s.Text == "Mañana" && s.Bold);

        Assert.Equal(
            "Visita guiada",
            RichContentParser.ToPlainText(((RichParagraphBlock)section.Content[1]).Spans)
        );

        var afternoon = Assert.IsType<RichParagraphBlock>(section.Content[2]);
        Assert.Contains(afternoon.Spans, s => s.Text == "Tarde:" && s.Bold);
        Assert.Equal("Tarde: Almuerzo libre", RichContentParser.ToPlainText(afternoon.Spans));
    }

    [Fact]
    public void Parse_KeepsScheduleTimesAsBoldInBodyWhilePreservingInlineStyles()
    {
        const string html =
            "<p>• 05:30 AM: Recojo en el hotel de <em>Cusco</em>.</p>"
            + "<p>• 08:30 AM: Control oficial en <strong>Km 82</strong>.</p>";

        var sections = ItineraryActivityParser.Parse(html, isEn: false);

        var section = Assert.Single(sections);
        Assert.Equal("Itinerario", section.Title);
        var list = Assert.IsType<RichListBlock>(Assert.Single(section.Content));
        Assert.Equal(2, list.Items.Count);

        var p1 = Assert.IsType<RichParagraphBlock>(Assert.Single(list.Items[0].Blocks));
        Assert.Equal(
            "05:30 AM: Recojo en el hotel de Cusco.",
            RichContentParser.ToPlainText(p1.Spans)
        );
        Assert.Contains(p1.Spans, s => s.Text == "05:30 AM" && s.Bold);
        Assert.Contains(p1.Spans, s => s.Text == "Cusco" && s.Italic);

        var p2 = Assert.IsType<RichParagraphBlock>(Assert.Single(list.Items[1].Blocks));
        Assert.Contains(p2.Spans, s => s.Text == "08:30 AM" && s.Bold);
        Assert.Contains(p2.Spans, s => s.Text == "Km 82" && s.Bold);
    }

    [Fact]
    public void Parse_KeepsBulletListWithScheduleTimesAsListWithBoldTimes()
    {
        const string html =
            "<ul>"
            + "<li><p>05:30 AM: Recojo privado</p></li>"
            + "<li><p>08:30 AM: Ingreso al control</p><ul><li><p>Presentar pasaporte</p></li></ul></li>"
            + "</ul>";

        var sections = ItineraryActivityParser.Parse(html, isEn: false);

        var section = Assert.Single(sections);
        Assert.Equal("Itinerario", section.Title);
        var list = Assert.IsType<RichListBlock>(Assert.Single(section.Content));
        Assert.Equal(2, list.Items.Count);

        var firstPara = Assert.IsType<RichParagraphBlock>(list.Items[0].Blocks[0]);
        Assert.Contains(firstPara.Spans, s => s.Text == "05:30 AM" && s.Bold);

        var secondPara = Assert.IsType<RichParagraphBlock>(list.Items[1].Blocks[0]);
        Assert.Contains(secondPara.Spans, s => s.Text == "08:30 AM" && s.Bold);
        var subList = Assert.IsType<RichListBlock>(list.Items[1].Blocks[1]);
        Assert.Equal("Presentar pasaporte", RichContentParser.ToPlainText(subList.Items[0].Blocks));
    }

    [Fact]
    public void Parse_HandlesBrSeparatedPlainTextAndHtmlEntities()
    {
        var sanitized = RichContentSanitizer
            .Sanitize("2 < 3\n05:30 AM: Salida\n09:00 AM: Llegada")
            .Html;

        var sections = ItineraryActivityParser.Parse(sanitized, isEn: false);

        var section = Assert.Single(sections);
        Assert.Equal("Itinerario", section.Title);
        Assert.Equal(3, section.Content.Count);
        Assert.Equal(
            "2 < 3",
            RichContentParser.ToPlainText(((RichParagraphBlock)section.Content[0]).Spans)
        );
        var p1 = Assert.IsType<RichParagraphBlock>(section.Content[1]);
        Assert.Contains(p1.Spans, s => s.Text == "05:30 AM" && s.Bold);
        var p2 = Assert.IsType<RichParagraphBlock>(section.Content[2]);
        Assert.Contains(p2.Spans, s => s.Text == "09:00 AM" && s.Bold);
    }

    [Fact]
    public void Parse_CoalescesUntaggedBulletLinesIntoBulletList()
    {
        const string plain = "• Salida temprano en transporte privado.\n• Inicio del trekking.";

        var sections = ItineraryActivityParser.Parse(plain, isEn: false);

        var section = Assert.Single(sections);
        Assert.Equal("Itinerario", section.Title);
        var list = Assert.IsType<RichListBlock>(Assert.Single(section.Content));
        Assert.False(list.Ordered);
        Assert.Equal(2, list.Items.Count);
        Assert.Equal(
            "Salida temprano en transporte privado.",
            RichContentParser.ToPlainText(list.Items[0].Blocks)
        );
    }

    [Fact]
    public void Parse_DoesNotBreakUrlsIntoTagPrefixes()
    {
        const string html = "<p>Más información en https://tourism-hub.dev/tours hoy.</p>";

        var sections = ItineraryActivityParser.Parse(html, isEn: false);

        var section = Assert.Single(sections);
        Assert.Equal("Itinerario", section.Title);
        Assert.Equal(
            "Más información en https://tourism-hub.dev/tours hoy.",
            RichContentParser.ToPlainText(section.Content)
        );
    }

    [Fact]
    public void Parse_DoesNotSplitStandaloneTimeIntoHourPill()
    {
        const string html = "<p>04:30</p><p>gasdasd&lt;asdfalñ rkmgg</p>";

        var sections = ItineraryActivityParser.Parse(html, isEn: false);

        var section = Assert.Single(sections);
        Assert.Equal("Itinerario", section.Title);
        Assert.Equal(2, section.Content.Count);

        var timePara = Assert.IsType<RichParagraphBlock>(section.Content[0]);
        var timeSpan = Assert.Single(timePara.Spans);
        Assert.Equal("04:30", timeSpan.Text);
        Assert.True(timeSpan.Bold);

        Assert.Equal(
            "gasdasd<asdfalñ rkmgg",
            RichContentParser.ToPlainText(((RichParagraphBlock)section.Content[1]).Spans)
        );
    }
}
