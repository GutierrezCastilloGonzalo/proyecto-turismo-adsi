using Correspondence.Domain.Entities;
using Setup.Domain.Repositories;

namespace Correspondence.Domain.Repositories;

public interface IEmailThreadRepository : IRepository<EmailThread>
{
    Task<EmailThread?> GetByIdAsync(Guid id, CancellationToken ct = default);
}
