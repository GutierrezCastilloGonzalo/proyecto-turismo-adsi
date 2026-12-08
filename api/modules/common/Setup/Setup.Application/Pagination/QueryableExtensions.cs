using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Entities;
using Setup.Domain.Pagination;

namespace Setup.Application.Pagination;

public static class QueryableExtensions
{
    /// <summary>
    /// Filtro IsActive tras IgnoreQueryFilters (incluye PreselectedIds inactivos).
    /// </summary>
    public static IQueryable<T> ApplyBaseEntityActiveFilter<T>(
        this IQueryable<T> query,
        FilterRequest request
    )
        where T : BaseEntity
    {
        var preselectedIds = request.PreselectedIds;
        var hasPreselected = preselectedIds is { Count: > 0 };

        if (request.IncludeInactive && request.IsActive is null)
            return query;

        if (request.IsActive is bool isActive)
        {
            return hasPreselected
                ? query.Where(e => e.IsActive == isActive || preselectedIds!.Contains(e.Id))
                : query.Where(e => e.IsActive == isActive);
        }

        return hasPreselected
            ? query.Where(e => e.IsActive || preselectedIds!.Contains(e.Id))
            : query.Where(e => e.IsActive);
    }

    /// <summary>Filtra por Id o Ids del FilterRequest.</summary>
    public static IQueryable<T> ApplyIdFilter<T>(
        this IQueryable<T> query,
        FilterRequest request,
        Expression<Func<T, Guid>> idSelector
    )
        where T : class
    {
        if (request.Id.HasValue)
        {
            var param = idSelector.Parameters[0];
            var equals = Expression.Equal(idSelector.Body, Expression.Constant(request.Id.Value));
            query = query.Where(Expression.Lambda<Func<T, bool>>(equals, param));
        }
        else if (request.Ids is { Count: > 0 })
        {
            var param = idSelector.Parameters[0];
            var containsCall = BuildContainsExpression(request.Ids, idSelector.Body);
            query = query.Where(Expression.Lambda<Func<T, bool>>(containsCall, param));
        }

        if (request.ExcludeIds is { Count: > 0 })
        {
            var param = idSelector.Parameters[0];
            var excluded = BuildContainsExpression(request.ExcludeIds, idSelector.Body);
            query = query.Where(Expression.Lambda<Func<T, bool>>(Expression.Not(excluded), param));
        }

        return query;
    }

    /// <summary>
    /// Búsqueda por texto en una o más propiedades string
    /// (WHERE prop1.ToLower().Contains(term) OR ...).
    /// </summary>
    public static IQueryable<T> ApplySearch<T>(
        this IQueryable<T> query,
        string? search,
        params Expression<Func<T, string?>>[] properties
    )
        where T : class
    {
        if (string.IsNullOrWhiteSpace(search) || properties.Length == 0)
            return query;

        var term = search.Trim().ToLowerInvariant();
        var parameter = Expression.Parameter(typeof(T), "e");
        var containsMethod = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
        var toLowerMethod = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;
        var termExpression = Expression.Constant(term);

        Expression? combined = null;

        foreach (var property in properties)
        {
            var propertyBody = ReplaceParameter(property.Body, property.Parameters[0], parameter);
            var nullCheck = Expression.NotEqual(
                propertyBody,
                Expression.Constant(null, typeof(string))
            );
            var toLowerCall = Expression.Call(propertyBody, toLowerMethod);
            var containsCall = Expression.Call(toLowerCall, containsMethod, termExpression);
            var safeContains = Expression.AndAlso(nullCheck, containsCall);
            combined = combined is null ? safeContains : Expression.OrElse(combined, safeContains);
        }

        return query.Where(Expression.Lambda<Func<T, bool>>(combined!, parameter));
    }

    public static IQueryable<T> ApplyDateRange<T>(
        this IQueryable<T> query,
        DateTimeOffset? dateFrom,
        DateTimeOffset? dateTo,
        Expression<Func<T, DateTimeOffset>> dateProperty
    )
        where T : class
    {
        if (dateFrom is null && dateTo is null)
            return query;

        var parameter = dateProperty.Parameters[0];
        var propertyBody = dateProperty.Body;

        if (dateFrom.HasValue)
        {
            var fromExpr = Expression.GreaterThanOrEqual(
                propertyBody,
                Expression.Constant(dateFrom.Value)
            );
            query = query.Where(Expression.Lambda<Func<T, bool>>(fromExpr, parameter));
        }

        if (dateTo.HasValue)
        {
            var toExpr = Expression.LessThanOrEqual(
                propertyBody,
                Expression.Constant(dateTo.Value)
            );
            query = query.Where(Expression.Lambda<Func<T, bool>>(toExpr, parameter));
        }

        return query;
    }

