using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sales.Application.Dashboard.Dtos;
using Sales.Application.Dashboard.Services;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Dashboard.Queries;

public sealed record GetSalesCurrencyDistributionQuery
    : SalesDashboardFilterQuery,
        IRequest<IReadOnlyList<CurrencyDistributionItemResponse>>;

public sealed class GetSalesCurrencyDistributionQueryValidator
    : AbstractValidator<GetSalesCurrencyDistributionQuery>
{
    public GetSalesCurrencyDistributionQueryValidator()
    {
        RuleFor(x => x.From).NotEmpty().WithMessage("La fecha inicial es requerida.");
        RuleFor(x => x.To)
            .NotEmpty()
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage("La fecha final debe ser mayor o igual a la inicial.");
    }
}

public sealed class GetSalesCurrencyDistributionQueryHandler(
    IBookingRepository bookings,
    IValidator<GetSalesCurrencyDistributionQuery> validator
)
    : IRequestHandler<
        GetSalesCurrencyDistributionQuery,
        IReadOnlyList<CurrencyDistributionItemResponse>
    >
{
    public async Task<IReadOnlyList<CurrencyDistributionItemResponse>> Handle(
        GetSalesCurrencyDistributionQuery request,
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

        var confirmed = await query.AsNoTracking().ToListAsync(ct);
        var totalCount = confirmed.Count;

        if (totalCount == 0)
        {
            return [];
        }

        return confirmed
            .GroupBy(b => b.MainCurrency)
            .Select(g =>
            {
                var count = g.Count();
                var percentage = Math.Round((decimal)count / totalCount * 100m, 1);
                var totalAmount = g.Sum(x => x.TotalAmount);
                return new CurrencyDistributionItemResponse(g.Key, totalAmount, count, percentage);
            })
            .OrderByDescending(x => x.BookingCount)
            .ToList();
    }
}
