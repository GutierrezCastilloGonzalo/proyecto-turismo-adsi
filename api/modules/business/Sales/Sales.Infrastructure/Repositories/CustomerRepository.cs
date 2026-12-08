using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class CustomerRepository(DbContext context)
    : EntityRepository<Customer>(context),
        ICustomerRepository
{
    protected override IQueryable<Customer> ApplyIncludes(IQueryable<Customer> query) =>
        query.Include(x => x.Person).Include(x => x.Language);

    protected override IQueryable<Customer> ApplyListIncludes(IQueryable<Customer> query) =>
        query.Include(x => x.Person).Include(x => x.Language);

    protected override Expression<Func<Customer, string?>>[] SearchProperties =>
        [
            e => e.Person.Phones.Select(p => p.Number).FirstOrDefault(),
            e => e.Person.ContactEmails.Select(c => c.Email).FirstOrDefault(),
        ];

    protected override Dictionary<string, Expression<Func<Customer, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["displayName"] = e => e.Person.CreatedAt,
            ["isActive"] = e => e.IsActive,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "createdAt";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;

    public Task<Customer?> FindByPersonIdAsync(Guid personId, CancellationToken ct = default) =>
        ApplyIncludes(Query()).FirstOrDefaultAsync(c => c.PersonId == personId, ct);
}
