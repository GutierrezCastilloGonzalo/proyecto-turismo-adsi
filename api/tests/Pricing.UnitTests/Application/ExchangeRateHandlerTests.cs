using System.Linq.Expressions;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Pricing.Application.ExchangeRates.Commands;
using Pricing.Application.ExchangeRates.Queries;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Setup.Domain.Pagination;

namespace Pricing.UnitTests.Application;

public sealed class ExchangeRateHandlerTests
{
    private readonly FakeExchangeRateRepository _repository = new();
    private readonly FakeCurrencyRepository _currencyRepository = new();
    private readonly FakeUnitOfWork _uow = new();

    private readonly Currency _usd = new("USD", "US Dollar", "$");
    private readonly Currency _pen = new("PEN", "Peruvian Sol", "S/");

    public ExchangeRateHandlerTests()
    {
        _currencyRepository.Items.Add(_usd);
        _currencyRepository.Items.Add(_pen);
    }

    [Fact]
    public async Task CreateHandler_WhenRateDoesNotExist_CreatesAndReturnsResponse()
    {
        var command = new CreateExchangeRateCommand(
            new DateOnly(2026, 8, 22),
            _usd.Id,
            _pen.Id,
            3.75m,
            3.78m
        );
        var handler = new CreateExchangeRateCommandHandler(
            _uow,
            new CreateExchangeRateCommandValidator(),
            _repository,
            _currencyRepository
        );

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(_usd.Id, result.BaseCurrencyId);
        Assert.Equal("USD", result.BaseCurrency);
        Assert.Equal(_pen.Id, result.TargetCurrencyId);
        Assert.Equal("PEN", result.TargetCurrency);
        Assert.Equal(3.75m, result.BuyRate);
        Assert.Equal(3.78m, result.SellRate);
        Assert.Single(_repository.Items);
    }

    [Fact]
    public async Task CreateHandler_WhenRateAlreadyExists_ThrowsConflictException()
    {
        var existing = new ExchangeRate(new DateOnly(2026, 8, 22), _usd.Id, _pen.Id, 3.75m, 3.78m);
        _repository.Items.Add(existing);

        var command = new CreateExchangeRateCommand(
            new DateOnly(2026, 8, 22),
            _usd.Id,
            _pen.Id,
            3.76m,
            3.79m
        );
        var handler = new CreateExchangeRateCommandHandler(
            _uow,
            new CreateExchangeRateCommandValidator(),
            _repository,
            _currencyRepository
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(command, CancellationToken.None)
        );
    }

    [Fact]
    public async Task CreateHandler_WhenCurrencyNotFound_ThrowsNotFoundException()
    {
        var command = new CreateExchangeRateCommand(
            new DateOnly(2026, 8, 22),
            Guid.NewGuid(),
            _pen.Id,
            3.76m,
            3.79m
        );
        var handler = new CreateExchangeRateCommandHandler(
            _uow,
            new CreateExchangeRateCommandValidator(),
            _repository,
            _currencyRepository
        );

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(command, CancellationToken.None)
        );
    }

    [Fact]
    public async Task UpdateHandler_WhenRateExists_UpdatesRates()
    {
        var existing = new ExchangeRate(new DateOnly(2026, 8, 22), _usd.Id, _pen.Id, 3.75m, 3.78m);
        _repository.Items.Add(existing);

        var command = new UpdateExchangeRateCommand(existing.Id, 3.80m, 3.85m);
        var handler = new UpdateExchangeRateCommandHandler(
            _uow,
            new UpdateExchangeRateCommandValidator(),
            _repository
        );

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(3.80m, result.BuyRate);
        Assert.Equal(3.85m, result.SellRate);
    }

    [Fact]
    public async Task DeleteHandler_WhenRateExists_RemovesRate()
    {
        var existing = new ExchangeRate(new DateOnly(2026, 8, 22), _usd.Id, _pen.Id, 3.75m, 3.78m);
        _repository.Items.Add(existing);

        var command = new DeleteExchangeRateCommand(existing.Id);
        var handler = new DeleteExchangeRateCommandHandler(
            _uow,
            new DeleteExchangeRateCommandValidator(),
            _repository
        );

        await handler.Handle(command, CancellationToken.None);

        Assert.Empty(_repository.Items);
    }

    [Fact]
    public async Task GetLatestHandler_WhenRatesExist_ReturnsMostRecent()
    {
        var older = new ExchangeRate(new DateOnly(2026, 8, 20), _usd.Id, _pen.Id, 3.70m, 3.73m);
        var newer = new ExchangeRate(new DateOnly(2026, 8, 22), _usd.Id, _pen.Id, 3.75m, 3.78m);
        _repository.Items.Add(older);
        _repository.Items.Add(newer);

        var query = new GetLatestExchangeRateQuery(
            BaseCurrencyId: _usd.Id,
            TargetCurrencyId: _pen.Id
        );
        var handler = new GetLatestExchangeRateQueryHandler(
            _repository,
            new GetLatestExchangeRateQueryValidator()
        );

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.Equal(newer.Id, result.Id);
        Assert.Equal(new DateOnly(2026, 8, 22), result.RateDate);
    }

    private sealed class FakeCurrencyRepository : ICurrencyRepository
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

    private sealed class FakeExchangeRateRepository : IExchangeRateRepository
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
        )
        {
            return Task.FromResult(
                Items.FirstOrDefault(x =>
                    x.RateDate == rateDate
                    && x.BaseCurrencyId == baseCurrencyId
                    && x.TargetCurrencyId == targetCurrencyId
                    && x.IsActive
                )
            );
        }

        public Task<ExchangeRate?> GetLatestAsync(
            Guid? baseCurrencyId = null,
            Guid? targetCurrencyId = null,
            string? baseCurrencyCode = null,
            string? targetCurrencyCode = null,
            DateOnly? upToDate = null,
            CancellationToken ct = default
        )
        {
            var query = Items.Where(x => x.IsActive);

            if (baseCurrencyId.HasValue)
                query = query.Where(x => x.BaseCurrencyId == baseCurrencyId.Value);

            if (targetCurrencyId.HasValue)
                query = query.Where(x => x.TargetCurrencyId == targetCurrencyId.Value);

            if (upToDate.HasValue)
                query = query.Where(x => x.RateDate <= upToDate.Value);

            return Task.FromResult(
                query
                    .OrderByDescending(x => x.RateDate)
                    .ThenByDescending(x => x.CreatedAt)
                    .FirstOrDefault()
            );
        }

        public Task<bool> ExistsAsync(
            DateOnly rateDate,
            Guid baseCurrencyId,
            Guid targetCurrencyId,
            Guid? excludeId = null,
            CancellationToken ct = default
        )
        {
            var query = Items.Where(x =>
                x.RateDate == rateDate
                && x.BaseCurrencyId == baseCurrencyId
                && x.TargetCurrencyId == targetCurrencyId
                && x.IsActive
            );

            if (excludeId.HasValue)
                query = query.Where(x => x.Id != excludeId.Value);

            return Task.FromResult(query.Any());
        }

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

    private sealed class FakeUnitOfWork : IUnitOfWork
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
}
