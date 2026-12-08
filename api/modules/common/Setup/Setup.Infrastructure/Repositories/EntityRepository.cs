using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Pagination;
using Setup.Domain.Entities;
using Setup.Domain.Pagination;
using Setup.Domain.Repositories;
using Setup.Infrastructure.Persistence;

namespace Setup.Infrastructure.Repositories;

public class EntityRepository<T>(DbContext context) : Repository<T>(context), IEntityRepository<T>
    where T : BaseEntity
{
    /// <summary>
    /// Grafo para <see cref="FindByIdAsync"/> / detalle. Override en repos de agregado.
    /// </summary>
    protected virtual IQueryable<T> ApplyIncludes(IQueryable<T> query) => query;

    /// <summary>
    /// Grafo para <see cref="FindManyAsync"/> / <see cref="FindManyPagedAsync"/>.
    /// Por defecto vacío: los listados no arrastran el grafo de detalle.
    /// Override solo si el DTO de lista necesita navegaciones concretas.
    /// </summary>
    protected virtual IQueryable<T> ApplyListIncludes(IQueryable<T> query) => query;

    protected virtual Expression<Func<T, string?>>[] SearchProperties => [];

    protected virtual IQueryable<T> ApplyTextSearch(IQueryable<T> query, string? search) =>
        query.ApplySearch(search, SearchProperties);

    protected virtual Dictionary<string, Expression<Func<T, object?>>> SortFields =>
        new() { ["isActive"] = e => e.IsActive, ["createdAt"] = e => e.CreatedAt };

    protected virtual string DefaultSortField => "createdAt";
    protected virtual SortDirection DefaultSortDirection => SortDirection.Desc;

    public virtual Task<T?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        ApplyIncludes(Query()).FirstOrDefaultAsync(e => e.Id == id, ct);

    public virtual Task<T?> FindByIdUnfilteredAsync(Guid id, CancellationToken ct = default) =>
        ApplyIncludes(Query().IgnoreQueryFilters()).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<List<TResult>> FindManyAsync<TResult>(
        FilterRequest request,
        Func<T, TResult> mapper,
        Func<IQueryable<T>, IQueryable<T>>? filter = null,
        CancellationToken ct = default
    )
    {
        var query = BuildBaseQuery(request, filter).AsNoTracking();
        query = ApplySortingInternal(query, request);

        var items = await query.ToListAsync(ct);
        return items.Select(mapper).ToList();
    }

    protected virtual IQueryable<T> ApplyDateRangeFilter(
        IQueryable<T> query,
        DateTimeOffset? dateFrom,
        DateTimeOffset? dateTo
    ) => query.ApplyDateRange(dateFrom, dateTo, e => e.CreatedAt);

    public Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
        PagedRequest request,
        Func<T, TResult> mapper,
        Func<IQueryable<T>, IQueryable<T>>? filter = null,
        CancellationToken ct = default
    )
    {
        var query = ApplyDateRangeFilter(
            BuildBaseQuery(request, filter).AsNoTracking(),
            request.DateFrom,
            request.DateTo
        );
        query = ApplySortingInternal(query, request);

        if (request.PreselectedIds is { Count: > 0 })
            return query.ToPagedResponseAsync(request, e => e.Id, mapper, ct);

        return query.ToPagedResponseAsync(request, mapper, ct);
    }

    private IQueryable<T> BuildBaseQuery(
        FilterRequest request,
        Func<IQueryable<T>, IQueryable<T>>? filter
    )
    {
        var query = request.ShouldIgnoreInactiveQueryFilter()
            ? ApplyListIncludes(Query().IgnoreQueryFilters())
            : ApplyListIncludes(Query());

        query = query.ApplyIdFilter(request, e => e.Id);
        query = ApplyTextSearch(query, request.Search);
        query = query.ApplyBaseEntityActiveFilter(request);

        if (filter is not null)
            query = filter(query);

        return query;
    }

    protected virtual IQueryable<T> ApplySortingForRequest(
        IQueryable<T> query,
        FilterRequest request
    )
    {
        var criteria = request.GetSortCriteria();
        if (criteria.Count > 0)
        {
            var (field, direction) = criteria[0];
            if (field.Equals("isActive", StringComparison.OrdinalIgnoreCase))
            {
                var expanded = new List<(string Field, SortDirection Direction)>
                {
                    ("isActive", direction),
                    ("createdAt", SortDirection.Desc),
                };
                return query.ApplySorting(
                    expanded,
                    SortFields,
                    DefaultSortField,
                    DefaultSortDirection
                );
            }
        }

        return query.ApplySorting(criteria, SortFields, DefaultSortField, DefaultSortDirection);
    }

    private IQueryable<T> ApplySortingInternal(IQueryable<T> query, FilterRequest request) =>
        ApplySortingForRequest(query, request);
}
