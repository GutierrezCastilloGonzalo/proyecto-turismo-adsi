using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class BookingItemValueRepository(DbContext context)
    : EntityRepository<BookingItemValue>(context),
        IBookingItemValueRepository
{
    public async Task<IReadOnlyList<BookingItemValue>> ListByItemAsync(
        Guid bookingItemId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x => x.IsActive && x.BookingItemId == bookingItemId)
            .OrderBy(x => x.ValueLabel)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BookingItemValue>> ListByItemsAsync(
        IReadOnlyCollection<Guid> bookingItemIds,
        CancellationToken ct = default
    )
    {
        if (bookingItemIds.Count == 0)
            return [];

        var idList = bookingItemIds.ToList();
        return await Query()
            .Where(x => x.IsActive && idList.Contains(x.BookingItemId))
            .OrderBy(x => x.ValueLabel)
            .ToListAsync(ct);
    }
}
