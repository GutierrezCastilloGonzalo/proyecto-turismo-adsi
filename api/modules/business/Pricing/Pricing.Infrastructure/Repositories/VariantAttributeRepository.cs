using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class VariantAttributeRepository(DbContext context)
    : EntityRepository<VariantAttribute>(context),
        IVariantAttributeRepository
{
    public Task<VariantAttribute?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        return Query().FirstOrDefaultAsync(x => x.IsActive && x.Code == normalized, ct);
    }

    public async Task<IReadOnlyList<VariantAttribute>> ListAsync(
        bool? isActive = null,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x => isActive == null || x.IsActive == isActive)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Code)
            .ToListAsync(ct);
}
