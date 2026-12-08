using Microsoft.EntityFrameworkCore;
using Operations.Domain.Entities;
using Operations.Domain.Repositories;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Operations.Infrastructure.Repositories;

public sealed class IncidentRepository(DbContext context)
    : EntityRepository<Incident>(context),
        IIncidentRepository
{
    protected override IQueryable<Incident> ApplyIncludes(IQueryable<Incident> query) =>
        query.Include(x => x.Booking).Include(x => x.Passenger);

    protected override IQueryable<Incident> ApplyListIncludes(IQueryable<Incident> query) =>
        query.Include(x => x.Booking).Include(x => x.Passenger);

    protected override Dictionary<
        string,
        System.Linq.Expressions.Expression<Func<Incident, object?>>
    > SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["incidentDate"] = e => e.IncidentDate,
            ["status"] = e => e.Status,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "incidentDate";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;
}
