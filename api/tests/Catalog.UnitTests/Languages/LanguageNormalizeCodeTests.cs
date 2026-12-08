using Catalog.Domain.Entities;
using Xunit;

namespace Catalog.UnitTests.Languages;

public class LanguageNormalizeCodeTests
{
    [Theory]
    [InlineData("es", "es")]
    [InlineData("ES", "es")]
    [InlineData("  en  ", "en")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("PT-br", "pt-BR")]
    [InlineData("pt-br", "pt-BR")]
    [InlineData("PT-BR", "pt-BR")]
    [InlineData(" pt-br ", "pt-BR")]
    public void Canonicaliza_a_BCP47(string input, string expected) =>
        Assert.Equal(expected, Language.NormalizeCode(input));

    /// <summary>
    /// El caso que justifica apartarse de Currency.NormalizeCode, que pasa todo a mayúsculas:
    /// 'PT-BR' tiene que sobrevivir como 'pt-BR' para coincidir con TranslatableRegistry.
    /// </summary>
    [Fact]
    public void No_pasa_todo_a_mayusculas_como_Currency()
    {
        Assert.NotEqual("PT-BR", Language.NormalizeCode("pt-br"));
        Assert.Equal("pt-BR", Language.NormalizeCode("pt-br"));
    }

    [Fact]
    public void El_codigo_canonicalizado_se_persiste_en_la_entidad() =>
        Assert.Equal("pt-BR", new Language("PT-br", "Português").Code);
}
