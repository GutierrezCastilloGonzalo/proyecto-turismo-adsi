namespace Setup.Application.Seeders;

/// <summary>
/// Seeder de arranque modular e idempotente.
/// Las migraciones solo llevan esquema; los datos iniciales se gestionan vía IStartupSeeder.
/// </summary>
public interface IStartupSeeder
{
    string Name { get; }
    int Order { get; }
    string ComputeHash();
    Task SeedAsync(CancellationToken ct);
}