    /// <summary>
    /// Orden dinámico por nombre de propiedad (case-insensitive).
    /// Si sortBy es null o la propiedad no existe, no altera la query.
    /// </summary>
    public static IQueryable<T> ApplySorting<T>(
        this IQueryable<T> query,
        string? sortBy,
        SortDirection sortDir
    )
        where T : class
    {
        if (string.IsNullOrWhiteSpace(sortBy))
            return query;

        var property = typeof(T)
            .GetProperties()
            .FirstOrDefault(p => p.Name.Equals(sortBy.Trim(), StringComparison.OrdinalIgnoreCase));

        if (property is null)
            return query;

        var parameter = Expression.Parameter(typeof(T), "e");
        var propertyAccess = Expression.Property(parameter, property);
        var lambda = Expression.Lambda(propertyAccess, parameter);
        var methodName = sortDir == SortDirection.Desc ? "OrderByDescending" : "OrderBy";

        var resultExpression = Expression.Call(
            typeof(Queryable),
            methodName,
            [typeof(T), property.PropertyType],
            query.Expression,
            Expression.Quote(lambda)
        );

        return query.Provider.CreateQuery<T>(resultExpression);
    }

    /// <summary>
    /// Orden con whitelist de campos. Si sortBy vacío o inválido, usa defaultField/defaultDirection.
    /// </summary>
    public static IQueryable<T> ApplySorting<T>(
        this IQueryable<T> query,
        string? sortBy,
        SortDirection sortDir,
        Dictionary<string, Expression<Func<T, object?>>> sortFields,
        string defaultField,
        SortDirection defaultDirection
    )
        where T : class
    {
        if (string.IsNullOrWhiteSpace(sortBy))
            return query.ApplySorting([], sortFields, defaultField, defaultDirection);

        return query.ApplySorting(
            [(sortBy.Trim(), sortDir)],
            sortFields,
            defaultField,
            defaultDirection
        );
    }

    /// <summary>
    /// Orden por uno o más campos (ThenBy). Solo claves presentes en <paramref name="sortFields"/>.
    /// Si ningún criterio es válido, usa defaultField/defaultDirection.
    /// </summary>
    public static IQueryable<T> ApplySorting<T>(
        this IQueryable<T> query,
        IReadOnlyList<(string Field, SortDirection Direction)> criteria,
        Dictionary<string, Expression<Func<T, object?>>> sortFields,
        string defaultField,
        SortDirection defaultDirection
    )
        where T : class
    {
        static bool TryGetSelector(
            string field,
            Dictionary<string, Expression<Func<T, object?>>> dict,
            out Expression<Func<T, object?>> selector
        )
        {
            foreach (var kv in dict)
            {
                if (kv.Key.Equals(field.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    selector = kv.Value;
                    return true;
                }
            }

            selector = null!;
            return false;
        }

        IOrderedQueryable<T>? ordered = null;

        foreach (var (field, direction) in criteria)
        {
            if (!TryGetSelector(field, sortFields, out var keySelector))
                continue;

            if (ordered is null)
            {
                ordered =
                    direction == SortDirection.Desc
                        ? query.OrderByDescending(keySelector)
                        : query.OrderBy(keySelector);
            }
            else
            {
                ordered =
                    direction == SortDirection.Desc
                        ? ordered.ThenByDescending(keySelector)
                        : ordered.ThenBy(keySelector);
            }
        }

        if (ordered is not null)
            return ordered;

        if (!TryGetSelector(defaultField, sortFields, out var defSelector))
            throw new ArgumentException(
                $"Default sort field '{defaultField}' is not defined in sortFields.",
                nameof(defaultField)
            );

        return defaultDirection == SortDirection.Desc
            ? query.OrderByDescending(defSelector)
            : query.OrderBy(defSelector);
    }

    /// <summary>Count + OFFSET/LIMIT + mapper. Dos queries (presupuesto del template).</summary>
    public static async Task<PagedResponse<TResult>> ToPagedResponseAsync<T, TResult>(
        this IQueryable<T> query,
        PagedRequest request,
        Func<T, TResult> mapper,
        CancellationToken ct = default
    )
        where T : class
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, PaginationLimits.MaxPageSize);
        var total = await query.CountAsync(ct);

