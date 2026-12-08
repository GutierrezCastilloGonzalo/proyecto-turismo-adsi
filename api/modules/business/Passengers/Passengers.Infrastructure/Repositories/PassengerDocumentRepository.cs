using Microsoft.EntityFrameworkCore;
using Passengers.Domain.Entities;
using Passengers.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Passengers.Infrastructure.Repositories;

public sealed class PassengerDocumentRepository(DbContext context)
    : EntityRepository<PassengerDocument>(context),
        IPassengerDocumentRepository
{
    public Task<List<PassengerDocument>> FindByPassengerAsync(
        Guid passengerId,
        CancellationToken ct = default
    ) =>
        Query()
            .AsNoTracking()
            .Where(x => x.PassengerId == passengerId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);
}
