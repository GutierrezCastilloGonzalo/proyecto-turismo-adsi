using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Pagination;
using IdentityLookup.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace IdentityLookup.Infrastructure.Persistence;

public class IdentityLookupEntityRepository<T>(DbContext context)
    : IdentityLookupRepository<T>(context),
        IIdentityLookupEntityRepository<T>
    where T : IdentityLookupEntity
{
    protected virtual IQueryable<T> ApplyIncludes(IQueryable<T> query) => query;

    protected virtual IQueryable<T> ApplyListIncludes(IQueryable<T> query) => query;

    protected virtual IQueryable<T> ApplyTextSearch(IQueryable<T> query, string? search) => query;

    protected IQueryable<T> ActiveQuery() => Query().Where(e => e.IsActive);

    public virtual Task<T?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        ApplyIncludes(Query()).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
        PagedRequest request,
        Func<T, TResult> mapper,
        Func<IQueryable<T>, IQueryable<T>>? filter = null,
        CancellationToken ct = default
    )
    {
        var query = request.IncludeInactive ? Query() : ActiveQuery();
        query = ApplyListIncludes(query);
        query = ApplyTextSearch(query, request.Search);
        if (filter is not null)
            query = filter(query);

        query = query.AsNoTracking();
        var total = await query.CountAsync(ct);
        var page = Math.Max(request.Page, 1);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);
        return new PagedResponse<TResult>(items.Select(mapper).ToList(), total, page, size);
    }
}
