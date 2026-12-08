using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Pagination;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.Tours;

/// <summary>
/// Buscar y ordenar por nombre resuelven contra i18n.entity_translations con subconsultas
/// correlacionadas (spec §7). El riesgo era que Npgsql no las tradujera y EF cayera en evaluación
/// en cliente o tirara excepción. Estos tests corren contra Postgres real justamente para eso:
/// si no traduce, fallan con "could not be translated".
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class TourListingSqlTranslationTests(PostgresFixture fixture)
{
    private async Task SeedAsync()
    {
        await fixture.ResetToursAsync();
        await using var db = fixture.CreateContext();

        var machu = new Tour(4, 3);
        var cusco = new Tour(2, 1);
        var sinNombre = new Tour(1, 0);
        db.Set<Tour>().AddRange(machu, cusco, sinNombre);

        db.Set<EntityTranslation>()
            .AddRange(
                new EntityTranslation(
                    CatalogEntityTypes.Tour,
                    machu.Id,
                    "es",
                    "name",
                    "Machu Picchu"
                ),
                new EntityTranslation(
                    CatalogEntityTypes.Tour,
                    cusco.Id,
                    "es",
                    "name",
                    "Cusco City"
                ),
                // Sólo en inglés: no debe matchear una búsqueda que resuelve AdminLocale.
                new EntityTranslation(
                    CatalogEntityTypes.Tour,
                    sinNombre.Id,
                    "en",
                    "name",
                    "Sacred Valley"
                )
            );

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Search_por_nombre_traduce_a_SQL_y_filtra()
    {
        await SeedAsync();

        await using var db = fixture.CreateContext();
        var repo = new TourRepository(db);

        var page = await repo.FindManyPagedAsync(
            new PagedRequest
            {
                Search = "machu",
                Page = 1,
                PageSize = 10,
            },
            t => t.Id
        );

        Assert.Equal(1, page.Total);
    }

    [Fact]
    public async Task Search_no_matchea_contra_locales_de_landing()
    {
        await SeedAsync();

        await using var db = fixture.CreateContext();
        var repo = new TourRepository(db);

        var page = await repo.FindManyPagedAsync(
            new PagedRequest
            {
                Search = "sacred",
                Page = 1,
                PageSize = 10,
            },
            t => t.Id
        );

        Assert.Equal(0, page.Total);
    }

    [Fact]
    public async Task SortBy_name_traduce_a_SQL_y_ordena()
    {
        await SeedAsync();

        await using var db = fixture.CreateContext();
        var repo = new TourRepository(db);

        var page = await repo.FindManyPagedAsync(
            new PagedRequest
            {
                Page = 1,
                PageSize = 10,
                SortBy = ["name"],
                SortDir = [SortDirection.Asc],
            },
            t => t.Days
        );

        // Cusco City (2) antes que Machu Picchu (4); el tour sin nombre en 'es' ordena por NULL.
        var withName = page.Items.Where(d => d is 2 or 4).ToList();
        Assert.Equal([2, 4], withName);
    }
}
