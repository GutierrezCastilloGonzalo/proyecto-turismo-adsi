using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Entities;
using Setup.Domain.Pagination;
using Setup.Domain.Repositories;

namespace Pricing.UnitTests.Variants;

/// <summary>
/// Base en memoria para los repos del modelo de variantes. Los miembros paginados quedan sin
/// implementar a propósito: ninguna de estas pruebas lista ni pagina, y si alguna lo intentara
/// conviene que falle ruidosamente en vez de devolver algo inventado.
/// </summary>
internal abstract class FakeEntityRepository<T> : IEntityRepository<T>
    where T : BaseEntity
{
    public List<T> Items { get; } = [];

    public IQueryable<T> Query() => Items.AsQueryable();

    public void Add(T entity) => Items.Add(entity);

    public void Remove(T entity) => Items.Remove(entity);

    public Task<T?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(x => x.Id == id && x.IsActive));

    public Task<T?> FindByIdUnfilteredAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(x => x.Id == id));

    public Task<List<TResult>> FindManyAsync<TResult>(
        FilterRequest request,
        Func<T, TResult> mapper,
        Func<IQueryable<T>, IQueryable<T>>? filter = null,
        CancellationToken ct = default
    ) => throw new NotImplementedException();

    public Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
        PagedRequest request,
        Func<T, TResult> mapper,
        Func<IQueryable<T>, IQueryable<T>>? filter = null,
        CancellationToken ct = default
    ) => throw new NotImplementedException();
}

internal sealed class FakeTourTariffRepository
    : FakeEntityRepository<TourTariff>,
        ITourTariffRepository
{
    public Task<TourTariff?> GetByTourIdAsync(Guid tourId, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(x => x.IsActive && x.TourId == tourId));
}

internal sealed class FakeTourAttributeLineRepository
    : FakeEntityRepository<TourAttributeLine>,
        ITourAttributeLineRepository
{
    public Task<IReadOnlyList<TourAttributeLine>> ListByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    ) =>
        Task.FromResult<IReadOnlyList<TourAttributeLine>>([
            .. Items.Where(x => x.TourId == tourId).OrderBy(x => x.SortOrder),
        ]);

    public Task<TourAttributeLine?> FindByTourAndAttributeAsync(
        Guid tourId,
        Guid variantAttributeId,
        CancellationToken ct = default
    ) =>
        Task.FromResult(
            Items.FirstOrDefault(x =>
                x.IsActive && x.TourId == tourId && x.VariantAttributeId == variantAttributeId
            )
        );
}

/// <summary>
/// Recibe el repo de líneas sólo porque los valores no guardan el tour: se llega a él a través de
/// la línea, igual que en el repo real vía join. Es opcional para las pruebas que no listan por tour.
/// </summary>
internal sealed class FakeTourAttributeValueRepository(
    FakeTourAttributeLineRepository? lines = null
) : FakeEntityRepository<TourAttributeValue>, ITourAttributeValueRepository
{
    public Task<IReadOnlyList<TourAttributeValue>> ListByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(lines);
        var lineIds = lines.Items.Where(x => x.TourId == tourId).Select(x => x.Id).ToHashSet();
        return Task.FromResult<IReadOnlyList<TourAttributeValue>>([
            .. Items.Where(x => lineIds.Contains(x.TourAttributeLineId)),
        ]);
    }

    public Task<IReadOnlyList<TourAttributeValue>> ListByLineAsync(
        Guid tourAttributeLineId,
        CancellationToken ct = default
    ) =>
        Task.FromResult<IReadOnlyList<TourAttributeValue>>([
            .. Items.Where(x => x.TourAttributeLineId == tourAttributeLineId),
        ]);

    public Task<IReadOnlyList<TourAttributeValue>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default
    ) =>
        Task.FromResult<IReadOnlyList<TourAttributeValue>>([
            .. Items.Where(x => x.IsActive && ids.Contains(x.Id)),
        ]);
}

internal sealed class FakeTourVariantRepository
    : FakeEntityRepository<TourVariant>,
        ITourVariantRepository
{
    public Task<TourVariant?> FindBySignatureAsync(
        Guid tourId,
        string combinationSignature,
        CancellationToken ct = default
    ) =>
        Task.FromResult(
            Items.FirstOrDefault(x =>
                x.IsActive && x.TourId == tourId && x.CombinationSignature == combinationSignature
            )
        );

    public Task<IReadOnlyList<TourVariant>> ListByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    ) => Task.FromResult<IReadOnlyList<TourVariant>>([.. Items.Where(x => x.TourId == tourId)]);
}

