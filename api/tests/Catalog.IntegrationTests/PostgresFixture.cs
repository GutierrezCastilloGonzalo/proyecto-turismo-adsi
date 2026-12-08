using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests;

/// <summary>
/// Postgres real y efímero, compartido por toda la colección. Se usa Testcontainers y no EF
/// InMemory porque los tres flujos que se prueban acá dependen de índices únicos y parciales,
/// que InMemory no aplica: pasarían en verde sin probar nada.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(
        "postgres:16-alpine"
    ).Build();

    public string ConnectionString => _container.GetConnectionString();

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    /// <summary>Vacía catalog.languages para que cada test arranque de cero.</summary>
    public async Task ResetLanguagesAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE catalog.\"languages\" CASCADE;");
    }

    /// <summary>Vacía tours y las traducciones, que no tienen FK entre sí (tabla polimórfica).</summary>
    public async Task ResetToursAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE catalog.\"tours\" CASCADE; TRUNCATE TABLE i18n.\"entity_translations\" CASCADE;"
        );
    }

    /// <summary>Vacía services, recommendations y las traducciones de ambos.</summary>
    public async Task ResetNamedCatalogsAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE catalog.\"services\" CASCADE; "
                + "TRUNCATE TABLE catalog.\"recommendations\" CASCADE; "
                + "TRUNCATE TABLE i18n.\"entity_translations\" CASCADE;"
        );
    }

    /// <summary>
    /// Vacía tours, services, recommendations y las traducciones. Las tablas de vínculo caen por
    /// la cascada de tours, pero services y recommendations no las alcanza ninguna cascada.
    /// </summary>
    public async Task ResetTourLinksAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE catalog.\"tours\" CASCADE; "
                + "TRUNCATE TABLE catalog.\"services\" CASCADE; "
                + "TRUNCATE TABLE catalog.\"recommendations\" CASCADE; "
                + "TRUNCATE TABLE i18n.\"entity_translations\" CASCADE;"
        );
    }

    /// <summary>
    /// Vacía tours y las traducciones. tour_images cae por la cascada de tours; las traducciones no
    /// las alcanza ninguna cascada porque la tabla es polimórfica.
    /// </summary>
    public async Task ResetTourImagesAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE catalog.\"tours\" CASCADE; "
                + "TRUNCATE TABLE i18n.\"entity_translations\" CASCADE;"
        );
    }

    // xUnit v2 (2.9.3): IAsyncLifetime usa Task, no ValueTask.
    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}

[CollectionDefinition(nameof(PostgresCollection))]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>;
