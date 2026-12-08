using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sales.Application.Dashboard.Dtos;
using Sales.Application.Dashboard.Services;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Dashboard.Queries;

public sealed record GetSalesKpisQuery : SalesDashboardFilterQuery, IRequest<SalesKpisResponse>;

public sealed class GetSalesKpisQueryValidator : AbstractValidator<GetSalesKpisQuery>
{
    public GetSalesKpisQueryValidator()
    {
        RuleFor(x => x.From).NotEmpty().WithMessage("La fecha inicial es requerida.");
        RuleFor(x => x.To)
            .NotEmpty()
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage("La fecha final debe ser mayor o igual a la inicial.");
    }
}

public sealed class GetSalesKpisQueryHandler(
    IBookingRepository bookings,
    SalesDashboardCurrencyHelper currencyHelper,
    IValidator<GetSalesKpisQuery> validator
) : IRequestHandler<GetSalesKpisQuery, SalesKpisResponse>
{
    public async Task<SalesKpisResponse> Handle(GetSalesKpisQuery request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        // 1. Periodo actual
        var (fromUtc, toUtc) = SalesDashboardDateHelper.ToUtcRange(request.From, request.To);
        var baseQuery = bookings.Query().Where(b => b.CreatedAt >= fromUtc && b.CreatedAt <= toUtc);

        if (
            !string.IsNullOrWhiteSpace(request.SaleCurrency)
            && !request.SaleCurrency.Equals("all", StringComparison.OrdinalIgnoreCase)
        )
        {
            var currencyFilter = request.SaleCurrency.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(b => b.MainCurrency == currencyFilter);
        }

        var currentBookings = await baseQuery.AsNoTracking().ToListAsync(ct);
        var totalQuotesCount = currentBookings.Count;
        var confirmedBookings = currentBookings
            .Where(b => b.Status == Booking.StatusConfirmed)
            .ToList();

        var confirmedCount = confirmedBookings.Count;
        var totalPax = confirmedBookings.Sum(b => b.PaxCount);

        // Agrupación por moneda original
        var byCurrency = confirmedBookings
            .GroupBy(b => b.MainCurrency)
            .Select(g => new CurrencyAmountDto(g.Key, g.Sum(x => x.TotalAmount)))
            .ToList();

        // Conversión a moneda objetivo si se solicita
        decimal totalSales = 0m;
        foreach (var b in confirmedBookings)
        {
            var converted = await currencyHelper.ConvertAmountAsync(
                b.TotalAmount,
                b.MainCurrency,
                request.DisplayCurrency,
                request.RateSource,
                request.ManualRate,
                DateOnly.FromDateTime(b.CreatedAt.UtcDateTime),
                ct
            );
            totalSales += converted;
        }

        var conversionRate =
            totalQuotesCount > 0
                ? Math.Round((decimal)confirmedCount / totalQuotesCount * 100m, 1)
                : 0m;

        var averageTicket = confirmedCount > 0 ? Math.Round(totalSales / confirmedCount, 2) : 0m;

        var revPax = totalPax > 0 ? Math.Round(totalSales / totalPax, 2) : 0m;

        // 2. Periodo de comparación
        SalesKpiVariationsResponse? variations = null;
        var compRange = SalesDashboardDateHelper.GetComparisonRange(
            request.Comparison,
            request.From,
            request.To
        );

        if (compRange.HasValue)
        {
            var (prevFromUtc, prevToUtc) = SalesDashboardDateHelper.ToUtcRange(
                compRange.Value.CompFrom,
                compRange.Value.CompTo
            );

            var prevQuery = bookings
                .Query()
                .Where(b => b.CreatedAt >= prevFromUtc && b.CreatedAt <= prevToUtc);
            if (
                !string.IsNullOrWhiteSpace(request.SaleCurrency)
                && !request.SaleCurrency.Equals("all", StringComparison.OrdinalIgnoreCase)
            )
            {
                var currencyFilter = request.SaleCurrency.Trim().ToUpperInvariant();
                prevQuery = prevQuery.Where(b => b.MainCurrency == currencyFilter);
            }

            var prevBookings = await prevQuery.AsNoTracking().ToListAsync(ct);
            var prevQuotesCount = prevBookings.Count;
            var prevConfirmed = prevBookings
                .Where(b => b.Status == Booking.StatusConfirmed)
                .ToList();

            var prevConfirmedCount = prevConfirmed.Count;
            var prevTotalPax = prevConfirmed.Sum(b => b.PaxCount);

            decimal prevTotalSales = 0m;
            foreach (var b in prevConfirmed)
            {
                var converted = await currencyHelper.ConvertAmountAsync(
                    b.TotalAmount,
                    b.MainCurrency,
                    request.DisplayCurrency,
                    request.RateSource,
                    request.ManualRate,
                    DateOnly.FromDateTime(b.CreatedAt.UtcDateTime),
                    ct
                );
                prevTotalSales += converted;
            }

            var prevConversionRate =
                prevQuotesCount > 0
                    ? Math.Round((decimal)prevConfirmedCount / prevQuotesCount * 100m, 1)
                    : 0m;

            var prevAverageTicket =
                prevConfirmedCount > 0 ? Math.Round(prevTotalSales / prevConfirmedCount, 2) : 0m;

            variations = new SalesKpiVariationsResponse(
                SalesDashboardDateHelper.CalculateVariationPercentage(totalSales, prevTotalSales),
                SalesDashboardDateHelper.CalculateVariationPercentage(
                    confirmedCount,
                    prevConfirmedCount
                ),
                SalesDashboardDateHelper.CalculateVariationPercentage(
                    conversionRate,
                    prevConversionRate
                ),
                SalesDashboardDateHelper.CalculateVariationPercentage(
                    averageTicket,
                    prevAverageTicket
                ),
                SalesDashboardDateHelper.CalculateVariationPercentage(totalPax, prevTotalPax),
                compRange.Value.CompFrom,
                compRange.Value.CompTo
            );
        }

        return new SalesKpisResponse(
            totalSales,
            byCurrency,
            confirmedCount,
            totalQuotesCount,
            conversionRate,
            averageTicket,
            totalPax,
            revPax,
            variations
        );
    }
}
