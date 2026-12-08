using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Setup.Application.Sync;

namespace Setup.Infrastructure.Sync;

/// <summary>
/// pg_try_advisory_xact_lock: no bloqueante, atado a la transacción actual — se libera solo al
/// hacer commit/rollback, sin necesidad de un unlock explícito ni de manejar afinidad de conexión
/// pooled (a diferencia del lock a nivel de sesión).
/// </summary>
public sealed class PostgresDistributedSyncLock(DbContext db) : IDistributedSyncLock
{
    public async Task<bool> TryAcquireAsync(string lockName, CancellationToken ct = default)
    {
        var key = StableHash(lockName);

        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(ct);

        await using var command = connection.CreateCommand();
        if (db.Database.CurrentTransaction is not null)
            command.Transaction = db.Database.CurrentTransaction.GetDbTransaction();

        command.CommandText = "SELECT pg_try_advisory_xact_lock(@key);";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "key";
        parameter.Value = key;
        command.Parameters.Add(parameter);

        var result = await command.ExecuteScalarAsync(ct);
        return result is bool acquired && acquired;
    }

    /// <summary>FNV-1a 64-bit — string.GetHashCode() no es estable entre procesos/runs.</summary>
    private static long StableHash(string value)
    {
        const ulong offsetBasis = 14695981039346656037;
        const ulong prime = 1099511628211;

        var hash = offsetBasis;
        foreach (var b in System.Text.Encoding.UTF8.GetBytes(value))
        {
            hash ^= b;
            hash *= prime;
        }

        return unchecked((long)hash);
    }
}
