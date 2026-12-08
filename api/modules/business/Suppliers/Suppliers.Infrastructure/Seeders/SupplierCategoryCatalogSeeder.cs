using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Seeders;
using Suppliers.Domain.Entities;

namespace Suppliers.Infrastructure.Seeders;

public sealed class SupplierCategoryCatalogSeeder(
    DbContext db,
    ILogger<SupplierCategoryCatalogSeeder> logger
) : IStartupSeeder
{
    private static readonly (string Name, string ColorHex)[] Seed =
    [
        ("Hoteles", "#3B82F6"),
        ("Guías", "#10B981"),
        ("Transportes", "#F59E0B"),
        ("Trenes", "#8B5CF6"),
        ("Restaurantes", "#EF4444"),
    ];

    public string Name => "Suppliers.SupplierCategoryCatalog";
    public int Order => 30;

    public string ComputeHash()
    {
        var content = "v1:" + string.Join(",", Seed.Select(x => $"{x.Name}|{x.ColorHex}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        var existing = await db.Set<SupplierCategory>().Select(x => x.Name).ToListAsync(ct);
        var existingSet = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = 0;
        foreach (var (name, colorHex) in Seed)
        {
            if (existingSet.Contains(name))
                continue;

            db.Set<SupplierCategory>().Add(new SupplierCategory(name, colorHex));
            added++;
        }

        if (added == 0)
            return;

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeder {Name} insertó {Count} categorías.", Name, added);
    }
}
