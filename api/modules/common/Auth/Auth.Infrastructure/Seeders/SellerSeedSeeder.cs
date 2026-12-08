using System.Security.Cryptography;
using System.Text;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Auth.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Setup.Application.Seeders;

namespace Auth.Infrastructure.Seeders;

/// <summary>
/// Garantiza el rol Asesor con los permisos de venta y, si se configura, una cuenta demo con
/// ese rol. El rol solo se crea si no existe; los permisos base que falten se agregan sin quitar
/// nada (los ajustes manuales desde el admin no se pisan en el siguiente arranque).
/// </summary>
public sealed class SellerSeedSeeder(
    DbContext db,
    IPasswordHasher passwordHasher,
    IOptions<SellerSeedOptions> options,
    ILogger<SellerSeedSeeder> logger
) : IStartupSeeder
{
    public const string RoleName = "Asesor";
    private const string RoleDescription =
        "Cotiza y vende tours: reservas, clientes, pasajeros y abonos. Consulta la oferta sin editarla.";
    private const int MinPasswordLength = 6;

    /// <summary>
    /// Vender sin administrar catálogos. Los strings son los de PermissionsCatalog: se
    /// validan contra él al arrancar para que un permiso mal escrito falle en vez de perderse.
    /// </summary>
    private static readonly (string Resource, string Action)[] Permissions =
    [
        ("Booking", "ViewResource"),
        ("Booking", "Create"),
        ("Booking", "Update"),
        ("Booking", "ChangeStatus"),
        ("Booking", "ReverseStatus"),
        ("BookingItem", "ViewResource"),
        ("BookingItem", "Create"),
        ("BookingItem", "Update"),
        ("BookingItem", "Delete"),
        ("Customer", "ViewResource"),
        ("Customer", "Create"),
        ("Customer", "Update"),
        ("Passenger", "ViewResource"),
        ("Passenger", "Create"),
        ("Passenger", "Update"),
        ("Passenger", "Archive"),
        ("PassengerDocument", "ViewResource"),
        ("PassengerDocument", "Upload"),
        ("PaymentHolder", "ViewResource"),
        ("PaymentHolder", "Create"),
        ("PaymentHolder", "Update"),
        ("Payment", "ViewResource"),
        ("Payment", "Create"),
        ("Payment", "Update"),
        ("PurchaseOrder", "ViewResource"),
        ("PurchaseOrder", "Create"),
        ("PurchaseOrder", "Update"),
        ("PurchaseOrder", "ChangeStatus"),
        ("PurchaseOrder", "Cancel"),
        ("Person", "ViewResource"),
        ("Person", "Create"),
        ("Person", "Update"),
        ("Tour", "ViewResource"),
        ("TourTariff", "ViewResource"),
        ("Service", "ViewResource"),
        ("Recommendation", "ViewResource"),
        ("TourCategory", "ViewResource"),
        ("Destination", "ViewResource"),
        ("Tag", "ViewResource"),
        ("Currency", "ViewResource"),
        ("ExchangeRate", "ViewResource"),
        ("ItineraryCost", "ViewResource"),
        ("Language", "ViewResource"),
        ("ReversalReason", "ViewResource"),
        ("Seller", "ViewResource"),
        ("Incident", "ViewResource"),
        ("Incident", "Create"),
        ("Mailbox", "ManageOwn"),
    ];

    public string Name => "Auth.SellerSeed";

    // Después del Superadmin: comparte la tabla de roles y así el orden de ids es estable.
    public int Order => 11;

    public string ComputeHash()
    {
        var email = options.Value.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var pwd = options.Value.Password ?? string.Empty;
        var perms = string.Join(",", Permissions.Select(p => $"{p.Resource}:{p.Action}"));
        var raw =
            $"seller-seed:v3:{email}:{pwd}:{RoleName}:{perms}:{options.Value.Person.HashPart()}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        var role = await EnsureSellerRoleAsync(ct);
        await EnsureSellerAccountAsync(role, ct);
    }

    private async Task<AppRole> EnsureSellerRoleAsync(CancellationToken ct)
    {
        ValidateAgainstCatalog();

        var role = await db.Set<AppRole>().FirstOrDefaultAsync(r => r.Name == RoleName, ct);
        if (role is null)
        {
            role = new AppRole(RoleName, RoleDescription);
            db.Set<AppRole>().Add(role);
        }

        // Aditivo: agrega los permisos base que falten sin quitar nada (los ajustes manuales
        // desde el admin se conservan). GrantPermission ya es idempotente en memoria; el
        // diff contra BD evita violar la PK con filas existentes.
        var granted = await db.Set<RolePermission>()
            .Where(rp => rp.RoleId == role.Id)
            .Select(rp => rp.Resource + ":" + rp.Action)
            .ToListAsync(ct);
        var missing = Permissions
            .Where(p => !granted.Contains($"{p.Resource}:{p.Action}"))
            .ToList();
        foreach (var (resource, action) in missing)
            role.GrantPermission(resource, action);

        await db.SaveChangesAsync(ct);
        if (missing.Count > 0)
            logger.LogInformation(
                "Rol {Role}: {Count} permisos base agregados ({Missing})",
                RoleName,
                missing.Count,
                string.Join(", ", missing.Select(p => $"{p.Resource}:{p.Action}"))
            );
        return role;
    }

    private static void ValidateAgainstCatalog()
    {
        var unknown = Permissions
            .Where(p =>
                !PermissionsCatalog.AllResources.Any(r =>
                    r.Resource == p.Resource && r.Actions.Any(a => a.Action == p.Action)
                )
            )
            .Select(p => $"{p.Resource}:{p.Action}")
            .ToList();
        if (unknown.Count > 0)
            throw new InvalidOperationException(
                $"SellerSeed: permisos fuera del catálogo: {string.Join(", ", unknown)}"
            );
    }

    private async Task EnsureSellerAccountAsync(AppRole role, CancellationToken ct)
    {
        var email = options.Value.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
        {
            logger.LogInformation(
                "SellerSeed:Email vacío; solo se garantiza el rol {Role}",
                RoleName
            );
            return;
        }

        var account = await db.Set<Account>()
            .FirstOrDefaultAsync(a => a.Email == email && a.IsActive, ct);

        if (account is null)
        {
            var password = options.Value.Password;
            if (string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength)
            {
                logger.LogWarning(
                    "SellerSeed:Email={Email} sin Password válida (≥{Min} chars); cuenta no creada",
                    email,
                    MinPasswordLength
                );
                return;
            }

            account = new Account(email, "pending");
            account.SetPasswordHash(passwordHasher.Hash(account, password));
            account.ClearMustChangePassword();
            account.MarkAsSystemSeed();
            account.ResetFailedLogin();
            db.Set<Account>().Add(account);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Cuenta demo de asesor creada para {Email}", email);
        }
        else
        {
            var password = options.Value.Password;
            if (!string.IsNullOrWhiteSpace(password) && password.Length >= MinPasswordLength)
            {
                account.SetPasswordHash(passwordHasher.Hash(account, password));
            }
            account.ClearMustChangePassword();
            account.MarkAsSystemSeed();
            account.ResetFailedLogin();
            await db.SaveChangesAsync(ct);
        }

        var linked = await db.Set<AccountRole>()
            .AnyAsync(ar => ar.AccountId == account.Id && ar.RoleId == role.Id, ct);
        if (!linked)
        {
            db.Set<AccountRole>().Add(new AccountRole(account.Id, role.Id));
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Rol {Role} asignado a {Email}", RoleName, email);
        }

        await SeedPersonLinker.EnsureAsync(db, account, options.Value.Person, logger, ct);
    }
}
