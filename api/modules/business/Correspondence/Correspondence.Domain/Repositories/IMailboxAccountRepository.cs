using Correspondence.Domain.Entities;
using Setup.Domain.Repositories;

namespace Correspondence.Domain.Repositories;

public interface IMailboxAccountRepository : IRepository<MailboxAccount>
{
    Task<MailboxAccount?> GetByAccountIdAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>Buzones activos, usados por el poller IMAP en cada tick.</summary>
    Task<List<MailboxAccount>> GetActiveMailboxesAsync(CancellationToken ct = default);
}
