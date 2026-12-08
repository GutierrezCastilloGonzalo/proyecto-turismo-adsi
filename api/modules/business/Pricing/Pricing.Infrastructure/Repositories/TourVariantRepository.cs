using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class TourVariantRepository(DbContext context)
    : EntityRepository<TourVariant>(context),
        ITourVariantRepository
{
    public Task<TourVariant?> FindBySignatureAsync(
        Guid tourId,
        string combinationSignature,
        CancellationToken ct = default
    ) =>
        Query()
            .FirstOrDefaultAsync(
                x =>
                    x.IsActive
                    && x.TourId == tourId
                    && x.CombinationSignature == combinationSignature,
                ct
            );

    public async Task<IReadOnlyList<TourVariant>> ListByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    ) => await Query().Where(x => x.TourId == tourId).OrderBy(x => x.CreatedAt).ToListAsync(ct);
}
