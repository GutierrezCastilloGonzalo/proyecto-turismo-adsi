using System.Security.Cryptography;
using System.Text;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using I18n.Application.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Seeders;

namespace Catalog.Infrastructure.Seeders;

/// <summary>
/// Semilla mínima de monedas para desarrollo/arranque. El catálogo completo ISO 4217 se completa
/// vía el sync (Currencies/Sync), no acá — esto sólo garantiza que las monedas usadas por el resto
/// de los seeders (tarifas, servicios de proveedores, etc.) existan desde el primer arranque.
/// </summary>
public sealed class CurrencyCatalogSeeder(
    DbContext db,
    IEntityTranslationSync translationSync,
    ILogger<CurrencyCatalogSeeder> logger
) : IStartupSeeder
{
    private static readonly (string Code, string Name, string Symbol)[] Seed =
    [
        ("USD", "US Dollar", "$"),
        ("PEN", "Peruvian Sol", "S/"),
        ("EUR", "Euro", "€"),
        ("BRL", "Brazilian Real", "R$"),
        ("GBP", "British Pound", "£"),
    ];

    public string Name => "Catalog.CurrencyCatalog";
    public int Order => 20;

    public string ComputeHash()
    {
        var content = "v2:" + string.Join(",", Seed.Select(x => $"{x.Code}|{x.Name}|{x.Symbol}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        var existing = await db.Set<Currency>().Select(x => x.Code).ToListAsync(ct);
        var existingSet = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = 0;
        foreach (var (code, name, symbol) in Seed)
        {
            if (existingSet.Contains(code))
                continue;

            var entity = new Currency(code, name, symbol);
            if (string.Equals(code, "PEN", StringComparison.OrdinalIgnoreCase))
                entity.EnableForSales();

            db.Set<Currency>().Add(entity);
            await db.SaveChangesAsync(ct); // necesitamos el Id antes de escribir la traducción.

            await translationSync.UpsertAdminLocaleAsync(
                CatalogEntityTypes.Currency,
                entity.Id,
                TranslationFieldValues.NameOnly(name),
                ct
            );

            added++;
        }

        if (added == 0)
            return;

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeder {Name} insertó {Count} monedas.", Name, added);
    }
}
