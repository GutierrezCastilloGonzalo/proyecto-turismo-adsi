using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class VariantAttributeValueRepository(DbContext context)
    : EntityRepository<VariantAttributeValue>(context),
        IVariantAttributeValueRepository
{
    protected override IQueryable<VariantAttributeValue> ApplyIncludes(
        IQueryable<VariantAttributeValue> query
    ) => query.Include(x => x.VariantAttribute);

    public async Task<IReadOnlyList<VariantAttributeValue>> ListByAttributeAsync(
        Guid variantAttributeId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x => x.VariantAttributeId == variantAttributeId)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Code)
            .ToListAsync(ct);

    public Task<VariantAttributeValue?> GetByCodeAsync(
        Guid variantAttributeId,
        string code,
        CancellationToken ct = default
    )
    {
        var normalized = code.Trim().ToUpperInvariant();
        return Query()
            .FirstOrDefaultAsync(
                x =>
                    x.IsActive
                    && x.VariantAttributeId == variantAttributeId
                    && x.Code == normalized,
                ct
            );
    }
}
