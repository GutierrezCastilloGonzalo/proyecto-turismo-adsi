using I18n.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace I18n.IntegrationTests;

[Collection(nameof(PostgresCollection))]
public class EntityTranslationUniquenessTests(PostgresFixture fixture)
{
    private static readonly Guid TourId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task Rechaza_el_duplicado_exacto()
    {
        await fixture.ResetTranslationsAsync();
        await using var db = fixture.CreateContext();

        db.Add(new EntityTranslation("Tour", TourId, "en", "name", "Sacred Valley"));
        await db.SaveChangesAsync();

        db.Add(new EntityTranslation("Tour", TourId, "en", "name", "Otro texto"));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Permite_la_misma_entidad_en_otro_locale_y_en_otro_campo()
    {
        await fixture.ResetTranslationsAsync();
        await using var db = fixture.CreateContext();

        db.Add(new EntityTranslation("Tour", TourId, "en", "name", "Sacred Valley"));
        db.Add(new EntityTranslation("Tour", TourId, "es", "name", "Valle Sagrado"));
        db.Add(new EntityTranslation("Tour", TourId, "en", "description", "Full day"));
        await db.SaveChangesAsync();

        Assert.Equal(3, await db.Set<EntityTranslation>().CountAsync());
    }

    /// <summary>
    /// El casing del locale llega intacto a la base: es lo que sostiene la correspondencia con
    /// catalog.languages.code sin que haya FK entre ambas.
    /// </summary>
    [Fact]
    public async Task Persiste_el_locale_con_su_casing()
    {
        await fixture.ResetTranslationsAsync();
        await using var db = fixture.CreateContext();

        db.Add(new EntityTranslation("Tour", TourId, "pt-BR", "name", "Vale Sagrado"));
        await db.SaveChangesAsync();

        await using var read = fixture.CreateContext();
        var stored = await read.Set<EntityTranslation>().SingleAsync();
        Assert.Equal("pt-BR", stored.Locale);
    }
}
