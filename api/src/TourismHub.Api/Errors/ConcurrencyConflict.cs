using Npgsql;

namespace TourismHub.Api.Errors;

/// <summary>
/// Aborts de concurrencia de Postgres: deadlock (40P01) o falla de serialización (40001). Postgres
/// cancela una de las dos transacciones; reintentar la operación funciona. Pueden llegar sueltos
/// (<c>ExecuteSqlAsync</c>, p. ej. los locks de fila de Purchases) o envueltos en un
/// <c>DbUpdateException</c> (<c>SaveChanges</c>). Caso conocido: un comando de Sales que borra
/// costos y actualiza la reserva en el mismo guardado contra una generación de compras en curso.
/// </summary>
public static class ConcurrencyConflict
{
    public const string Title = "Operación simultánea";

    public const string Detail =
        "Otra operación modificó estos datos al mismo tiempo. Intenta de nuevo.";

    public static bool IsConcurrencyAbort(Exception exception) =>
        (exception as PostgresException ?? exception.InnerException as PostgresException)
            is {
                SqlState: PostgresErrorCodes.DeadlockDetected
                    or PostgresErrorCodes.SerializationFailure
            };
}
