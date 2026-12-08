namespace Sales.Application.Dashboard.Dtos;

public record SalesDashboardFilterQuery
{
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public string? SaleCurrency { get; init; }
    public string? DisplayCurrency { get; init; }
    public string? RateSource { get; init; }
    public decimal? ManualRate { get; init; }
    public string? Comparison { get; init; }
}

public sealed record CurrencyAmountDto(string Currency, decimal Amount);

public sealed record SalesKpiVariationsResponse(
    decimal? TotalSalesPercentage,
    decimal? ConfirmedBookingsPercentage,
    decimal? ConversionRatePercentage,
    decimal? AverageTicketPercentage,
    decimal? TotalPaxPercentage,
    DateOnly ComparisonFrom,
    DateOnly ComparisonTo
);

public sealed record SalesKpisResponse(
    decimal TotalSales,
    IReadOnlyList<CurrencyAmountDto> TotalSalesByCurrency,
    int ConfirmedBookingsCount,
    int TotalQuotesCount,
    decimal ConversionRate,
    decimal AverageTicket,
    int TotalPax,
    decimal RevPax,
    SalesKpiVariationsResponse? Variations
);

public sealed record CurrencyDailyBreakdown(string Currency, decimal Amount, int BookingCount);

public sealed record SalesEvolutionPointResponse(
    DateOnly Date,
    decimal TotalSales,
    int BookingCount,
    int PaxCount,
    IReadOnlyList<CurrencyDailyBreakdown> ByCurrency
);

public sealed record CurrencyDistributionItemResponse(
    string Currency,
    decimal TotalAmount,
    int BookingCount,
    decimal Percentage
);

public sealed record TopSellerItemResponse(
    Guid SellerId,
    string SellerName,
    int TotalQuotes,
    int ConfirmedBookings,
    decimal ConversionRate,
    decimal TotalSales,
    int TotalPax
);

public sealed record TopTourItemResponse(
    Guid TourId,
    string TourName,
    int BookingCount,
    int TotalPax,
    decimal TotalRevenue,
    string Currency,
    int CustomizedCount
);

public sealed record TopNationalityResponse(
    string Country,
    int PaxCount,
    int BookingCount = 0,
    decimal TotalSales = 0m,
    decimal Percentage = 0m
);

public sealed record CustomerDemographicsResponse(
    int NationalCount,
    int InternationalCount,
    decimal NationalPercentage,
    decimal InternationalPercentage,
    int NewCustomersCount,
    int ReturningCustomersCount,
    IReadOnlyList<TopNationalityResponse> TopNationalities
);
