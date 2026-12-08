using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class BookingRepository(DbContext context)
    : EntityRepository<Booking>(context),
        IBookingRepository
{
    protected override IQueryable<Booking> ApplyIncludes(IQueryable<Booking> query) =>
        query
            .Include(x => x.Customer)
                .ThenInclude(c => c.Person)
            .Include(x => x.Seller)
                .ThenInclude(s => s.Person)
            .Include(x => x.Language);

    protected override IQueryable<Booking> ApplyListIncludes(IQueryable<Booking> query) =>
        query
            .Include(x => x.Customer)
                .ThenInclude(c => c.Person)
            .Include(x => x.Seller)
                .ThenInclude(s => s.Person)
            .Include(x => x.Language);

    protected override Expression<Func<Booking, string?>>[] SearchProperties =>
        [e => e.Code, e => e.Name];

    protected override Dictionary<string, Expression<Func<Booking, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = e => e.Code,
            ["name"] = e => e.Name,
            ["travelDate"] = e => e.TravelDate,
            ["status"] = e => e.Status,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "createdAt";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;

    public Task<int> CountByYearAsync(int year, CancellationToken ct = default) =>
        Query().CountAsync(x => x.CreatedAt.Year == year, ct);
}
