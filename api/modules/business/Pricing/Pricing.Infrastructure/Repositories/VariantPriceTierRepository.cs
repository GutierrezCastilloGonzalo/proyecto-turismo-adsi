using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class VariantPriceTierRepository(DbContext context)
    : EntityRepository<VariantPriceTier>(context),
        IVariantPriceTierRepository
{
    public Task<VariantPriceTier?> FindCoveringAsync(
        Guid tourVariantId,
        int paxCount,
        CancellationToken ct = default
    ) =>
        Query()
            .Where(x =>
                x.IsActive
                && x.TourVariantId == tourVariantId
                && x.MinPax <= paxCount
                && x.MaxPax >= paxCount
            )
            // ExistsOverlappingAsync impide que haya más de uno, pero el orden explícito evita
            // que un dato viejo o una carrera devuelvan un precio distinto en cada llamada.
            .OrderBy(x => x.MinPax)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<VariantPriceTier>> ListByVariantAsync(
        Guid tourVariantId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x => x.TourVariantId == tourVariantId)
            .OrderBy(x => x.MinPax)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<VariantPriceTier>> ListByVariantsAsync(
        IReadOnlyCollection<Guid> tourVariantIds,
        CancellationToken ct = default
    )
    {
        if (tourVariantIds.Count == 0)
            return [];

        var idList = tourVariantIds.ToList();
        return await Query()
            .Where(x => x.IsActive && idList.Contains(x.TourVariantId))
            .OrderBy(x => x.MinPax)
            .ToListAsync(ct);
    }

    public Task<bool> ExistsOverlappingAsync(
        Guid tourVariantId,
        int minPax,
        int maxPax,
        Guid? excludeTierId = null,
        CancellationToken ct = default
    ) =>
        Query()
            .AnyAsync(
                x =>
                    x.IsActive
                    && x.TourVariantId == tourVariantId
                    && x.MinPax <= maxPax
                    && x.MaxPax >= minPax
                    && (excludeTierId == null || x.Id != excludeTierId),
                ct
            );
}
