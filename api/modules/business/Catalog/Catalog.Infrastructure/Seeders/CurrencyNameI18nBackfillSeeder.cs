using System.Security.Cryptography;
using System.Text;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using I18n.Application.Services;
using I18n.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Seeders;

namespace Catalog.Infrastructure.Seeders;

/// <summary>
/// Backfill único: catalog.currencies tenía una columna Name plana antes de que el nombre
/// editable por admin pasara a i18n.entity_translations (moneda ISO sync). Corre antes que
/// <see cref="CurrencyCatalogSeeder"/> (Order 20) para que cualquier moneda que ya exista en la
/// base (sembrada por una versión previa del seeder, en cualquier ambiente) tenga su fila "es".
/// Usa OfficialName como valor por defecto — es lo más parecido al Name que tenía la columna
/// eliminada, y el staff puede retraducirlo luego vía la UI de traducciones.
/// </summary>
public sealed class CurrencyNameI18nBackfillSeeder(
    DbContext db,
    IEntityTranslationSync translationSync,
    ILogger<CurrencyNameI18nBackfillSeeder> logger
) : IStartupSeeder
{
    public string Name => "Catalog.CurrencyNameI18nBackfill";
    public int Order => 19;

    public string ComputeHash() =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("v1")));

    public async Task SeedAsync(CancellationToken ct)
    {
        var currencies = await db.Set<Currency>().IgnoreQueryFilters().ToListAsync(ct);
        if (currencies.Count == 0)
            return;

        var currencyIds = currencies.Select(x => x.Id).ToList();
        var existingNames = await db.Set<EntityTranslation>()
            .IgnoreQueryFilters()
            .Where(t =>
                t.EntityType == CatalogEntityTypes.Currency
                && t.Locale == "es"
                && t.Field == "name"
                && currencyIds.Contains(t.EntityId)
            )
            .Select(t => t.EntityId)
            .ToListAsync(ct);
        var hasName = existingNames.ToHashSet();

        var backfilled = 0;
        foreach (var currency in currencies)
        {
            if (hasName.Contains(currency.Id))
                continue;

            await translationSync.UpsertAdminLocaleAsync(
                CatalogEntityTypes.Currency,
                currency.Id,
                TranslationFieldValues.NameOnly(currency.OfficialName),
                ct
            );
            backfilled++;
        }

        if (backfilled == 0)
            return;

        await db.SaveChangesAsync(ct);
        logger.LogInformation(
            "Seeder {Name} completó el nombre 'es' de {Count} monedas existentes.",
            Name,
            backfilled
        );
    }
}
