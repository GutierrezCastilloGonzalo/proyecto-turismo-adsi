using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Passengers.Domain.Repositories;
using People.Domain.Entities;
using People.Domain.Enums;
using Sales.Application.Dashboard.Dtos;
using Sales.Application.Dashboard.Services;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Dashboard.Queries;

public sealed record GetCustomerDemographicsQuery
    : SalesDashboardFilterQuery,
        IRequest<CustomerDemographicsResponse>;

public sealed class GetCustomerDemographicsQueryValidator
    : AbstractValidator<GetCustomerDemographicsQuery>
{
    public GetCustomerDemographicsQueryValidator()
    {
        RuleFor(x => x.From).NotEmpty().WithMessage("La fecha inicial es requerida.");
        RuleFor(x => x.To)
            .NotEmpty()
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage("La fecha final debe ser mayor o igual a la inicial.");
    }
}

public sealed class GetCustomerDemographicsQueryHandler(
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    IPassengerRepository passengers,
    SalesDashboardCurrencyHelper currencyHelper,
    IValidator<GetCustomerDemographicsQuery> validator
) : IRequestHandler<GetCustomerDemographicsQuery, CustomerDemographicsResponse>
{
    public async Task<CustomerDemographicsResponse> Handle(
        GetCustomerDemographicsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (fromUtc, toUtc) = SalesDashboardDateHelper.ToUtcRange(request.From, request.To);
        var query = bookings
            .Query()
            .Include(b => b.Customer)
                .ThenInclude(c => c.Person)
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

        var confirmedList = await query.AsNoTracking().ToListAsync(ct);

        int nationalCount = 0;
        int internationalCount = 0;
        var customerIdsInPeriod = confirmedList.Select(b => b.CustomerId).Distinct().ToList();
        var confirmedBookingIds = confirmedList.Select(b => b.Id).Distinct().ToList();

        foreach (var b in confirmedList)
        {
            if (b.Customer?.Person is NaturalPerson naturalPerson)
            {
                if (naturalPerson.DocumentType == IdDocumentType.Dni)
                {
                    nationalCount++;
                }
                else
                {
                    internationalCount++;
                }
            }
            else
            {
                // Persona jurídica nacional por defecto o clasificado
                nationalCount++;
            }
        }

        var totalCustomers = nationalCount + internationalCount;
        var nationalPercentage =
            totalCustomers > 0 ? Math.Round((decimal)nationalCount / totalCustomers * 100m, 1) : 0m;
        var internationalPercentage =
            totalCustomers > 0
                ? Math.Round((decimal)internationalCount / totalCustomers * 100m, 1)
                : 0m;

        // Clientes nuevos vs recurrentes (contando reservas históricas de los clientes activos)
        int newCustomers = 0;
        int returningCustomers = 0;

        if (customerIdsInPeriod.Count > 0)
        {
            var customerBookingCounts = await bookings
                .Query()
                .Where(b =>
                    customerIdsInPeriod.Contains(b.CustomerId)
                    && b.Status == Booking.StatusConfirmed
                )
                .GroupBy(b => b.CustomerId)
                .Select(g => new { CustomerId = g.Key, Count = g.Count() })
                .AsNoTracking()
                .ToListAsync(ct);

            foreach (var item in customerBookingCounts)
            {
                if (item.Count > 1)
                {
                    returningCustomers++;
                }
                else
                {
                    newCustomers++;
                }
            }
        }

        // Top nacionalidades de los pasajeros que viajan en las reservas del periodo
        var topNationalities = new List<TopNationalityResponse>();

        if (confirmedBookingIds.Count > 0)
        {
            var rawPassengers = await passengers
                .Query()
                .Where(p =>
                    confirmedBookingIds.Contains(p.BookingId)
                    && p.Nationality != null
                    && p.Nationality != ""
                )
                .Select(p => new
                {
                    p.BookingId,
                    Nationality = p.Nationality!.Trim().ToUpperInvariant(),
                })
                .AsNoTracking()
                .ToListAsync(ct);

            // Calcular ventas totales convertidas por reserva
            decimal totalConvertedSales = 0m;
            var convertedByBooking = new Dictionary<Guid, decimal>();
            foreach (var b in confirmedList)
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
                convertedByBooking[b.Id] = converted;
                totalConvertedSales += converted;
            }

            var grouped = rawPassengers.GroupBy(p => p.Nationality);
            foreach (var group in grouped)
            {
                var natCode = group.Key;
                var paxCount = group.Count();

                var bookingIdsForNat = group.Select(p => p.BookingId).Distinct().ToList();

                var bookingCount = bookingIdsForNat.Count;
                decimal natSales = 0m;
                foreach (var bId in bookingIdsForNat)
                {
                    if (convertedByBooking.TryGetValue(bId, out var val))
                    {
                        natSales += val;
                    }
                }

                var percentage =
                    totalConvertedSales > 0m
                        ? Math.Round((natSales / totalConvertedSales) * 100m, 1)
                        : 0m;

                topNationalities.Add(
                    new TopNationalityResponse(
                        natCode,
                        paxCount,
                        bookingCount,
                        natSales,
                        percentage
                    )
                );
            }

            topNationalities = topNationalities
                .OrderByDescending(x => x.PaxCount)
                .ThenByDescending(x => x.TotalSales)
                .Take(30)
                .ToList();
        }

        return new CustomerDemographicsResponse(
            nationalCount,
            internationalCount,
            nationalPercentage,
            internationalPercentage,
            newCustomers,
            returningCustomers,
            topNationalities
        );
    }
}
