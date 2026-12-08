using IdentityLookup.Application;
using Microsoft.EntityFrameworkCore;

namespace IdentityLookup.Infrastructure.Persistence;

public sealed class EfIdentityLookupUnitOfWork(DbContext db) : IIdentityLookupUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
