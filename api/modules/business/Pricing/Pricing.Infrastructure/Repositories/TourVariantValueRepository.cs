using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class TourVariantValueRepository(DbContext context)
    : EntityRepository<TourVariantValue>(context),
        ITourVariantValueRepository
{
    protected override IQueryable<TourVariantValue> ApplyIncludes(
        IQueryable<TourVariantValue> query
    ) =>
        query
            .Include(x => x.TourAttributeValue)
                .ThenInclude(x => x.VariantAttributeValue)
            .Include(x => x.VariantAttribute);

    public async Task<IReadOnlyList<TourVariantValue>> ListByVariantAsync(
        Guid tourVariantId,
        CancellationToken ct = default
    ) =>
        await ApplyIncludes(Query())
            .Where(x => x.IsActive && x.TourVariantId == tourVariantId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TourVariantValue>> ListByVariantsAsync(
        IReadOnlyCollection<Guid> tourVariantIds,
        CancellationToken ct = default
    )
    {
        if (tourVariantIds.Count == 0)
            return [];

        var idList = tourVariantIds.ToList();
        return await ApplyIncludes(Query())
            .Where(x => x.IsActive && idList.Contains(x.TourVariantId))
            .ToListAsync(ct);
    }
}
