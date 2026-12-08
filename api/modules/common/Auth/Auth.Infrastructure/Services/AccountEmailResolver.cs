using Auth.Domain.Entities;
using Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace Auth.Infrastructure;

public sealed class AccountEmailResolver(IUnitOfWork uow) : IAccountEmailResolver
{
    public async Task<IReadOnlyList<string>> ResolveEmailsAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken ct = default
    )
    {
        return await uow.Query<Account>()
            .Where(a => accountIds.Contains(a.Id) && a.Email != null)
            .Select(a => a.Email!)
            .ToListAsync(ct);
    }
}
