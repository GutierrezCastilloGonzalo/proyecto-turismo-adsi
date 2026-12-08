using Storage.Domain;
using Xunit;

namespace Storage.UnitTests;

/// <summary>
/// Qué se sirve inerte. El eje NO es "es una imagen" sino "¿lo puede ejecutar el navegador al
/// navegar a su URL?". Los tipos del catálogo son conocidos y no ejecutan —salvo SVG, que es XML—;
/// todo lo que el catálogo NO conoce es, por definición, algo sobre lo que no se afirmó nada, y
/// <c>text/html</c> es el ejemplo incómodo: no está en el catálogo, así que no le aplica ningún
/// tier, y es más ejecutable que el SVG del que habla ADR-011 del base-backend-template.
/// </summary>
public class InertServingTests
{
    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    [InlineData("image/gif")]
    [InlineData("application/pdf")]
    [InlineData("text/csv")]
    [InlineData("application/msword")]
    public void Un_tipo_del_catalogo_que_no_ejecuta_se_sirve_normal(string contentType)
    {
        // Si esto se rompe, los avatares y logos dejan de verse: <img src> necesita que el objeto
        // se sirva inline.
        Assert.False(FileContentInspector.MustBeServedInert(contentType));
    }

    [Fact]
    public void El_svg_se_sirve_inerte_porque_es_xml_y_puede_llevar_script()
    {
        Assert.True(FileContentInspector.MustBeServedInert("image/svg+xml"));
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("application/xhtml+xml")]
    [InlineData("application/octet-stream")]
    [InlineData("application/zip")]
    public void Un_tipo_fuera_del_catalogo_se_sirve_inerte_porque_nadie_afirmo_nada_sobre_el(
        string contentType
    )
    {
        Assert.True(FileContentInspector.MustBeServedInert(contentType));
    }

    [Fact]
    public void Sin_tipo_tambien_se_sirve_inerte()
    {
        Assert.True(FileContentInspector.MustBeServedInert(null));
    }
}
