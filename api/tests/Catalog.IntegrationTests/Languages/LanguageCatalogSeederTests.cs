using Catalog.Domain.Entities;
using Catalog.Infrastructure.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Catalog.IntegrationTests.Languages;

[Collection(nameof(PostgresCollection))]
public sealed class LanguageCatalogSeederTests(PostgresFixture fixture)
{
    private async Task RunSeederAsync()
    {
        await using var db = fixture.CreateContext();
        await new LanguageCatalogSeeder(db, NullLogger<LanguageCatalogSeeder>.Instance).SeedAsync(
            default
        );
    }

    [Fact]
    public async Task Sembrar_dos_veces_no_duplica_nada()
    {
        await fixture.ResetLanguagesAsync();

        await RunSeederAsync();
        await RunSeederAsync();

        await using var verify = fixture.CreateContext();
        var all = await verify.Set<Language>().ToListAsync();

        Assert.Equal(2, all.Count);
        Assert.Single(all, x => x.IsDefault);
        Assert.Equal("es", all.Single(x => x.IsDefault).Code);
    }

    /// <summary>
    /// El seeder corre en cada arranque. Si sembrara 'es' como default con otro default ya
    /// puesto, violaría el índice parcial único y la app no levantaría.
    /// </summary>
    [Fact]
    public async Task No_pisa_un_default_que_ya_existe()
    {
        await fixture.ResetLanguagesAsync();

        await using (var db = fixture.CreateContext())
        {
            db.Set<Language>().Add(new Language("pt-BR", "Português", isDefault: true));
            await db.SaveChangesAsync();
        }

        await RunSeederAsync();

        await using var verify = fixture.CreateContext();
        var all = await verify.Set<Language>().ToListAsync();

        Assert.Equal(3, all.Count);
        Assert.Single(all, x => x.IsDefault);
        Assert.Equal("pt-BR", all.Single(x => x.IsDefault).Code);
    }
}
