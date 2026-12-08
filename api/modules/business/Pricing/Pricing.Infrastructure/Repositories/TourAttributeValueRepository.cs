using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class TourAttributeValueRepository(DbContext context)
    : EntityRepository<TourAttributeValue>(context),
        ITourAttributeValueRepository
{
    protected override IQueryable<TourAttributeValue> ApplyIncludes(
        IQueryable<TourAttributeValue> query
    ) => query.Include(x => x.TourAttributeLine).Include(x => x.VariantAttributeValue);

    public async Task<IReadOnlyList<TourAttributeValue>> ListByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    ) =>
        await ApplyIncludes(Query())
            .Where(x => x.TourAttributeLine.TourId == tourId)
            .OrderBy(x => x.TourAttributeLine.SortOrder)
            .ThenBy(x => x.VariantAttributeValue.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TourAttributeValue>> ListByLineAsync(
        Guid tourAttributeLineId,
        CancellationToken ct = default
    ) =>
        await ApplyIncludes(Query())
            .Where(x => x.TourAttributeLineId == tourAttributeLineId)
            .OrderBy(x => x.VariantAttributeValue.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TourAttributeValue>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default
    )
    {
        if (ids.Count == 0)
            return [];

        var idList = ids.ToList();
        return await ApplyIncludes(Query())
            .Where(x => x.IsActive && idList.Contains(x.Id))
            .ToListAsync(ct);
    }
}