internal sealed class FakeTourVariantValueRepository
    : FakeEntityRepository<TourVariantValue>,
        ITourVariantValueRepository
{
    public Task<IReadOnlyList<TourVariantValue>> ListByVariantAsync(
        Guid tourVariantId,
        CancellationToken ct = default
    ) =>
        Task.FromResult<IReadOnlyList<TourVariantValue>>([
            .. Items.Where(x => x.IsActive && x.TourVariantId == tourVariantId),
        ]);

    public Task<IReadOnlyList<TourVariantValue>> ListByVariantsAsync(
        IReadOnlyCollection<Guid> tourVariantIds,
        CancellationToken ct = default
    ) =>
        Task.FromResult<IReadOnlyList<TourVariantValue>>([
            .. Items.Where(x => x.IsActive && tourVariantIds.Contains(x.TourVariantId)),
        ]);
}

internal sealed class FakeVariantPriceTierRepository
    : FakeEntityRepository<VariantPriceTier>,
        IVariantPriceTierRepository
{
    public Task<VariantPriceTier?> FindCoveringAsync(
        Guid tourVariantId,
        int paxCount,
        CancellationToken ct = default
    ) =>
        Task.FromResult(
            Items
                .Where(x => x.IsActive && x.TourVariantId == tourVariantId && x.Covers(paxCount))
                .OrderBy(x => x.MinPax)
                .FirstOrDefault()
        );

    public Task<IReadOnlyList<VariantPriceTier>> ListByVariantAsync(
        Guid tourVariantId,
        CancellationToken ct = default
    ) =>
        Task.FromResult<IReadOnlyList<VariantPriceTier>>([
            .. Items.Where(x => x.TourVariantId == tourVariantId).OrderBy(x => x.MinPax),
        ]);

    public Task<IReadOnlyList<VariantPriceTier>> ListByVariantsAsync(
        IReadOnlyCollection<Guid> tourVariantIds,
        CancellationToken ct = default
    ) =>
        Task.FromResult<IReadOnlyList<VariantPriceTier>>([
            .. Items
                .Where(x => x.IsActive && tourVariantIds.Contains(x.TourVariantId))
                .OrderBy(x => x.MinPax),
        ]);

    public Task<bool> ExistsOverlappingAsync(
        Guid tourVariantId,
        int minPax,
        int maxPax,
        Guid? excludeTierId = null,
        CancellationToken ct = default
    ) =>
        Task.FromResult(
            Items.Any(x =>
                x.IsActive
                && x.TourVariantId == tourVariantId
                && x.MinPax <= maxPax
                && x.MaxPax >= minPax
                && (excludeTierId == null || x.Id != excludeTierId)
            )
        );
}

internal sealed class FakeTourRepository : FakeEntityRepository<Tour>, ITourRepository;

/// <summary>Transacción de mentira: las pruebas verifican el efecto sobre los repos, no el commit.</summary>
internal sealed class FakeVariantUnitOfWork : IUnitOfWork
{
    public bool IsInTransaction { get; private set; }

    public Task BeginTransactionAsync(CancellationToken ct = default)
    {
        IsInTransaction = true;
        return Task.CompletedTask;
    }

    public Task CommitTransactionAsync(CancellationToken ct = default)
    {
        IsInTransaction = false;
        return Task.CompletedTask;
    }

    public Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        IsInTransaction = false;
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);

    public IQueryable<T> Query<T>()
        where T : class => Enumerable.Empty<T>().AsQueryable();

    public void Add<T>(T entity)
        where T : class { }

    public void Remove<T>(T entity)
        where T : class { }
}

internal sealed class FakeCurrencyRepository : FakeEntityRepository<Currency>, ICurrencyRepository
{
    public Task<Currency?> GetByCodeAsync(string code, CancellationToken ct = default) =>
        Task.FromResult(
            Items.FirstOrDefault(x =>
                string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)
            )
        );

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken ct = default) =>
        Task.FromResult(
            Items.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase))
        );

    public Task<List<Currency>> FindAllUnfilteredAsync(CancellationToken ct = default) =>
        Task.FromResult(Items.ToList());
}
