using Setup.Domain.Events;

namespace Storage.Domain.Events;

/// <summary>
/// Se borró una entidad <see cref="IFileStorable"/> y sus blobs quedaron huérfanos en el storage
/// externo. Lleva sólo las claves (strings) porque un mensaje de outbox tiene que sobrevivir un
/// round-trip por <c>System.Text.Json</c>.
/// <para>
/// Es <see cref="IOutboxContract"/> y no un post-commit en memoria a propósito: borrar un blob es un
/// efecto <b>irreversible</b> contra un sistema externo. Persistir la intención en la MISMA
/// transacción que el borrado da dos garantías que el camino ingenuo no tiene: si la transacción
/// revierte, el archivo sigue ahí; y si el proceso muere después del commit, el
/// <c>OutboxBatchProcessor</c> reintenta.
/// </para>
/// <para>
/// La entrega es at-least-once, así que el handler tiene que ser idempotente — lo es:
/// <c>DeleteIfExistsAsync</c> sobre una clave ya borrada es un no-op.
/// </para>
/// <para>
/// <see cref="DeduplicationKey"/> va en null a propósito: dos borrados distintos pueden compartir
/// claves y ninguno debe suprimir al otro; la idempotencia la da el handler, no el dedupe.
/// </para>
/// </summary>
public sealed record OrphanedFilesEvent(IReadOnlyList<string> Keys) : DomainEvent, IOutboxContract
{
    /// <summary>
    /// Tipo estable: es la clave con la que <c>OutboxBatchProcessor</c> busca el
    /// <c>IOutboxMessageHandler</c>. Cambiarlo deja los mensajes ya persistidos sin handler.
    /// </summary>
    public const string Type = "storage.orphaned-files";

    public string OutboxType => Type;

    public string? DeduplicationKey => null;
}
