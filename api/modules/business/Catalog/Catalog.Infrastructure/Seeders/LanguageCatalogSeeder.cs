using System.Security.Cryptography;
using System.Text;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Seeders;

namespace Catalog.Infrastructure.Seeders;

/// <summary>
/// Siembra los idiomas base. El casing de los códigos tiene que coincidir exactamente con
/// TranslatableRegistry.AdminLocale ("es") y LandingLocales (["en"]) del módulo I18n.
/// </summary>
public sealed class LanguageCatalogSeeder(DbContext db, ILogger<LanguageCatalogSeeder> logger)
    : IStartupSeeder
{
    private static readonly (string Code, string Name, bool IsDefault)[] Seed =
    [
        ("es", "Español", true),
        ("en", "English", false),
    ];

    public string Name => "Catalog.LanguageCatalog";
    public int Order => 21;

    public string ComputeHash()
    {
        var content =
            "v1:" + string.Join(",", Seed.Select(x => $"{x.Code}|{x.Name}|{x.IsDefault}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        var existing = await db.Set<Language>().Select(x => x.Code).ToListAsync(ct);
        var existingSet = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var hasDefault = await db.Set<Language>().AnyAsync(x => x.IsDefault, ct);

        var added = 0;
        foreach (var (code, name, isDefault) in Seed)
        {
            if (existingSet.Contains(code))
                continue;

            // Sólo se siembra la marca de default si la tabla todavía no tiene ninguna:
            // el índice parcial único no admite dos.
            var markAsDefault = isDefault && !hasDefault;
            db.Set<Language>().Add(new Language(code, name, markAsDefault));

            if (markAsDefault)
                hasDefault = true;

            added++;
        }

        if (added == 0)
            return;

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeder {Name} insertó {Count} idiomas.", Name, added);
    }
}
