using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class ExchangeRateRepository(DbContext context)
    : EntityRepository<ExchangeRate>(context),
        IExchangeRateRepository
{
    protected override IQueryable<ExchangeRate> ApplyIncludes(IQueryable<ExchangeRate> query) =>
        query.Include(x => x.BaseCurrency).Include(x => x.TargetCurrency);

    protected override IQueryable<ExchangeRate> ApplyListIncludes(IQueryable<ExchangeRate> query) =>
        query.Include(x => x.BaseCurrency).Include(x => x.TargetCurrency);

    protected override Expression<Func<ExchangeRate, string?>>[] SearchProperties =>
        [
            e => e.BaseCurrency != null ? e.BaseCurrency.Code : null,
            e => e.BaseCurrency != null ? e.BaseCurrency.OfficialName : null,
            e => e.TargetCurrency != null ? e.TargetCurrency.Code : null,
            e => e.TargetCurrency != null ? e.TargetCurrency.OfficialName : null,
        ];

    protected override Dictionary<string, Expression<Func<ExchangeRate, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["rateDate"] = e => e.RateDate,
            ["baseCurrency"] = e => e.BaseCurrency != null ? e.BaseCurrency.Code : null,
            ["targetCurrency"] = e => e.TargetCurrency != null ? e.TargetCurrency.Code : null,
            ["buyRate"] = e => e.BuyRate,
            ["sellRate"] = e => e.SellRate,
            ["isActive"] = e => e.IsActive,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "rateDate";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;

    public Task<ExchangeRate?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        FindByIdAsync(id, ct);

    public Task<ExchangeRate?> GetByDateAndPairAsync(
        DateOnly rateDate,
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        CancellationToken ct = default
    )
    {
        return Context
            .Set<ExchangeRate>()
            .Include(x => x.BaseCurrency)
            .Include(x => x.TargetCurrency)
            .FirstOrDefaultAsync(
                x =>
                    x.RateDate == rateDate
                    && x.BaseCurrencyId == baseCurrencyId
                    && x.TargetCurrencyId == targetCurrencyId
                    && x.IsActive,
                ct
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
        var query = Context
            .Set<ExchangeRate>()
            .Include(x => x.BaseCurrency)
            .Include(x => x.TargetCurrency)
            .Where(x => x.IsActive);

        if (baseCurrencyId.HasValue)
            query = query.Where(x => x.BaseCurrencyId == baseCurrencyId.Value);
        else if (!string.IsNullOrWhiteSpace(baseCurrencyCode))
        {
            var norm = baseCurrencyCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.BaseCurrency != null && x.BaseCurrency.Code == norm);
        }

        if (targetCurrencyId.HasValue)
            query = query.Where(x => x.TargetCurrencyId == targetCurrencyId.Value);
        else if (!string.IsNullOrWhiteSpace(targetCurrencyCode))
        {
            var norm = targetCurrencyCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.TargetCurrency != null && x.TargetCurrency.Code == norm);
        }

        if (upToDate.HasValue)
            query = query.Where(x => x.RateDate <= upToDate.Value);

        return query
            .OrderByDescending(x => x.RateDate)
            .ThenByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
    }

    public Task<bool> ExistsAsync(
        DateOnly rateDate,
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        Guid? excludeId = null,
        CancellationToken ct = default
    )
    {
        var query = Context
            .Set<ExchangeRate>()
            .Where(x =>
                x.RateDate == rateDate
                && x.BaseCurrencyId == baseCurrencyId
                && x.TargetCurrencyId == targetCurrencyId
                && x.IsActive
            );

        if (excludeId.HasValue)
            query = query.Where(x => x.Id != excludeId.Value);

        return query.AnyAsync(ct);
    }
}
