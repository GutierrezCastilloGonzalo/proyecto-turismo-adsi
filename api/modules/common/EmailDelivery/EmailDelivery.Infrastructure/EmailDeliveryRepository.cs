using EmailDelivery.Application;
using EmailDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace EmailDelivery.Infrastructure;

public sealed class EmailDeliveryRepository(IUnitOfWork uow) : IEmailDeliveryRepository
{
    public Task<EmailOutboxMessage?> FindByIdAsync(
        Guid id,
        Guid? activeBranchId,
        bool allBranches,
        CancellationToken ct = default
    ) => uow.Query<EmailOutboxMessage>().FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);

    public Task<EmailOutboxMessage?> FindForManualRetryAsync(
        Guid id,
        Guid? activeBranchId,
        bool allBranches,
        CancellationToken ct = default
    ) => uow.Query<EmailOutboxMessage>().FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
}
