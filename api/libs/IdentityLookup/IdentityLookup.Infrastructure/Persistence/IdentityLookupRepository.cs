using IdentityLookup.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace IdentityLookup.Infrastructure.Persistence;

public class IdentityLookupRepository<T>(DbContext context) : IIdentityLookupRepository<T>
    where T : class
{
    protected DbContext Context { get; } = context;

    public IQueryable<T> Query() => Context.Set<T>().AsQueryable();

    public void Add(T entity) => Context.Set<T>().Add(entity);

    public void Remove(T entity) => Context.Set<T>().Remove(entity);
}
