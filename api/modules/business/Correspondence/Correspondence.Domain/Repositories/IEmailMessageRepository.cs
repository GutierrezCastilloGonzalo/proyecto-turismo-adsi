using Correspondence.Domain.Entities;
using Setup.Domain.Repositories;

namespace Correspondence.Domain.Repositories;

public interface IEmailMessageRepository : IRepository<EmailMessage>
{
    Task<EmailMessage?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Idempotencia del poller: evita duplicar un mensaje ya sincronizado.</summary>
    Task<bool> ExistsByProviderMessageIdAsync(
        Guid mailboxAccountId,
        string providerMessageId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Resuelve a qué hilo pertenece un mensaje nuevo: busca si alguno de sus ancestros
    /// (In-Reply-To/References) ya es un mensaje conocido en este buzón, y devuelve su hilo.
    /// </summary>
    Task<Guid?> FindThreadIdByAnyProviderMessageIdAsync(
        Guid mailboxAccountId,
        IReadOnlyCollection<string> candidateProviderMessageIds,
        CancellationToken ct = default
    );

    /// <summary>Último mensaje del hilo (por fecha), para armar In-Reply-To/References al responder.</summary>
    Task<EmailMessage?> GetLastInThreadAsync(Guid threadId, CancellationToken ct = default);
}
