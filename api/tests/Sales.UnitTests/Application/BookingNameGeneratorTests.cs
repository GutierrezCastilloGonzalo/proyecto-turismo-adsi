using Sales.Application.Bookings;

namespace Sales.UnitTests.Application;

public sealed class BookingNameGeneratorTests
{
    [Fact]
    public void Single_tour_is_its_name() =>
        Assert.Equal("Cusco", BookingNameGenerator.Generate(["Cusco"]));

    [Fact]
    public void Several_tours_join_in_order() =>
        Assert.Equal(
            "Cusco + Arequipa + Puno",
            BookingNameGenerator.Generate(["Cusco", "Arequipa", "Puno"])
        );

    [Fact]
    public void Repeated_tour_appears_once() =>
        Assert.Equal(
            "Cusco + Arequipa",
            BookingNameGenerator.Generate(["Cusco", "Arequipa", "cusco"])
        );

    [Fact]
    public void Empty_returns_null() => Assert.Null(BookingNameGenerator.Generate([]));

    [Fact]
    public void Blank_names_are_skipped() =>
        Assert.Equal("Cusco", BookingNameGenerator.Generate(["  ", "Cusco", ""]));
}
