using EmailDelivery.Domain.Entities;

namespace EmailDelivery.Application;

/// <summary>Puerto de escritura con lock pesimista para el retry manual.</summary>
public interface IEmailDeliveryRepository
{
    Task<EmailOutboxMessage?> FindForManualRetryAsync(
        Guid id,
        Guid? activeBranchId,
        bool allBranches,
        CancellationToken ct
    );
}
