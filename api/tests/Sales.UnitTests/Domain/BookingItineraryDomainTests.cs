using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.UnitTests.Domain;

public sealed class BookingItineraryDomainTests
{
    private readonly Guid _bookingId = Guid.NewGuid();
    private readonly Guid _itemId = Guid.NewGuid();
    private readonly Guid _sourceId = Guid.NewGuid();

    private BookingItinerary Day(int day = 1, string title = "Cusco") =>
        new(_bookingId, _itemId, day, title, "<p>Llegada</p>", _sourceId);

    [Fact]
    public void Constructor_copies_template_data_and_is_not_edited()
    {
        var day = Day();

        Assert.Equal(_bookingId, day.BookingId);
        Assert.Equal(_itemId, day.BookingItemId);
        Assert.Equal(1, day.DayNumber);
        Assert.Equal("Cusco", day.Title);
        Assert.Equal("<p>Llegada</p>", day.Description);
        Assert.Equal(_sourceId, day.SourceItineraryId);
        Assert.False(day.IsEdited);
        Assert.True(day.IsActive);
    }

    [Fact]
    public void Manual_day_has_no_item_nor_source()
    {
        var day = new BookingItinerary(_bookingId, null, 3, "Día libre", null);

        Assert.Null(day.BookingItemId);
        Assert.Null(day.SourceItineraryId);
        Assert.Null(day.Description);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Day_must_be_positive(int dayNumber)
    {
        var ex = Assert.Throws<DomainException>(() => Day(dayNumber));
        Assert.Equal("El número de día debe ser mayor a cero.", ex.Message);
    }

    [Fact]
    public void Title_is_required()
    {
        var ex = Assert.Throws<DomainException>(() => Day(title: "  "));
        Assert.Equal("El título es obligatorio.", ex.Message);
    }

    [Fact]
    public void Title_has_max_length() =>
        Assert.Throws<DomainException>(() => Day(title: new string('x', 2001)));

    [Fact]
    public void Description_has_max_length() =>
        Assert.Throws<DomainException>(() =>
            new BookingItinerary(_bookingId, _itemId, 1, "x", new string('y', 10001))
        );

    [Fact]
    public void Update_marks_edited()
    {
        var day = Day();

        day.Update("Cusco personalizado", null);

        Assert.Equal("Cusco personalizado", day.Title);
        Assert.Null(day.Description);
        Assert.True(day.IsEdited);
    }

    [Fact]
    public void SetDayNumber_does_not_mark_edited()
    {
        var day = Day();

        day.SetDayNumber(5);

        Assert.Equal(5, day.DayNumber);
        Assert.False(day.IsEdited);
    }

    [Fact]
    public void MarkEdited_is_idempotent()
    {
        var day = Day();

        day.MarkEdited();
        day.MarkEdited();

        Assert.True(day.IsEdited);
    }
}

public sealed class BookingItineraryCostDomainTests
{
    private readonly Guid _dayId = Guid.NewGuid();
    private readonly Guid _serviceId = Guid.NewGuid();
    private readonly Guid _currencyId = Guid.NewGuid();

    [Fact]
    public void PerPerson_with_price_and_currency_succeeds()
    {
        var cost = new BookingItineraryCost(
            _dayId,
            _serviceId,
            null,
            BookingItineraryCost.BillingUnits.PerPerson,
            4m,
            50m,
            _currencyId
        );

        Assert.Equal("PER_PERSON", cost.BillingUnit);
        Assert.Equal(50m, cost.UnitPrice);
        Assert.Equal(200m, cost.LineTotal);
        Assert.Equal(50m, cost.PerPaxShare(4));
        Assert.Null(cost.SupplierId);
    }

    [Fact]
    public void PerLot_prorates_total_over_pax()
    {
        var cost = new BookingItineraryCost(
            _dayId,
            _serviceId,
            null,
            BookingItineraryCost.BillingUnits.PerLot,
            1m,
            300m,
            _currencyId
        );

        Assert.Equal(300m, cost.LineTotal);
        Assert.Equal(75m, cost.PerPaxShare(4));
    }

    [Fact]
    public void PerRoomNight_totals_rooms_times_nights()
    {
        var cost = new BookingItineraryCost(
            _dayId,
            _serviceId,
            null,
            BookingItineraryCost.BillingUnits.PerRoomNight,
            6m,
            120m,
            _currencyId
        );

        Assert.Equal(720m, cost.LineTotal);
        Assert.Equal(180m, cost.PerPaxShare(4));
    }

    [Fact]
    public void Free_must_not_have_price()
    {
        var ex = Assert.Throws<DomainException>(() =>
            new BookingItineraryCost(
                _dayId,
                _serviceId,
                null,
                BookingItineraryCost.BillingUnits.Free,
                1m,
                10m,
                null
            )
        );
        Assert.Equal("Un costo gratuito no debe tener precio ni moneda.", ex.Message);
    }

    [Fact]
    public void PerLot_requires_currency()
    {
        var ex = Assert.Throws<DomainException>(() =>
            new BookingItineraryCost(
                _dayId,
                _serviceId,
                null,
                BookingItineraryCost.BillingUnits.PerLot,
                1m,
                10m,
                null
            )
        );
        Assert.Equal("La moneda es obligatoria salvo en FREE.", ex.Message);
    }

    [Fact]
    public void Unknown_billing_unit_is_rejected() =>
        Assert.Throws<DomainException>(() =>
            new BookingItineraryCost(_dayId, _serviceId, null, "HOURLY", 1m, 10m, _currencyId)
        );

    [Fact]
    public void Negative_price_is_rejected() =>
        Assert.Throws<DomainException>(() =>
            new BookingItineraryCost(
                _dayId,
                _serviceId,
                null,
                BookingItineraryCost.BillingUnits.PerPerson,
                1m,
                -1m,
                _currencyId
            )
        );

    [Fact]
    public void Update_replaces_all_fields()
    {
        var cost = new BookingItineraryCost(
            _dayId,
            _serviceId,
            null,
            BookingItineraryCost.BillingUnits.PerPerson,
            1m,
            50m,
            _currencyId
        );
        var supplier = Guid.NewGuid();

        cost.Update(
            _serviceId,
            supplier,
            BookingItineraryCost.BillingUnits.PerLot,
            1m,
            300m,
            _currencyId
        );

        Assert.Equal(supplier, cost.SupplierId);
        Assert.Equal("PER_LOT", cost.BillingUnit);
        Assert.Equal(300m, cost.UnitPrice);
        Assert.Equal(300m, cost.LineTotal);
    }
}
