using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Setup.Application.Seeders;
using TourismHub.Infrastructure.Persistence;

namespace TourismHub.Infrastructure.Seeders;

/// <summary>
/// Ejecuta todos los IStartupSeeder registrados al arrancar la aplicación de manera idempotente
/// usando la tabla de control __SeedHistory.
/// </summary>
public class StartupSeederService(
    IServiceScopeFactory scopeFactory,
    ILogger<StartupSeederService> logger
) : IHostedService
{
    private const string EnsureTableSql = """
        CREATE TABLE IF NOT EXISTS "__SeedHistory" (
            "Name"      varchar(256) PRIMARY KEY,
            "Hash"      varchar(64)  NOT NULL,
            "AppliedAt" timestamptz  NOT NULL DEFAULT CURRENT_TIMESTAMP
        );
        """;

    private const string SelectHashSql = """
        SELECT "Hash" FROM "__SeedHistory" WHERE "Name" = @name;
        """;

    private const string UpsertHashSql = """
        INSERT INTO "__SeedHistory" ("Name", "Hash", "AppliedAt")
        VALUES (@name, @hash, CURRENT_TIMESTAMP)
        ON CONFLICT ("Name") DO UPDATE SET "Hash" = @hash, "AppliedAt" = CURRENT_TIMESTAMP;
        """;

    public async Task StartAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (!db.Database.IsRelational())
        {
            logger.LogDebug("Skipping startup seeders: Provider is not relational.");
            return;
        }

        var conn = db.Database.GetDbConnection();
        await conn.OpenAsync(ct);

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = EnsureTableSql;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        var seeders = scope
            .ServiceProvider.GetServices<IStartupSeeder>()
            .OrderBy(s => s.Order)
            .ToList();

        if (seeders.Count == 0)
        {
            logger.LogInformation("No IStartupSeeder implementations registered.");
            return;
        }

        foreach (var seeder in seeders)
        {
            var hash = seeder.ComputeHash();
            var appliedHash = await GetAppliedHashAsync(conn, seeder.Name, ct);

            if (appliedHash == hash)
            {
                logger.LogDebug(
                    "Seeder {Name} already up to date (hash: {Hash})",
                    seeder.Name,
                    hash[..8]
                );
                continue;
            }

            logger.LogInformation(
                "Executing seeder {Name} (hash: {Hash})...",
                seeder.Name,
                hash[..8]
            );

            await seeder.SeedAsync(ct);
            await SaveAppliedHashAsync(conn, seeder.Name, hash, ct);

            logger.LogInformation("Seeder {Name} completed successfully.", seeder.Name);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    private static async Task<string?> GetAppliedHashAsync(
        DbConnection conn,
        string name,
        CancellationToken ct
    )
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = SelectHashSql;

        var p = cmd.CreateParameter();
        p.ParameterName = "@name";
        p.Value = name;
        cmd.Parameters.Add(p);

        var result = await cmd.ExecuteScalarAsync(ct);
        return result?.ToString();
    }

    private static async Task SaveAppliedHashAsync(
        DbConnection conn,
        string name,
        string hash,
        CancellationToken ct
    )
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = UpsertHashSql;

        var pName = cmd.CreateParameter();
        pName.ParameterName = "@name";
        pName.Value = name;
        cmd.Parameters.Add(pName);

        var pHash = cmd.CreateParameter();
        pHash.ParameterName = "@hash";
        pHash.Value = hash;
        cmd.Parameters.Add(pHash);

        await cmd.ExecuteNonQueryAsync(ct);
    }
}
