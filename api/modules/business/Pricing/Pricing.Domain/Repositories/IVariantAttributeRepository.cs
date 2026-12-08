using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface IVariantAttributeRepository : IEntityRepository<VariantAttribute>
{
    /// <summary>Para validar unicidad del código antes de crear y para que el seeder sea idempotente.</summary>
    Task<VariantAttribute?> GetByCodeAsync(string code, CancellationToken ct = default);

    /// <summary>Todo el catálogo; <paramref name="isActive"/> null = activos y archivados.</summary>
    Task<IReadOnlyList<VariantAttribute>> ListAsync(
        bool? isActive = null,
        CancellationToken ct = default
    );
}
