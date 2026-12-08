using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Pagination;

namespace IdentityLookup.Domain.Repositories;

public interface IIdentityLookupRepository<T>
    where T : class
{
    IQueryable<T> Query();
    void Add(T entity);
    void Remove(T entity);
}

public interface IIdentityLookupEntityRepository<T> : IIdentityLookupRepository<T>
    where T : IdentityLookupEntity
{
    Task<T?> FindByIdAsync(Guid id, CancellationToken ct = default);

    Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
        PagedRequest request,
        Func<T, TResult> mapper,
        Func<IQueryable<T>, IQueryable<T>>? filter = null,
        CancellationToken ct = default
    );
}
