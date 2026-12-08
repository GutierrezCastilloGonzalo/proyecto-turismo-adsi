using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface IVariantAttributeValueRepository : IEntityRepository<VariantAttributeValue>
{
    Task<IReadOnlyList<VariantAttributeValue>> ListByAttributeAsync(
        Guid variantAttributeId,
        CancellationToken ct = default
    );

    Task<VariantAttributeValue?> GetByCodeAsync(
        Guid variantAttributeId,
        string code,
        CancellationToken ct = default
    );
}
