using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace I18n.IntegrationTests;

/// <summary>
/// Postgres real y efímero. Se usa Testcontainers y no EF InMemory porque lo que se prueba acá
/// es un índice único, que InMemory no aplica: pasaría en verde sin probar nada.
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

    public async Task ResetTranslationsAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE i18n.\"entity_translations\" CASCADE;"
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
