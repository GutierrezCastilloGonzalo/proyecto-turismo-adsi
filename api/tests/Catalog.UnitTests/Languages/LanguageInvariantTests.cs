using Catalog.Domain.Entities;
using Setup.Domain.Exceptions;
using Xunit;

namespace Catalog.UnitTests.Languages;

public class LanguageInvariantTests
{
    [Fact]
    public void No_se_puede_desactivar_el_idioma_por_defecto()
    {
        var language = new Language("es", "Español", isDefault: true);

        var ex = Assert.Throws<DomainException>(language.Deactivate);
        Assert.Equal("El idioma por defecto no se puede desactivar.", ex.Message);
        Assert.True(language.IsActive);
    }

    [Fact]
    public void Un_idioma_archivado_no_puede_marcarse_como_default()
    {
        var language = new Language("en", "English");
        language.Deactivate();

        var ex = Assert.Throws<DomainException>(language.MarkAsDefault);
        Assert.Equal("Un idioma archivado no puede ser el idioma por defecto.", ex.Message);
        Assert.False(language.IsDefault);
    }

    [Fact]
    public void Quitarle_la_marca_habilita_desactivarlo()
    {
        var language = new Language("es", "Español", isDefault: true);

        language.ClearDefault();
        language.Deactivate();

        Assert.False(language.IsDefault);
        Assert.False(language.IsActive);
    }

    [Fact]
    public void Un_idioma_no_default_se_archiva_y_se_reactiva()
    {
        var language = new Language("en", "English");

        language.Deactivate();
        Assert.False(language.IsActive);

        language.Activate();
        Assert.True(language.IsActive);
    }

    [Fact]
    public void MarkAsDefault_es_idempotente()
    {
        var language = new Language("es", "Español", isDefault: true);

        language.MarkAsDefault();

        Assert.True(language.IsDefault);
    }

    [Fact]
    public void ClearDefault_es_idempotente()
    {
        var language = new Language("en", "English");

        language.ClearDefault();

        Assert.False(language.IsDefault);
    }

    [Theory]
    [InlineData("esp")]
    [InlineData("e")]
    [InlineData("es-BRA")]
    [InlineData("12")]
    [InlineData("es_BR")]
    public void Rechaza_codigos_mal_formados(string code) =>
        Assert.Throws<DomainException>(() => new Language(code, "Cualquiera"));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rechaza_codigo_vacio(string code) =>
        Assert.Throws<DomainException>(() => new Language(code, "Cualquiera"));

    [Fact]
    public void Rechaza_nombre_vacio() =>
        Assert.Throws<DomainException>(() => new Language("es", "   "));

    [Fact]
    public void Nace_activo_y_sin_la_marca_de_default()
    {
        var language = new Language("en", "English");

        Assert.True(language.IsActive);
        Assert.False(language.IsDefault);
    }
}
