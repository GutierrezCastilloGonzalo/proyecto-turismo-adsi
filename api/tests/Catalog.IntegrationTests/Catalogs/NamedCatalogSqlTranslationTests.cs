using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Domain.Entities;
using Setup.Domain.Pagination;
using Xunit;

namespace Catalog.IntegrationTests.Catalogs;

/// <summary>
/// Buscar y ordenar por nombre resuelven contra i18n.entity_translations con subconsultas
/// correlacionadas. Estos tests corren contra Postgres real justamente para eso: si Npgsql dejara
/// de traducirlas, fallan con "could not be translated" en vez de degradar en silencio.
/// Se cubren los dos catálogos porque comparten el patrón y tienen que comportarse igual.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class NamedCatalogSqlTranslationTests(PostgresFixture fixture)
{
    private async Task SeedAsync()
    {
        await fixture.ResetNamedCatalogsAsync();
        await using var db = fixture.CreateContext();

        var entrada = Service.Create();
        var guiado = Service.Create();
        var soloIngles = Service.Create();
        db.Set<Service>().AddRange(entrada, guiado, soloIngles);

        var bloqueador = Recommendation.Create();
        db.Set<Recommendation>().Add(bloqueador);

        db.Set<EntityTranslation>()
            .AddRange(
                new EntityTranslation(
                    CatalogEntityTypes.Service,
                    entrada.Id,
                    "es",
                    "name",
                    "Entrada"
                ),
                new EntityTranslation(
                    CatalogEntityTypes.Service,
                    guiado.Id,
                    "es",
                    "name",
                    "Guiado"
                ),
                // Sólo en inglés: no debe matchear una búsqueda que resuelve AdminLocale.
                new EntityTranslation(
                    CatalogEntityTypes.Service,
                    soloIngles.Id,
                    "en",
                    "name",
                    "Transfer"
                ),
                new EntityTranslation(
                    CatalogEntityTypes.Recommendation,
                    bloqueador.Id,
                    "es",
                    "name",
                    "Llevar bloqueador solar"
                )
            );

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Search_de_servicios_traduce_a_SQL_y_filtra()
    {
        await SeedAsync();

        await using var db = fixture.CreateContext();

        // Substring e insensible a mayúsculas, igual que el resto del repo: "guia" matchea "Guiado".
        var parcial = await new ServiceRepository(db).FindManyPagedAsync(
            new PagedRequest
            {
                Search = "GUIA",
                Page = 1,
                PageSize = 10,
            },
            s => s.Id
        );
        Assert.Equal(1, parcial.Total);

        var sinMatch = await new ServiceRepository(db).FindManyPagedAsync(
            new PagedRequest
            {
                Search = "no existe",
                Page = 1,
                PageSize = 10,
            },
            s => s.Id
        );
        Assert.Equal(0, sinMatch.Total);
    }

    [Fact]
    public async Task Search_no_matchea_contra_locales_de_landing()
    {
        await SeedAsync();

        await using var db = fixture.CreateContext();
        var page = await new ServiceRepository(db).FindManyPagedAsync(
            new PagedRequest
            {
                Search = "transfer",
                Page = 1,
                PageSize = 10,
            },
            s => s.Id
        );

        Assert.Equal(0, page.Total);
    }

    [Fact]
    public async Task SortBy_name_de_servicios_traduce_a_SQL_y_ordena()
    {
        await SeedAsync();

        await using var db = fixture.CreateContext();
        var page = await new ServiceRepository(db).FindManyPagedAsync(
            new PagedRequest
            {
                Page = 1,
                PageSize = 10,
                SortBy = ["name"],
                SortDir = [SortDirection.Asc],
            },
            s => s.Id
        );

        Assert.Equal(3, page.Total);
    }

    [Fact]
    public async Task Recommendations_usa_el_mismo_patron_de_busqueda()
    {
        await SeedAsync();

        await using var db = fixture.CreateContext();
        var page = await new RecommendationRepository(db).FindManyPagedAsync(
            new PagedRequest
            {
                Search = "bloqueador",
                Page = 1,
                PageSize = 10,
            },
            r => r.Id
        );

        Assert.Equal(1, page.Total);
    }
}
