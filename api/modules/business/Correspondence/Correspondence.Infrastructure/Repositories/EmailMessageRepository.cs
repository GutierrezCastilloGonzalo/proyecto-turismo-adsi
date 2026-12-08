using Correspondence.Domain.Entities;
using Correspondence.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Persistence;

namespace Correspondence.Infrastructure.Repositories;

public sealed class EmailMessageRepository(DbContext context)
    : Repository<EmailMessage>(context),
        IEmailMessageRepository
{
    public Task<EmailMessage?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Context.Set<EmailMessage>().FirstOrDefaultAsync(x => x.IsActive && x.Id == id, ct);

    public Task<bool> ExistsByProviderMessageIdAsync(
        Guid mailboxAccountId,
        string providerMessageId,
        CancellationToken ct = default
    ) =>
        Context
            .Set<EmailMessage>()
            .AnyAsync(
                x =>
                    x.MailboxAccountId == mailboxAccountId
                    && x.ProviderMessageId == providerMessageId,
                ct
            );

    public Task<Guid?> FindThreadIdByAnyProviderMessageIdAsync(
        Guid mailboxAccountId,
        IReadOnlyCollection<string> candidateProviderMessageIds,
        CancellationToken ct = default
    ) =>
        Context
            .Set<EmailMessage>()
            .Where(x =>
                x.MailboxAccountId == mailboxAccountId
                && x.ProviderMessageId != null
                && candidateProviderMessageIds.Contains(x.ProviderMessageId)
            )
            .Select(x => (Guid?)x.ThreadId)
            .FirstOrDefaultAsync(ct);

    public Task<EmailMessage?> GetLastInThreadAsync(
        Guid threadId,
        CancellationToken ct = default
    ) =>
        Context
            .Set<EmailMessage>()
            .Where(x => x.ThreadId == threadId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
}
