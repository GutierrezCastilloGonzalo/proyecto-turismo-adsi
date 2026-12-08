using Setup.Domain.Entities;
using Setup.Domain.Pagination;

namespace Setup.Domain.Repositories;

public interface IEntityRepository<T> : IRepository<T>
    where T : BaseEntity
{
    Task<T?> FindByIdAsync(Guid id, CancellationToken ct = default);

    Task<T?> FindByIdUnfilteredAsync(Guid id, CancellationToken ct = default);

    Task<List<TResult>> FindManyAsync<TResult>(
        FilterRequest request,
        Func<T, TResult> mapper,
        Func<IQueryable<T>, IQueryable<T>>? filter = null,
        CancellationToken ct = default
    );

    Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
        PagedRequest request,
        Func<T, TResult> mapper,
        Func<IQueryable<T>, IQueryable<T>>? filter = null,
        CancellationToken ct = default
    );
}
