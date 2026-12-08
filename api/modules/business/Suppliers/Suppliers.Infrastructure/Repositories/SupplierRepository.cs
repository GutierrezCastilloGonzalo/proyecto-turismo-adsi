using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Suppliers.Infrastructure.Repositories;

public sealed class SupplierRepository(DbContext context)
    : EntityRepository<Supplier>(context),
        ISupplierRepository
{
    protected override IQueryable<Supplier> ApplyIncludes(IQueryable<Supplier> query) =>
        query.Include(x => x.Category).Include(x => x.Person);

    protected override IQueryable<Supplier> ApplyListIncludes(IQueryable<Supplier> query) =>
        query.Include(x => x.Category).Include(x => x.Person);

    protected override Expression<Func<Supplier, string?>>[] SearchProperties =>
        [
            e => e.Category.Name,
            e => e.Person.Phones.Select(p => p.Number).FirstOrDefault(),
            e => e.Person.ContactEmails.Select(c => c.Email).FirstOrDefault(),
        ];

    protected override Dictionary<string, Expression<Func<Supplier, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["businessName"] = e => e.Person.CreatedAt,
            ["categoryName"] = e => e.Category.Name,
            ["isActive"] = e => e.IsActive,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "createdAt";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;

    public Task<Supplier?> FindByPersonIdAsync(Guid personId, CancellationToken ct = default) =>
        ApplyIncludes(Query()).FirstOrDefaultAsync(s => s.PersonId == personId, ct);
}
