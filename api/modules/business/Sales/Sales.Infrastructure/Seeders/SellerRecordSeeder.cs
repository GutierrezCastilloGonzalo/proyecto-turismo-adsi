using System.Security.Cryptography;
using System.Text;
using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Sales.Domain.Entities;
using Setup.Application.Seeders;

namespace Sales.Infrastructure.Seeders;

/// <summary>
/// Cierra el seed del asesor: la cuenta y la persona las crea Auth (SellerSeed o AdminSeed);
/// acá se registra el <see cref="Seller"/> que las une para que aparezca en Asesores y pueda vender.
/// Lee la configuración de SellerSeed y AdminSeed para no duplicar el email.
/// </summary>
public sealed class SellerRecordSeeder(
    DbContext db,
    IConfiguration configuration,
    ILogger<SellerRecordSeeder> logger
) : IStartupSeeder
{
    private string? SellerEmail => configuration["SellerSeed:Email"]?.Trim().ToLowerInvariant();
    private string? AdminEmail => configuration["AdminSeed:Email"]?.Trim().ToLowerInvariant();

    public string Name => "Sales.SellerRecord";

    // Después de Auth.SellerSeed (11): necesita la cuenta ya enlazada a su persona.
    public int Order => 12;

    public string ComputeHash() =>
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    $"seller-record:v2:{SellerEmail ?? string.Empty}:{AdminEmail ?? string.Empty}"
                )
            )
        );

    public async Task SeedAsync(CancellationToken ct)
    {
        await EnsureSellerForEmailAsync(SellerEmail, ct);
        await EnsureSellerForEmailAsync(AdminEmail, ct);
    }

    private async Task EnsureSellerForEmailAsync(string? email, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        var account = await db.Set<Account>()
            .FirstOrDefaultAsync(a => a.Email == email && a.IsActive, ct);
        if (account?.PersonId is null)
        {
            logger.LogInformation(
                "SellerRecord: {Email} sin cuenta o sin ficha civil; no se crea el asesor",
                email
            );
            return;
        }

        var personId = account.PersonId.Value;
        var exists = await db.Set<Seller>()
            .AnyAsync(s => s.PersonId == personId || s.AccountId == account.Id, ct);
        if (exists)
            return;

        db.Set<Seller>().Add(new Seller(personId, account.Id));
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Asesor creado para {Email}", email);
    }
}
