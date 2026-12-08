using I18n.Domain.Entities;
using Setup.Domain.Exceptions;
using Xunit;

namespace I18n.UnitTests;

public class EntityTranslationTests
{
    private static readonly Guid EntityId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    /// <summary>
    /// El caso que justifica apartarse de hospedaje, que hace ToLowerInvariant():
    /// 'pt-BR' tiene que sobrevivir para coincidir con catalog.languages.code.
    /// </summary>
    [Fact]
    public void Conserva_el_casing_del_locale()
    {
        var t = new EntityTranslation("Tour", EntityId, "pt-BR", "name", "Valle Sagrado");
        Assert.Equal("pt-BR", t.Locale);
    }

    [Fact]
    public void Trimea_pero_no_cambia_el_casing()
    {
        var t = new EntityTranslation("Tour", EntityId, "  en  ", "  name  ", "  Sacred Valley  ");
        Assert.Equal("en", t.Locale);
        Assert.Equal("name", t.Field);
        Assert.Equal("Sacred Valley", t.Value);
    }

    [Fact]
    public void Rechaza_entityId_vacio() =>
        Assert.Throws<DomainException>(() =>
            new EntityTranslation("Tour", Guid.Empty, "en", "name", "x")
        );

    [Theory]
    [InlineData("", "en", "name", "x")]
    [InlineData("Tour", "", "name", "x")]
    [InlineData("Tour", "en", "", "x")]
    [InlineData("Tour", "en", "name", "")]
    public void Rechaza_campos_vacios(string type, string locale, string field, string value) =>
        Assert.Throws<ArgumentException>(() =>
            new EntityTranslation(type, EntityId, locale, field, value)
        );

    /// <summary>
    /// Sin esto CreatedAt queda en default y Postgres guarda '-infinity', lo que rompe el orden
    /// por defecto del repositorio (createdAt) y los filtros DateFrom/DateTo.
    /// </summary>
    [Fact]
    public void Sella_CreatedAt_y_queda_activa()
    {
        var antes = DateTimeOffset.UtcNow;
        var t = new EntityTranslation("Tour", EntityId, "en", "name", "Sacred Valley");

        Assert.True(t.IsActive);
        Assert.InRange(t.CreatedAt, antes, DateTimeOffset.UtcNow);
    }

    [Fact]
    public void UpdateValue_trimea_y_rechaza_vacio()
    {
        var t = new EntityTranslation("Tour", EntityId, "en", "name", "old");
        t.UpdateValue("  new  ");
        Assert.Equal("new", t.Value);
        Assert.Throws<ArgumentException>(() => t.UpdateValue("   "));
    }
}
