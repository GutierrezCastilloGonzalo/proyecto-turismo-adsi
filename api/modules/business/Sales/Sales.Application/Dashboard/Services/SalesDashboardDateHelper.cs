namespace Sales.Application.Dashboard.Services;

public static class SalesDashboardDateHelper
{
    public static (DateOnly CompFrom, DateOnly CompTo)? GetComparisonRange(
        string? comparison,
        DateOnly from,
        DateOnly to
    )
    {
        if (
            string.IsNullOrWhiteSpace(comparison)
            || comparison.Equals("none", StringComparison.OrdinalIgnoreCase)
        )
            return null;

        var normalized = comparison.Trim().ToLowerInvariant();
        if (
            normalized
            is "lastyear"
                or "same_period_last_year"
                or "last_year"
                or "sameperiodlastyear"
        )
        {
            return (from.AddYears(-1), to.AddYears(-1));
        }

        var length = (to.DayNumber - from.DayNumber) + 1;
        if (length <= 0)
            return null;

        var compTo = from.AddDays(-1);
        var compFrom = compTo.AddDays(-(length - 1));
        return (compFrom, compTo);
    }

    public static (DateTimeOffset FromUtc, DateTimeOffset ToUtc) ToUtcRange(
        DateOnly from,
        DateOnly to
    )
    {
        var fromUtc = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var toUtc = new DateTimeOffset(to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));
        return (fromUtc, toUtc);
    }

    public static decimal? CalculateVariationPercentage(decimal current, decimal previous)
    {
        if (previous == 0m)
        {
            if (current == 0m)
                return 0m;
            return 100m;
        }

        return Math.Round(((current - previous) / previous) * 100m, 1);
    }
}
