using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sales.Application.Dashboard.Dtos;
using Sales.Application.Dashboard.Services;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Dashboard.Queries;

public sealed record GetTopToursQuery
    : SalesDashboardFilterQuery,
        IRequest<IReadOnlyList<TopTourItemResponse>>;

public sealed class GetTopToursQueryValidator : AbstractValidator<GetTopToursQuery>
{
    public GetTopToursQueryValidator()
    {
        RuleFor(x => x.From).NotEmpty().WithMessage("La fecha inicial es requerida.");
        RuleFor(x => x.To)
            .NotEmpty()
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage("La fecha final debe ser mayor o igual a la inicial.");
    }
}

public sealed class GetTopToursQueryHandler(
    IBookingItemRepository bookingItems,
    SalesDashboardCurrencyHelper currencyHelper,
    IValidator<GetTopToursQuery> validator
) : IRequestHandler<GetTopToursQuery, IReadOnlyList<TopTourItemResponse>>
{
    public async Task<IReadOnlyList<TopTourItemResponse>> Handle(
        GetTopToursQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (fromUtc, toUtc) = SalesDashboardDateHelper.ToUtcRange(request.From, request.To);
        var query = bookingItems
            .Query()
            .Include(bi => bi.Booking)
            .Where(bi =>
                bi.Booking.Status == Booking.StatusConfirmed
                && bi.Booking.CreatedAt >= fromUtc
                && bi.Booking.CreatedAt <= toUtc
                && bi.TourVariantId != null
            );

        if (
            !string.IsNullOrWhiteSpace(request.SaleCurrency)
            && !request.SaleCurrency.Equals("all", StringComparison.OrdinalIgnoreCase)
        )
        {
            var currencyFilter = request.SaleCurrency.Trim().ToUpperInvariant();
            query = query.Where(bi => bi.Booking.MainCurrency == currencyFilter);
        }

        var items = await query.AsNoTracking().ToListAsync(ct);

        var grouped = items.GroupBy(bi => bi.TourId);
        var result = new List<TopTourItemResponse>();

        foreach (var group in grouped)
        {
            var first = group.First();
            var tourName = first.TourName;
            var bookingCount = group.Select(x => x.BookingId).Distinct().Count();
            var totalPax = group.Sum(x => x.Quantity);
            var customizedCount = group.Count(x => x.IsCustomized);

            decimal totalRevenue = 0m;
            foreach (var item in group)
            {
                var converted = await currencyHelper.ConvertAmountAsync(
                    item.Subtotal,
                    item.OriginalCurrency,
                    request.DisplayCurrency,
                    request.RateSource,
                    request.ManualRate,
                    item.RateDate ?? DateOnly.FromDateTime(item.CreatedAt.UtcDateTime),
                    ct
                );
                totalRevenue += converted;
            }

            var currencyResult =
                !string.IsNullOrWhiteSpace(request.DisplayCurrency)
                && !request.DisplayCurrency.Equals("original", StringComparison.OrdinalIgnoreCase)
                    ? request.DisplayCurrency
                    : first.OriginalCurrency;

            result.Add(
                new TopTourItemResponse(
                    group.Key,
                    tourName,
                    bookingCount,
                    totalPax,
                    totalRevenue,
                    currencyResult,
                    customizedCount
                )
            );
        }

        return result.OrderByDescending(x => x.TotalRevenue).Take(10).ToList();
    }
}
