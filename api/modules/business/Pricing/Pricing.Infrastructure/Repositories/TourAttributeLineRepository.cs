using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class TourAttributeLineRepository(DbContext context)
    : EntityRepository<TourAttributeLine>(context),
        ITourAttributeLineRepository
{
    protected override IQueryable<TourAttributeLine> ApplyIncludes(
        IQueryable<TourAttributeLine> query
    ) => query.Include(x => x.VariantAttribute);

    public async Task<IReadOnlyList<TourAttributeLine>> ListByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Include(x => x.VariantAttribute)
            .Where(x => x.TourId == tourId)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(ct);

    public Task<TourAttributeLine?> FindByTourAndAttributeAsync(
        Guid tourId,
        Guid variantAttributeId,
        CancellationToken ct = default
    ) =>
        Query()
            .FirstOrDefaultAsync(
                x => x.IsActive && x.TourId == tourId && x.VariantAttributeId == variantAttributeId,
                ct
            );
}
