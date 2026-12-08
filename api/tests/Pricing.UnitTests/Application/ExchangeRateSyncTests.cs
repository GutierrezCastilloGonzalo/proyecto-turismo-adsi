using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using Pricing.Application.ExchangeRates.Sync;
using Pricing.Application.ExchangeRates.Sync.Commands;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Common;
using Setup.Application.Sync;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;
using Setup.Domain.Pagination;
using Setup.Domain.Sync;

namespace Pricing.UnitTests.Application;

public sealed class ExchangeRateSyncTests
{
    [Fact]
    public async Task Preview_FallsBack_To_Next_Source_When_Bcrp_Fails()
    {
        var usd = new Currency("USD", "US Dollar", "$");
        var pen = new Currency("PEN", "Peruvian Sol", "S/");
        var currencies = new FakeSyncCurrencyRepository();
        currencies.Items.Add(usd);
        currencies.Items.Add(pen);

        var exchangeRates = new FakeSyncExchangeRateRepository();
        var runs = new FakeSyncRunRepository();
        var uow = new FakeSyncUnitOfWork();
        var syncLock = new FakeSyncLock();
        var currentUser = new FakeCurrentUserContext();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var quotes = new List<ExchangeRateSourceQuote> { new(today, 3.75m, 3.78m) };

        var bcrp = new FakeSource(
            "BCRP",
            supports: true,
            fetch: (_, _, _, _, _) => throw new HttpRequestException("BCRP caído")
        );
        var fallback = new FakeSource(
            "ExRateAPI",
            supports: true,
            fetch: (_, _, _, _, _) =>
                Task.FromResult(new ExchangeRateFetchResult(quotes, "https://exrate.api/hoy"))
        );

        var handler = new PreviewExchangeRateSyncCommandHandler(
            uow,
            new PreviewExchangeRateSyncCommandValidator(),
            currencies,
            exchangeRates,
            runs,
            [bcrp, fallback],
            syncLock,
            currentUser,
            NullLogger<PreviewExchangeRateSyncCommandHandler>.Instance
        );

        var result = await handler.Handle(
            new PreviewExchangeRateSyncCommand("USD", "PEN", today, today),
            CancellationToken.None
        );

        Assert.NotNull(result);
        var run = Assert.Single(runs.Items);
        Assert.Equal(SyncRunStatus.PreviewReady, run.Status);
        Assert.NotEqual("BCRP", run.SourceName);
        Assert.Equal("ExRateAPI", run.SourceName);
    }

