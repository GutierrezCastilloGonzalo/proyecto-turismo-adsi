namespace Setup.Application.Sync;

/// <summary>
/// Lock exclusivo por nombre, atado a la transacción de la request actual (se libera solo al
/// hacer commit o rollback — no hace falta un "unlock" explícito). Evita que dos sync corran en
/// simultáneo para la misma clave (p. ej. "currency-catalog-sync").
/// </summary>
public interface IDistributedSyncLock
{
    /// <summary>No bloquea: si el lock ya está tomado por otra transacción, devuelve false al toque.</summary>
    Task<bool> TryAcquireAsync(string lockName, CancellationToken ct = default);
}
