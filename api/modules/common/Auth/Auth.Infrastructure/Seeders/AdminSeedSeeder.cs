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
/// Seeder modular que garantiza el rol Superadmin y la cuenta inicial de sistema.
/// </summary>
public sealed class AdminSeedSeeder(
    DbContext db,
    IPasswordHasher passwordHasher,
    IOptions<AdminSeedOptions> options,
    ILogger<AdminSeedSeeder> logger
) : IStartupSeeder
{
    private const int MinPasswordLength = 6;

    public string Name => "Auth.AdminSeed";
    public int Order => 10;

    public string ComputeHash()
    {
        var email = options.Value.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var pwd = options.Value.Password ?? string.Empty;
        var raw =
            $"admin-seed:v2:{email}:{pwd}:{AppRole.AdminRoleName}:{options.Value.Person.HashPart()}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        var adminRole = await EnsureAdminRoleAsync(ct);
        var adminAccount = await EnsureAdminAccountAsync(adminRole, ct);

        if (adminAccount is not null)
        {
            await SeedPersonLinker.EnsureAsync(db, adminAccount, options.Value.Person, logger, ct);
            await EnsureAdminSessionAsync(adminAccount, ct);
        }
    }

    private async Task<AppRole> EnsureAdminRoleAsync(CancellationToken ct)
    {
        var adminRole = await db.Set<AppRole>()
            .FirstOrDefaultAsync(r => r.Name == AppRole.AdminRoleName, ct);

        if (adminRole is not null)
            return adminRole;

        adminRole = new AppRole(AppRole.AdminRoleName, "Acceso total al sistema");
        db.Set<AppRole>().Add(adminRole);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Rol {Role} creado", AppRole.AdminRoleName);
        return adminRole;
    }

    private async Task<Account?> EnsureAdminAccountAsync(AppRole adminRole, CancellationToken ct)
    {
        var email = options.Value.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
        {
            logger.LogInformation("AdminSeed:Email vacío; no se crea ni asigna cuenta Superadmin");
            return null;
        }

        var account = await db.Set<Account>()
            .Include(a => a.Sessions)
            .FirstOrDefaultAsync(a => a.Email == email && a.IsActive, ct);

        if (account is null)
        {
            var password = options.Value.Password;
            if (string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength)
            {
                logger.LogWarning(
                    "AdminSeed:Email={Email} sin Password válida (≥{Min} chars); Superadmin no creado",
                    email,
                    MinPasswordLength
                );
                return null;
            }

            account = new Account(email, "pending");
            account.SetPasswordHash(passwordHasher.Hash(account, password));
            account.ClearMustChangePassword();
            account.MarkAsSystemSeed();
            db.Set<Account>().Add(account);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Cuenta Superadmin de sistema creada para {Email}", email);
        }
        else if (!account.IsSystemSeed)
        {
            account.MarkAsSystemSeed();
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Cuenta {Email} marcada como IsSystemSeed", email);
        }

        var linked = await db.Set<AccountRole>()
            .AnyAsync(ar => ar.AccountId == account.Id && ar.RoleId == adminRole.Id, ct);
        if (!linked)
        {
            db.Set<AccountRole>().Add(new AccountRole(account.Id, adminRole.Id));
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Rol {Role} asignado a {Email}", AppRole.AdminRoleName, email);
        }

        return account;
    }

    private async Task EnsureAdminSessionAsync(Account account, CancellationToken ct)
    {
        var hasActiveSession = await db.Set<Session>()
            .AnyAsync(
                s =>
                    s.AccountId == account.Id
                    && s.IsActive
                    && s.RevokedAt == null
                    && s.ExpiresAt > DateTimeOffset.UtcNow,
                ct
            );

        if (hasActiveSession)
            return;

        var session = account.StartSession(
            "127.0.0.1",
            "System Seed Initialization",
            TimeSpan.FromDays(30),
            true
        );

        await db.SaveChangesAsync(ct);
        logger.LogInformation(
            "Sesión activa por defecto iniciada para Superadmin (SessionId={SessionId})",
            session.Id
        );
    }
}
