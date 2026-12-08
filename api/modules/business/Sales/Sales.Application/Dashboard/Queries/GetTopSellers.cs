using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sales.Application.Dashboard.Dtos;
using Sales.Application.Dashboard.Services;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Dashboard.Queries;

public sealed record GetTopSellersQuery
    : SalesDashboardFilterQuery,
        IRequest<IReadOnlyList<TopSellerItemResponse>>;

public sealed class GetTopSellersQueryValidator : AbstractValidator<GetTopSellersQuery>
{
    public GetTopSellersQueryValidator()
    {
        RuleFor(x => x.From).NotEmpty().WithMessage("La fecha inicial es requerida.");
        RuleFor(x => x.To)
            .NotEmpty()
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage("La fecha final debe ser mayor o igual a la inicial.");
    }
}

public sealed class GetTopSellersQueryHandler(
    IBookingRepository bookings,
    SalesDashboardCurrencyHelper currencyHelper,
    IValidator<GetTopSellersQuery> validator
) : IRequestHandler<GetTopSellersQuery, IReadOnlyList<TopSellerItemResponse>>
{
    public async Task<IReadOnlyList<TopSellerItemResponse>> Handle(
        GetTopSellersQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (fromUtc, toUtc) = SalesDashboardDateHelper.ToUtcRange(request.From, request.To);
        var query = bookings
            .Query()
            .Include(b => b.Seller)
                .ThenInclude(s => s.Person)
            .Where(b => b.CreatedAt >= fromUtc && b.CreatedAt <= toUtc);

        if (
            !string.IsNullOrWhiteSpace(request.SaleCurrency)
            && !request.SaleCurrency.Equals("all", StringComparison.OrdinalIgnoreCase)
        )
        {
            var currencyFilter = request.SaleCurrency.Trim().ToUpperInvariant();
            query = query.Where(b => b.MainCurrency == currencyFilter);
        }

        var list = await query.AsNoTracking().ToListAsync(ct);

        var grouped = list.GroupBy(b => b.SellerId);
        var result = new List<TopSellerItemResponse>();

        foreach (var group in grouped)
        {
            var first = group.First();
            var sellerName = first.Seller?.Person?.DisplayName ?? "Sin asesor";
            var totalQuotes = group.Count();
            var confirmed = group.Where(b => b.Status == Booking.StatusConfirmed).ToList();
            var confirmedCount = confirmed.Count;
            var totalPax = confirmed.Sum(b => b.PaxCount);

            decimal totalSales = 0m;
            foreach (var b in confirmed)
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
                totalQuotes > 0 ? Math.Round((decimal)confirmedCount / totalQuotes * 100m, 1) : 0m;

            result.Add(
                new TopSellerItemResponse(
                    group.Key,
                    sellerName,
                    totalQuotes,
                    confirmedCount,
                    conversionRate,
                    totalSales,
                    totalPax
                )
            );
        }

        return result.OrderByDescending(x => x.TotalSales).ToList();
    }
}
