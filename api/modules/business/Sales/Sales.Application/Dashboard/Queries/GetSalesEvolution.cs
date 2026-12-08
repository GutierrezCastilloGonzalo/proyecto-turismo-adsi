using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sales.Application.Dashboard.Dtos;
using Sales.Application.Dashboard.Services;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Dashboard.Queries;

public sealed record GetSalesEvolutionQuery
    : SalesDashboardFilterQuery,
        IRequest<IReadOnlyList<SalesEvolutionPointResponse>>;

public sealed class GetSalesEvolutionQueryValidator : AbstractValidator<GetSalesEvolutionQuery>
{
    public GetSalesEvolutionQueryValidator()
    {
        RuleFor(x => x.From).NotEmpty().WithMessage("La fecha inicial es requerida.");
        RuleFor(x => x.To)
            .NotEmpty()
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage("La fecha final debe ser mayor o igual a la inicial.");
    }
}

public sealed class GetSalesEvolutionQueryHandler(
    IBookingRepository bookings,
    SalesDashboardCurrencyHelper currencyHelper,
    IValidator<GetSalesEvolutionQuery> validator
) : IRequestHandler<GetSalesEvolutionQuery, IReadOnlyList<SalesEvolutionPointResponse>>
{
    public async Task<IReadOnlyList<SalesEvolutionPointResponse>> Handle(
        GetSalesEvolutionQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (fromUtc, toUtc) = SalesDashboardDateHelper.ToUtcRange(request.From, request.To);
        var query = bookings
            .Query()
            .Where(b =>
                b.Status == Booking.StatusConfirmed
                && b.CreatedAt >= fromUtc
                && b.CreatedAt <= toUtc
            );

        if (
            !string.IsNullOrWhiteSpace(request.SaleCurrency)
            && !request.SaleCurrency.Equals("all", StringComparison.OrdinalIgnoreCase)
        )
        {
            var currencyFilter = request.SaleCurrency.Trim().ToUpperInvariant();
            query = query.Where(b => b.MainCurrency == currencyFilter);
        }

        var rawItems = await query
            .AsNoTracking()
            .Select(b => new
            {
                b.CreatedAt,
                b.TotalAmount,
                b.MainCurrency,
                b.PaxCount,
            })
            .ToListAsync(ct);

        // Agrupar en memoria por fecha (DateOnly)
        var groupedByDate = rawItems
            .GroupBy(b => DateOnly.FromDateTime(b.CreatedAt.UtcDateTime))
            .OrderBy(g => g.Key)
            .ToList();

        // Determinar moneda objetivo de consolidación para el eje continuo del gráfico:
        // 1. Si el usuario eligió una moneda de visualización (ej: PEN, USD, EUR), esa manda.
        // 2. Si eligió filtrar por una moneda de venta (ej: PEN), esa manda.
        // 3. Si está en "all" y "original", consolidamos a USD como divisa base operativa.
        string targetConsolidationCurrency;
        if (
            !string.IsNullOrWhiteSpace(request.DisplayCurrency)
            && !request.DisplayCurrency.Equals("original", StringComparison.OrdinalIgnoreCase)
        )
        {
            targetConsolidationCurrency = request.DisplayCurrency.Trim().ToUpperInvariant();
        }
        else if (
            !string.IsNullOrWhiteSpace(request.SaleCurrency)
            && !request.SaleCurrency.Equals("all", StringComparison.OrdinalIgnoreCase)
        )
        {
            targetConsolidationCurrency = request.SaleCurrency.Trim().ToUpperInvariant();
        }
        else
        {
            targetConsolidationCurrency = "USD";
        }

        var result = new List<SalesEvolutionPointResponse>();

        foreach (var dayGroup in groupedByDate)
        {
            var dayDate = dayGroup.Key;
            decimal dayTotalSales = 0m;

            // Agrupar las ventas del día por moneda original
            var currencyGroups = dayGroup
                .GroupBy(b => b.MainCurrency)
                .Select(cg => new
                {
                    Currency = cg.Key,
                    Amount = cg.Sum(x => x.TotalAmount),
                    Count = cg.Count(),
                })
                .ToList();

            var breakdowns = new List<CurrencyDailyBreakdown>();

            foreach (var cg in currencyGroups)
            {
                breakdowns.Add(
                    new CurrencyDailyBreakdown(cg.Currency, Math.Round(cg.Amount, 2), cg.Count)
                );

                // Convertir cada subtotal a la moneda de consolidación
                var converted = await currencyHelper.ConvertAmountAsync(
                    cg.Amount,
                    cg.Currency,
                    targetConsolidationCurrency,
                    request.RateSource,
                    request.ManualRate,
                    dayDate,
                    ct
                );

                dayTotalSales += converted;
            }

            result.Add(
                new SalesEvolutionPointResponse(
                    dayDate,
                    Math.Round(dayTotalSales, 2),
                    dayGroup.Count(),
                    dayGroup.Sum(b => b.PaxCount),
                    breakdowns
                )
            );
        }

        return result;
    }
}
