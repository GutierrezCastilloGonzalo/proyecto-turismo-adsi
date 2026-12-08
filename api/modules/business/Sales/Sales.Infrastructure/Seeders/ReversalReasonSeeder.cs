using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sales.Domain.Entities;
using Setup.Application.Seeders;

namespace Sales.Infrastructure.Seeders;

/// <summary>
/// Catálogo inicial de motivos de reversión/revivido. Idempotente por nombre: si un motivo ya
/// existe (activo o no) no lo toca, para no pisar ediciones del negocio.
/// </summary>
public sealed class ReversalReasonSeeder(DbContext db, ILogger<ReversalReasonSeeder> logger)
    : IStartupSeeder
{
    private static readonly string[] Defaults =
    [
        "Error del asesor",
        "Cliente se arrepintió",
        "Reserva duplicada",
        "Datos incorrectos",
        "Reactivación comercial",
        "Otro",
    ];

    public string Name => "Sales.ReversalReasons";

    public int Order => 13;

    public string ComputeHash() =>
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes($"reversal-reasons:v1:{string.Join('|', Defaults)}")
            )
        );

    public async Task SeedAsync(CancellationToken ct)
    {
        var existing = await db.Set<ReversalReason>()
            .Where(x => Defaults.Contains(x.Name))
            .Select(x => x.Name)
            .ToListAsync(ct);

        var missing = Defaults.Where(n => !existing.Contains(n)).ToList();
        if (missing.Count == 0)
            return;

        foreach (var name in missing)
            db.Set<ReversalReason>().Add(new ReversalReason(name));

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Motivos de reversión creados: {Count}", missing.Count);
    }
}
