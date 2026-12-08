using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class SellerRepository(DbContext context)
    : EntityRepository<Seller>(context),
        ISellerRepository
{
    protected override IQueryable<Seller> ApplyIncludes(IQueryable<Seller> query) =>
        query.Include(x => x.Person);

    protected override IQueryable<Seller> ApplyListIncludes(IQueryable<Seller> query) =>
        query.Include(x => x.Person);

    protected override Expression<Func<Seller, string?>>[] SearchProperties =>
        [
            e => e.Person.Phones.Select(p => p.Number).FirstOrDefault(),
            e => e.Person.ContactEmails.Select(c => c.Email).FirstOrDefault(),
        ];

    protected override Dictionary<string, Expression<Func<Seller, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["displayName"] = e => e.Person.CreatedAt,
            ["isActive"] = e => e.IsActive,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "createdAt";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;

    public Task<Seller?> FindByPersonIdAsync(Guid personId, CancellationToken ct = default) =>
        ApplyIncludes(Query()).FirstOrDefaultAsync(s => s.PersonId == personId, ct);

    public Task<Seller?> FindByAccountIdAsync(Guid accountId, CancellationToken ct = default) =>
        ApplyIncludes(Query()).FirstOrDefaultAsync(s => s.AccountId == accountId, ct);
}