    [Fact]
    public async Task Preview_Returns_Conflict_When_No_Source_Has_The_Pair()
    {
        // BOV (Mvdol) es un código ISO de fondo: ExchangeRate-API dice cubrirlo, pero no tiene
        // tasa. Antes se relanzaba la InvalidOperationException de la fuente → 500.
        var bob = new Currency("BOB", "Boliviano", "Bs");
        var bov = new Currency("BOV", "Mvdol", "BOV");
        var currencies = new FakeSyncCurrencyRepository();
        currencies.Items.Add(bob);
        currencies.Items.Add(bov);

        var runs = new FakeSyncRunRepository();
        var source = new FakeSource(
            "ExchangeRate-API",
            supports: true,
            fetch: (_, _, _, _, _) =>
                throw new InvalidOperationException("ExchangeRate-API no tiene tasa para BOV.")
        );

        var handler = new PreviewExchangeRateSyncCommandHandler(
            new FakeSyncUnitOfWork(),
            new PreviewExchangeRateSyncCommandValidator(),
            currencies,
            new FakeSyncExchangeRateRepository(),
            runs,
            [source],
            new FakeSyncLock(),
            new FakeCurrentUserContext(),
            NullLogger<PreviewExchangeRateSyncCommandHandler>.Instance
        );

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new PreviewExchangeRateSyncCommand("BOB", "BOV", today, today),
                CancellationToken.None
            )
        );
        Assert.Contains("BOB/BOV", ex.Message);
        Assert.Contains("no tiene tasa para BOV", ex.Message);
    }

    [Fact]
    public async Task Preview_EmptyWeekend_Does_Not_Advance_Cursor()
    {
        var usd = new Currency("USD", "US Dollar", "$");
        var pen = new Currency("PEN", "Peruvian Sol", "S/");
        var currencies = new FakeSyncCurrencyRepository();
        currencies.Items.Add(usd);
        currencies.Items.Add(pen);

        var exchangeRates = new FakeSyncExchangeRateRepository();
        var runs = new FakeSyncRunRepository();
        var uow = new FakeSyncUnitOfWork();
        var syncLock = new FakeSyncLock();
        var currentUser = new FakeCurrentUserContext();

        // Último aplicado termina el viernes: el cursor arranca el sábado.
        var friday = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3));
        var saturday = friday.AddDays(1);
        var sunday = friday.AddDays(2);
        var seed = ExchangeRateSyncRun.Start(
            SyncRunTrigger.Manual,
            SyncRunMode.Apply,
            "BCRP",
            usd.Id,
            pen.Id,
            friday.AddDays(-6),
            friday,
            currentUser.AccountId
        );
        seed.CompleteAsApplied("seed", 1, 0, 0);
        runs.Items.Add(seed);

        var empty = new FakeSource(
            "BCRP",
            supports: true,
            fetch: (_, _, _, _, _) =>
                Task.FromResult(new ExchangeRateFetchResult([], "https://bcrp.gob.pe/finde"))
        );

        var handler = new PreviewExchangeRateSyncCommandHandler(
            uow,
            new PreviewExchangeRateSyncCommandValidator(),
            currencies,
            exchangeRates,
            runs,
            [empty],
            syncLock,
            currentUser,
            NullLogger<PreviewExchangeRateSyncCommandHandler>.Instance
        );

        // Preview explícito del finde con códigos en minúsculas: también prueba el lock normalizado.
        var result = await handler.Handle(
            new PreviewExchangeRateSyncCommand("usd", "pen", saturday, sunday),
            CancellationToken.None
        );

        Assert.Equal(0, result.Created);
        Assert.Equal(0, result.Updated);
        var run = Assert.Single(runs.Items, x => x.Mode == SyncRunMode.Preview);
        Assert.Equal(SyncRunStatus.NoData, run.Status);
        Assert.Equal("exchange-rate-sync:USD:PEN", Assert.Single(syncLock.AcquiredLocks));

        // El próximo preview sin From reintenta los mismos días: el cursor no avanzó.
        var next = await handler.Handle(
            new PreviewExchangeRateSyncCommand("USD", "PEN"),
            CancellationToken.None
        );
        Assert.Equal(saturday, next.FromDate);
    }

    [Fact]
    public void SyncLockKey_Is_Case_Insensitive()
    {
        Assert.Equal(
            ExchangeRateSyncLockKeys.For("USD", "PEN"),
            ExchangeRateSyncLockKeys.For("USD", "pen")
        );
        Assert.Equal(
            ExchangeRateSyncLockKeys.For("USD", "PEN"),
            ExchangeRateSyncLockKeys.For("usd", "PEN")
        );
    }

    private sealed class FakeSource(
        string name,
        bool supports,
        Func<
            string,
            string,
            DateOnly,
            DateOnly,
            CancellationToken,
            Task<ExchangeRateFetchResult>
        > fetch
    ) : IExchangeRateSource
    {
        public string Name => name;

        public bool Supports(string baseCurrencyCode, string targetCurrencyCode) => supports;

        public Task<ExchangeRateFetchResult> FetchAsync(
            string baseCurrencyCode,
            string targetCurrencyCode,
            DateOnly from,
            DateOnly to,
            CancellationToken ct = default
        ) => fetch(baseCurrencyCode, targetCurrencyCode, from, to, ct);
    }

    private sealed class FakeSyncCurrencyRepository : ICurrencyRepository
    {
        public List<Currency> Items { get; } = [];

        public IQueryable<Currency> Query() => Items.AsQueryable();

        public void Add(Currency entity) => Items.Add(entity);

        public void Remove(Currency entity) => Items.Remove(entity);

        public Task<Currency?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Items.FirstOrDefault(x => x.Id == id && x.IsActive));

        public Task<Currency?> FindByIdUnfilteredAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Items.FirstOrDefault(x => x.Id == id));

        public Task<Currency?> GetByCodeAsync(string code, CancellationToken ct = default)
        {
            var norm = Currency.NormalizeCode(code);
            return Task.FromResult(Items.FirstOrDefault(x => x.Code == norm && x.IsActive));
        }

        public Task<bool> ExistsByCodeAsync(string code, CancellationToken ct = default)
        {
            var norm = Currency.NormalizeCode(code);
            return Task.FromResult(Items.Any(x => x.Code == norm && x.IsActive));
        }

        public Task<List<Currency>> FindAllUnfilteredAsync(CancellationToken ct = default) =>
            Task.FromResult(Items.ToList());

        public Task<List<TResult>> FindManyAsync<TResult>(
            FilterRequest request,
            Func<Currency, TResult> mapper,
            Func<IQueryable<Currency>, IQueryable<Currency>>? filter = null,
            CancellationToken ct = default
        ) => throw new NotImplementedException();

        public Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
            PagedRequest request,
            Func<Currency, TResult> mapper,
            Func<IQueryable<Currency>, IQueryable<Currency>>? filter = null,
            CancellationToken ct = default
        ) => throw new NotImplementedException();
    }

    private sealed class FakeSyncExchangeRateRepository : IExchangeRateRepository
    {
        public List<ExchangeRate> Items { get; } = [];

        public IQueryable<ExchangeRate> Query() => Items.AsQueryable();

        public void Add(ExchangeRate entity) => Items.Add(entity);

        public void Remove(ExchangeRate entity) => Items.Remove(entity);

        public Task<ExchangeRate?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Items.FirstOrDefault(x => x.Id == id));

        public Task<ExchangeRate?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Items.FirstOrDefault(x => x.Id == id && x.IsActive));

        public Task<ExchangeRate?> FindByIdUnfilteredAsync(
            Guid id,
            CancellationToken ct = default
        ) => Task.FromResult(Items.FirstOrDefault(x => x.Id == id));

        public Task<ExchangeRate?> GetByDateAndPairAsync(
            DateOnly rateDate,
            Guid baseCurrencyId,
            Guid targetCurrencyId,
            CancellationToken ct = default
        ) =>
            Task.FromResult(
                Items.FirstOrDefault(x =>
                    x.RateDate == rateDate
                    && x.BaseCurrencyId == baseCurrencyId
                    && x.TargetCurrencyId == targetCurrencyId
                    && x.IsActive
                )
            );

        public Task<ExchangeRate?> GetLatestAsync(
            Guid? baseCurrencyId = null,
            Guid? targetCurrencyId = null,
            string? baseCurrencyCode = null,
            string? targetCurrencyCode = null,
            DateOnly? upToDate = null,
            CancellationToken ct = default
        ) =>
            Task.FromResult(
                Items.Where(x => x.IsActive).OrderByDescending(x => x.RateDate).FirstOrDefault()
            );

        public Task<bool> ExistsAsync(
            DateOnly rateDate,
            Guid baseCurrencyId,
            Guid targetCurrencyId,
            Guid? excludeId = null,
            CancellationToken ct = default
        ) => Task.FromResult(false);

        public Task<List<TResult>> FindManyAsync<TResult>(
            FilterRequest request,
            Func<ExchangeRate, TResult> mapper,
            Func<IQueryable<ExchangeRate>, IQueryable<ExchangeRate>>? filter = null,
            CancellationToken ct = default
        ) => throw new NotImplementedException();

        public Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
            PagedRequest request,
            Func<ExchangeRate, TResult> mapper,
            Func<IQueryable<ExchangeRate>, IQueryable<ExchangeRate>>? filter = null,
            CancellationToken ct = default
        ) => throw new NotImplementedException();
    }

    private sealed class FakeSyncRunRepository : IExchangeRateSyncRunRepository
    {
        public List<ExchangeRateSyncRun> Items { get; } = [];

        public IQueryable<ExchangeRateSyncRun> Query() => Items.AsQueryable();

        public void Add(ExchangeRateSyncRun entity) => Items.Add(entity);

        public void Remove(ExchangeRateSyncRun entity) => Items.Remove(entity);

        public Task<ExchangeRateSyncRun?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Items.FirstOrDefault(x => x.Id == id));

        public Task<ExchangeRateSyncRun?> FindByIdUnfilteredAsync(
            Guid id,
            CancellationToken ct = default
        ) => Task.FromResult(Items.FirstOrDefault(x => x.Id == id));

        public Task<ExchangeRateSyncRun?> GetLatestAsync(
            Guid? baseCurrencyId = null,
            Guid? targetCurrencyId = null,
            CancellationToken ct = default
        ) => Task.FromResult<ExchangeRateSyncRun?>(null);

        public Task<ExchangeRateSyncRun?> GetLatestAppliedAsync(
            Guid baseCurrencyId,
            Guid targetCurrencyId,
            CancellationToken ct = default
        ) =>
            Task.FromResult<ExchangeRateSyncRun?>(
                Items
                    .Where(x =>
                        x.Status == SyncRunStatus.Applied
                        && x.BaseCurrencyId == baseCurrencyId
                        && x.TargetCurrencyId == targetCurrencyId
                    )
                    .OrderByDescending(x => x.ToDate)
                    .FirstOrDefault()
            );

        public Task<List<TResult>> FindManyAsync<TResult>(
            FilterRequest request,
            Func<ExchangeRateSyncRun, TResult> mapper,
            Func<IQueryable<ExchangeRateSyncRun>, IQueryable<ExchangeRateSyncRun>>? filter = null,
            CancellationToken ct = default
        ) => throw new NotImplementedException();

        public Task<PagedResponse<TResult>> FindManyPagedAsync<TResult>(
            PagedRequest request,
            Func<ExchangeRateSyncRun, TResult> mapper,
            Func<IQueryable<ExchangeRateSyncRun>, IQueryable<ExchangeRateSyncRun>>? filter = null,
            CancellationToken ct = default
        ) => throw new NotImplementedException();
    }

    private sealed class FakeSyncUnitOfWork : IUnitOfWork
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

    private sealed class FakeSyncLock : IDistributedSyncLock
    {
        public List<string> AcquiredLocks { get; } = [];

        public Task<bool> TryAcquireAsync(string lockName, CancellationToken ct = default)
        {
            AcquiredLocks.Add(lockName);
            return Task.FromResult(true);
        }
    }

    private sealed class FakeCurrentUserContext : ICurrentUserContext
    {
        public bool IsAuthenticated => true;
        public Guid? AccountId => Guid.NewGuid();
        public string? FullName => "Test";
        public string? AvatarUrl => null;
        public string? Email => "test@test.com";
        public string? Alias => null;
        public IReadOnlyCollection<string> Roles => [];
    }
}
