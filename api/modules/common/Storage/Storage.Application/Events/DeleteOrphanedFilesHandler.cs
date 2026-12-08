using System.Text.Json;
using Microsoft.Extensions.Logging;
using Setup.Application.Outbox;
using Storage.Abstractions;
using Storage.Domain.Events;

namespace Storage.Application.Events;

/// <summary>
/// Borra del storage externo los blobs que quedaron huérfanos. Lo dispara
/// <c>OutboxBatchProcessor</c> después del commit, con reintento hasta agotar los intentos.
/// <para>
/// Es <see cref="IOutboxMessageHandler"/> y no un <c>INotificationHandler</c> de MediatR porque el
/// outbox de este repo despacha por la string <see cref="MessageType"/>, no publicando el evento:
/// un handler de MediatR no se descubriría nunca y el mensaje quedaría marcado <c>Succeeded</c> sin
/// haber borrado nada.
/// </para>
/// <para>
/// Idempotente por construcción, que es lo que exige la entrega at-least-once del outbox:
/// <c>DeleteIfExistsAsync</c> sobre una clave ya borrada no hace nada y no tira. Si UNA clave falla
/// se propaga la excepción para que el outbox reintente el mensaje completo; las que ya se borraron
/// vuelven a ser no-ops.
/// </para>
/// </summary>
public sealed class DeleteOrphanedFilesHandler(
    IStorageService storage,
    ILogger<DeleteOrphanedFilesHandler> logger
) : IOutboxMessageHandler
{
    public string MessageType => OrphanedFilesEvent.Type;

    public async Task HandleAsync(string payloadJson, CancellationToken ct)
    {
        var message = JsonSerializer.Deserialize<OrphanedFilesEvent>(payloadJson);
        if (message is null || message.Keys.Count == 0)
            return;

        foreach (var key in message.Keys)
            await storage.DeleteIfExistsAsync(key, ct);

        logger.LogInformation(
            "Limpieza de huérfanos: {Count} archivo(s) borrados del storage",
            message.Keys.Count
        );
    }
}
