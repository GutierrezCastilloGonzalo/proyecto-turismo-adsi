using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Suppliers.Infrastructure.Repositories;

public sealed class SupplierCategoryRepository(DbContext context)
    : EntityRepository<SupplierCategory>(context),
        ISupplierCategoryRepository
{
    protected override Expression<Func<SupplierCategory, string?>>[] SearchProperties =>
        [e => e.Name, e => e.ColorHex];

    protected override Dictionary<string, Expression<Func<SupplierCategory, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = e => e.Name,
            ["colorHex"] = e => e.ColorHex,
            ["isActive"] = e => e.IsActive,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "name";
    protected override SortDirection DefaultSortDirection => SortDirection.Asc;

    public Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default)
    {
        var normalized = name.Trim();
        return Context
            .Set<SupplierCategory>()
            .AnyAsync(x => x.Name == normalized && x.IsActive, ct);
    }

    public Task<bool> ExistsByNameExcludingIdAsync(
        string name,
        Guid excludeId,
        CancellationToken ct = default
    )
    {
        var normalized = name.Trim();
        return Context
            .Set<SupplierCategory>()
            .AnyAsync(x => x.Name == normalized && x.IsActive && x.Id != excludeId, ct);
    }
}
