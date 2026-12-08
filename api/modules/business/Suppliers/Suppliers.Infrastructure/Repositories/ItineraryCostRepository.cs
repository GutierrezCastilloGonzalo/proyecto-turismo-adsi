using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Repositories;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Suppliers.Infrastructure.Repositories;

public sealed class ItineraryCostRepository(DbContext context)
    : EntityRepository<ItineraryCost>(context),
        IItineraryCostRepository
{
    protected override IQueryable<ItineraryCost> ApplyIncludes(IQueryable<ItineraryCost> query) =>
        query.Include(x => x.Currency).Include(x => x.Supplier).ThenInclude(s => s!.Person);

    public async Task<IReadOnlyList<ItineraryCost>> ListByItineraryIdAsync(
        Guid itineraryId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Include(x => x.Currency)
            .Include(x => x.Supplier)
                .ThenInclude(s => s!.Person)
            .Where(x => x.ItineraryId == itineraryId && x.IsActive)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ItineraryCost>> ListByItineraryIdsAsync(
        IReadOnlyCollection<Guid> itineraryIds,
        CancellationToken ct = default
    )
    {
        if (itineraryIds.Count == 0)
            return [];

        return await Query()
            .Include(x => x.Currency)
            .Include(x => x.Supplier)
                .ThenInclude(s => s!.Person)
            .Where(x => itineraryIds.Contains(x.ItineraryId) && x.IsActive)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);
    }
}
