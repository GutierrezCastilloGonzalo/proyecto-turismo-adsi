using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using Sales.Application;

namespace Sales.UnitTests.Application;

public sealed class SaleTextFreezerTests
{
    private const string Type = "Tour";
    private const string Field = "name";

    private sealed class FakeRepo(List<EntityTranslation> rows) : IEntityTranslationRepository
    {
        public IQueryable<EntityTranslation> Query() => rows.AsQueryable();

        public Task<EntityTranslation?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(rows.FirstOrDefault(x => x.Id == id));

        public Task<EntityTranslation?> FindByIdUnfilteredAsync(
            Guid id,
            CancellationToken ct = default
        ) => Task.FromResult(rows.FirstOrDefault(x => x.Id == id));

        public Task<List<TResult>> FindManyAsync<TResult>(
            Setup.Domain.Pagination.FilterRequest request,
            Func<EntityTranslation, TResult> mapper,
            Func<IQueryable<EntityTranslation>, IQueryable<EntityTranslation>>? filter = null,
            CancellationToken ct = default
        ) => Task.FromResult(rows.Select(mapper).ToList());

        public Task<Setup.Domain.Pagination.PagedResponse<TResult>> FindManyPagedAsync<TResult>(
            Setup.Domain.Pagination.PagedRequest request,
            Func<EntityTranslation, TResult> mapper,
            Func<IQueryable<EntityTranslation>, IQueryable<EntityTranslation>>? filter = null,
            CancellationToken ct = default
        ) => Task.FromResult(new Setup.Domain.Pagination.PagedResponse<TResult>([], 0, 1, 10));

        public Task<EntityTranslation?> FindAsync(
            string entityType,
            Guid entityId,
            string field,
            string locale,
            CancellationToken ct = default
        ) =>
            Task.FromResult(
                rows.FirstOrDefault(x =>
                    x.EntityType == entityType
                    && x.EntityId == entityId
                    && x.Field == field
                    && string.Equals(x.Locale, locale, StringComparison.OrdinalIgnoreCase)
                )
            );

        public Task<List<EntityTranslation>> FindForEntityAsync(
            string entityType,
            Guid entityId,
            string? field = null,
            CancellationToken ct = default
        ) =>
            Task.FromResult(
                rows.Where(x =>
                        x.EntityType == entityType
                        && x.EntityId == entityId
                        && (field is null || x.Field == field)
                    )
                    .ToList()
            );

        public Task<List<EntityTranslation>> FindForEntitiesAsync(
            IReadOnlyCollection<string> entityTypes,
            IReadOnlyCollection<Guid> entityIds,
            IReadOnlyCollection<string>? locales = null,
            CancellationToken ct = default
        ) =>
            Task.FromResult(
                rows.Where(x =>
                        entityTypes.Contains(x.EntityType)
                        && entityIds.Contains(x.EntityId)
                        && (
                            locales is null
                            || locales.Contains(x.Locale, StringComparer.OrdinalIgnoreCase)
                        )
                    )
                    .ToList()
            );

        public Task<int> DeleteForEntityAsync(
            string entityType,
            Guid entityId,
            CancellationToken ct = default
        ) => Task.FromResult(0);

        public Task<int> DeleteForEntitiesAsync(
            string entityType,
            IReadOnlyCollection<Guid> entityIds,
            CancellationToken ct = default
        ) => Task.FromResult(0);

        public void Add(EntityTranslation entity) => rows.Add(entity);

        public void Remove(EntityTranslation entity) => rows.Remove(entity);
    }

    private static EntityTranslation Row(Guid id, string locale, string value) =>
        new(Type, id, locale, Field, value);

    [Fact]
    public async Task Preferred_present_no_missing()
    {
        var id = Guid.NewGuid();
        var freezer = new SaleTextFreezer(
            new FakeRepo([Row(id, "es", "Camino Inca"), Row(id, "en", "Inca Trail")])
        );

        var frozen = await freezer.FreezeAsync(Type, [id], Field, "en", CancellationToken.None);

        Assert.Equal("Inca Trail", frozen.Values[id]);
        Assert.Empty(frozen.Missing);
    }

    [Fact]
    public async Task Missing_preferred_falls_back_to_spanish_and_reports()
    {
        var id = Guid.NewGuid();
        var freezer = new SaleTextFreezer(new FakeRepo([Row(id, "es", "Camino Inca")]));

        var frozen = await freezer.FreezeAsync(Type, [id], Field, "en", CancellationToken.None);

        Assert.Equal("Camino Inca", frozen.Values[id]);
        var missing = Assert.Single(frozen.Missing);
        Assert.Equal("en", missing.Locale);
        Assert.Equal("es", missing.FallbackUsed);
    }

    [Fact]
    public async Task Nothing_anywhere_reports_without_value()
    {
        var id = Guid.NewGuid();
        var freezer = new SaleTextFreezer(new FakeRepo([]));

        var frozen = await freezer.FreezeAsync(Type, [id], Field, "en", CancellationToken.None);

        Assert.Empty(frozen.Values);
        Assert.Empty(frozen.Missing);
    }
}
