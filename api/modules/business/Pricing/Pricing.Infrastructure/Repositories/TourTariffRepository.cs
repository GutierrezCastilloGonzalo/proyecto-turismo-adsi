using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class TourTariffRepository(DbContext context)
    : EntityRepository<TourTariff>(context),
        ITourTariffRepository
{
    protected override IQueryable<TourTariff> ApplyIncludes(IQueryable<TourTariff> query) =>
        query.Include(x => x.Currency);

    public Task<TourTariff?> GetByTourIdAsync(Guid tourId, CancellationToken ct = default) =>
        Query()
            .Include(x => x.Currency)
            .FirstOrDefaultAsync(x => x.IsActive && x.TourId == tourId, ct);
}