        query = ApplyDefaultRecentFirst(query);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResponse<TResult>
        {
            Items = items.Select(mapper).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            HasNext = page < totalPages,
            HasPrevious = page > 1,
        };
    }

    /// <summary>
    /// Igual que el overload simple, con soporte de PreselectedIds
    /// (ítems fijos al inicio de la página 1).
    /// </summary>
    public static async Task<PagedResponse<TResult>> ToPagedResponseAsync<T, TResult>(
        this IQueryable<T> query,
        PagedRequest request,
        Expression<Func<T, Guid>> idSelector,
        Func<T, TResult> mapper,
        CancellationToken ct = default
    )
        where T : class
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, PaginationLimits.MaxPageSize);
        var total = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        query = ApplyDefaultRecentFirst(query);

        List<T> items;
        var preselectedIds = request.PreselectedIds;

        if (preselectedIds is { Count: > 0 })
        {
            var param = idSelector.Parameters[0];
            var containsExpr = BuildContainsExpression(preselectedIds, idSelector.Body);
            var inPreselected = Expression.Lambda<Func<T, bool>>(containsExpr, param);
            var notInPreselected = Expression.Lambda<Func<T, bool>>(
                Expression.Not(containsExpr),
                param
            );

            if (page == 1)
            {
                var preselected = await query.Where(inPreselected).ToListAsync(ct);
                var remainingSlots = pageSize - preselected.Count;
                var others =
                    remainingSlots > 0
                        ? await query.Where(notInPreselected).Take(remainingSlots).ToListAsync(ct)
                        : [];
                items = [.. preselected, .. others];
            }
            else
            {
                var preselectedCount = await query.Where(inPreselected).CountAsync(ct);
                var regularSkip = (page - 1) * pageSize - preselectedCount;
                items = await query
                    .Where(notInPreselected)
                    .Skip(Math.Max(0, regularSkip))
                    .Take(pageSize)
                    .ToListAsync(ct);
            }
        }
        else
        {
            items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        }

        return new PagedResponse<TResult>
        {
            Items = items.Select(mapper).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            HasNext = page < totalPages,
            HasPrevious = page > 1,
        };
    }

    private static IQueryable<T> ApplyDefaultRecentFirst<T>(IQueryable<T> query)
        where T : class
    {
        if (IsOrdered(query.Expression))
            return query;

        var createdAt = typeof(T).GetProperty("CreatedAt");
        var id = typeof(T).GetProperty("Id");

        if (createdAt is not null)
        {
            query = AppendOrdering(query, createdAt, nameof(Queryable.OrderByDescending));
            return id is not null ? AppendOrdering(query, id, nameof(Queryable.ThenBy)) : query;
        }

        return id is not null ? AppendOrdering(query, id, nameof(Queryable.OrderBy)) : query;
    }

    private static IQueryable<T> AppendOrdering<T>(
        IQueryable<T> query,
        PropertyInfo property,
        string method
    )
        where T : class
    {
        var param = Expression.Parameter(typeof(T), "e");
        var keySelector = Expression.Lambda(Expression.Property(param, property), param);
        var call = Expression.Call(
            typeof(Queryable),
            method,
            [typeof(T), property.PropertyType],
            query.Expression,
            Expression.Quote(keySelector)
        );
        return query.Provider.CreateQuery<T>(call);
    }

    private static bool IsOrdered(Expression expression)
    {
        var detector = new OrderingDetector();
        detector.Visit(expression);
        return detector.Found;
    }

    private sealed class OrderingDetector : ExpressionVisitor
    {
        public bool Found { get; private set; }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (
                node.Method.DeclaringType == typeof(Queryable)
                && node.Method.Name
                    is nameof(Queryable.OrderBy)
                        or nameof(Queryable.OrderByDescending)
                        or nameof(Queryable.ThenBy)
                        or nameof(Queryable.ThenByDescending)
            )
            {
                Found = true;
            }

            return base.VisitMethodCall(node);
        }
    }

    private static MethodCallExpression BuildContainsExpression(List<Guid> ids, Expression idBody)
    {
        var containsMethod = typeof(List<Guid>).GetMethod(
            nameof(List<Guid>.Contains),
            [typeof(Guid)]
        )!;
        return Expression.Call(Expression.Constant(ids), containsMethod, idBody);
    }

    private static Expression ReplaceParameter(
        Expression expression,
        ParameterExpression oldParameter,
        ParameterExpression newParameter
    ) => new ParameterReplacer(oldParameter, newParameter).Visit(expression);

    private sealed class ParameterReplacer(
        ParameterExpression oldParameter,
        ParameterExpression newParameter
    ) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            node == oldParameter ? newParameter : base.VisitParameter(node);
    }
}
