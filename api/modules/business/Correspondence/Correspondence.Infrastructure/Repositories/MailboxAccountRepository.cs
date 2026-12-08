using Correspondence.Domain.Entities;
using Correspondence.Domain.Enums;
using Correspondence.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Persistence;

namespace Correspondence.Infrastructure.Repositories;

public sealed class MailboxAccountRepository(DbContext context)
    : Repository<MailboxAccount>(context),
        IMailboxAccountRepository
{
    public Task<MailboxAccount?> GetByAccountIdAsync(
        Guid accountId,
        CancellationToken ct = default
    ) =>
        Context
            .Set<MailboxAccount>()
            .FirstOrDefaultAsync(x => x.IsActive && x.AccountId == accountId, ct);

    public Task<List<MailboxAccount>> GetActiveMailboxesAsync(CancellationToken ct = default) =>
        Context
            .Set<MailboxAccount>()
            .Where(x => x.IsActive && x.Status == MailboxStatus.Active)
            .ToListAsync(ct);
}
