using Sales.Application.Bookings.Itineraries;
using Sales.Domain.Entities;

namespace Sales.UnitTests.Application;

public sealed class BookingItineraryClonerTests
{
    private static BookingItinerary Day(int n) => new(Guid.NewGuid(), null, n, $"Día {n}", null);

    [Fact]
    public void NeedsRenumber_is_false_when_already_sequential() =>
        Assert.False(BookingItineraryCloner.NeedsRenumber([Day(1), Day(2), Day(3)]));

    [Fact]
    public void NeedsRenumber_is_true_after_removing_the_middle() =>
        Assert.True(BookingItineraryCloner.NeedsRenumber([Day(1), Day(3)]));

    [Fact]
    public void NeedsRenumber_is_true_when_order_changed() =>
        Assert.True(BookingItineraryCloner.NeedsRenumber([Day(2), Day(1)]));

    [Fact]
    public void Temporary_days_are_positive_and_distinct()
    {
        var temps = Enumerable.Range(0, 5).Select(BookingItineraryCloner.TemporaryDay).ToList();

        Assert.All(temps, t => Assert.True(t > 0));
        Assert.Equal(temps.Count, temps.Distinct().Count());
        Assert.True(temps.Min() > 10_000);
    }
}
