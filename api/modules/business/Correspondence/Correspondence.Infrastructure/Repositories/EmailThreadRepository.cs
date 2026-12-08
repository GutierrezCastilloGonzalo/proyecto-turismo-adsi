using Correspondence.Domain.Entities;
using Correspondence.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Persistence;

namespace Correspondence.Infrastructure.Repositories;

public sealed class EmailThreadRepository(DbContext context)
    : Repository<EmailThread>(context),
        IEmailThreadRepository
{
    public Task<EmailThread?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Context.Set<EmailThread>().FirstOrDefaultAsync(x => x.IsActive && x.Id == id, ct);
}
