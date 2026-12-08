using Sales.Domain.Entities;
using Sales.Domain.Events;
using Setup.Domain.Exceptions;

namespace Sales.UnitTests.Domain;

public sealed class BookingDomainTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Guid _sellerId = Guid.NewGuid();
    private readonly Guid _languageId = Guid.NewGuid();

    private Booking CreateBooking(
        string? name = null,
        DateOnly? travelDate = null,
        int paxCount = 2
    ) =>
        new("BK-2026-0001", _customerId, _sellerId, _languageId, "PEN", paxCount, name, travelDate);

    /// <summary>Reserva lista para confirmar: con fecha y con línea de tour.</summary>
    private Booking CreateConfirmable() => CreateBooking(travelDate: Today);

    [Fact]
    public void Constructor_WithValidData_StartsInQuoteWithZeroTotal()
    {
        var booking = CreateBooking();

        Assert.Equal(Booking.StatusQuote, booking.Status);
        Assert.Equal(0m, booking.TotalAmount);
        Assert.True(booking.CanEdit);
        Assert.Equal("PEN", booking.MainCurrency);
        Assert.Null(booking.TravelDate);
    }

    [Fact]
    public void Constructor_WithoutName_UsesCodeAsPlaceholder()
    {
        var booking = CreateBooking();

        Assert.Equal("BK-2026-0001", booking.Name);
        Assert.False(booking.NameIsCustom);
    }

    [Fact]
    public void Constructor_WithName_MarksItAsCustom()
    {
        var booking = CreateBooking(name: "  Luna de miel Cusco  ");

        Assert.Equal("Luna de miel Cusco", booking.Name);
        Assert.True(booking.NameIsCustom);
    }

    [Fact]
    public void Constructor_WithNonThreeLetterCurrency_ThrowsDomainException() =>
        Assert.Throws<DomainException>(() =>
            new Booking("BK-2026-0002", _customerId, _sellerId, _languageId, "SOLES", 2)
        );

    [Fact]
    public void Rename_MarksCustomAndTrims()
    {
        var booking = CreateBooking();

        booking.Rename("  Paquete sur ");

        Assert.Equal("Paquete sur", booking.Name);
        Assert.True(booking.NameIsCustom);
    }

    [Fact]
    public void Rename_WithBlank_ThrowsDomainException()
    {
        var booking = CreateBooking();

        var ex = Assert.Throws<DomainException>(() => booking.Rename("   "));
        Assert.Equal("El nombre del paquete es obligatorio.", ex.Message);
    }

    [Fact]
    public void Rename_WithTooLongName_ThrowsDomainException()
    {
        var booking = CreateBooking();

        Assert.Throws<DomainException>(() => booking.Rename(new string('x', 201)));
    }

    [Fact]
    public void SetGeneratedName_WhenNotCustom_Replaces()
    {
        var booking = CreateBooking();

        booking.SetGeneratedName("Cusco + Arequipa");

        Assert.Equal("Cusco + Arequipa", booking.Name);
        Assert.False(booking.NameIsCustom);
    }

    [Fact]
    public void SetGeneratedName_WhenCustom_DoesNotOverwrite()
    {
        var booking = CreateBooking(name: "Mío");

        booking.SetGeneratedName("Cusco + Arequipa");

        Assert.Equal("Mío", booking.Name);
    }

    [Fact]
    public void SetGeneratedName_WithBlank_FallsBackToCode()
    {
        var booking = CreateBooking();
        booking.SetGeneratedName("Cusco");

        booking.SetGeneratedName("");

        Assert.Equal("BK-2026-0001", booking.Name);
    }

    [Fact]
    public void ClearCustomName_AllowsRegeneration()
    {
        var booking = CreateBooking(name: "Mío");

        booking.ClearCustomName();
        booking.SetGeneratedName("Cusco");

        Assert.False(booking.NameIsCustom);
        Assert.Equal("Cusco", booking.Name);
    }

    [Fact]
    public void SetTravelDate_WhileInQuote_Succeeds()
    {
        var booking = CreateBooking();

        booking.SetTravelDate(Today.AddDays(5));

        Assert.Equal(Today.AddDays(5), booking.TravelDate);
    }

    [Fact]
    public void SetTravelDate_AfterConfirm_ThrowsDomainException()
    {
        var booking = CreateConfirmable();
        booking.Confirm(hasTourLine: true);

        Assert.Throws<DomainException>(() => booking.SetTravelDate(Today.AddDays(1)));
    }

    [Fact]
    public void Confirm_FromQuote_MovesToConfirmed()
    {
        var booking = CreateConfirmable();

        booking.Confirm(hasTourLine: true);

        Assert.Equal(Booking.StatusConfirmed, booking.Status);
        Assert.False(booking.CanEdit);
    }

    [Fact]
    public void Confirm_WithoutTravelDate_ThrowsDomainException()
    {
        var booking = CreateBooking();

        var ex = Assert.Throws<DomainException>(() => booking.Confirm(hasTourLine: true));
        Assert.Equal("La fecha de viaje es obligatoria para confirmar.", ex.Message);
    }

    [Fact]
    public void Confirm_WithoutTourLine_ThrowsDomainException()
    {
        var booking = CreateConfirmable();

        var ex = Assert.Throws<DomainException>(() => booking.Confirm(hasTourLine: false));
        Assert.Equal("No se puede confirmar un paquete sin ningún tour.", ex.Message);
    }

    [Fact]
    public void Confirm_FromConfirmed_ThrowsDomainException()
    {
        var booking = CreateConfirmable();
        booking.Confirm(hasTourLine: true);

        Assert.Throws<DomainException>(() => booking.Confirm(hasTourLine: true));
    }

    [Fact]
    public void Confirm_FromCancelled_ThrowsDomainException()
    {
        var booking = CreateConfirmable();
        booking.Cancel();

        Assert.Throws<DomainException>(() => booking.Confirm(hasTourLine: true));
    }

    [Fact]
    public void Cancel_FromQuote_MovesToCancelled()
    {
        var booking = CreateBooking();

        booking.Cancel();

        Assert.Equal(Booking.StatusCancelled, booking.Status);
    }

    [Fact]
    public void Cancel_FromConfirmed_MovesToCancelled()
    {
        var booking = CreateConfirmable();
        booking.Confirm(hasTourLine: true);

        booking.Cancel();

        Assert.Equal(Booking.StatusCancelled, booking.Status);
    }

    [Fact]
    public void Cancel_RaisesBookingCancelledEvent()
    {
        var booking = CreateBooking();

        booking.Cancel();

        var raised = Assert.IsType<BookingCancelledEvent>(
            Assert.Single(booking.PullDomainEvents())
        );
        Assert.Equal(booking.Id, raised.BookingId);
    }

    [Fact]
    public void Revive_RaisesNoEvent()
    {
        var booking = CreateBooking();
        booking.Cancel();
        booking.PullDomainEvents();

        booking.Revive();

        Assert.Empty(booking.PullDomainEvents());
    }

    [Fact]
    public void Cancel_FromCancelled_ThrowsDomainException()
    {
        var booking = CreateBooking();
        booking.Cancel();

        Assert.Throws<DomainException>(() => booking.Cancel());
    }

    [Fact]
    public void Update_WhileInQuote_Succeeds()
    {
        var booking = CreateBooking();
        var newCustomerId = Guid.NewGuid();

        booking.Update(newCustomerId, _languageId, "USD", Today.AddDays(10));

        Assert.Equal(newCustomerId, booking.CustomerId);
        Assert.Equal("USD", booking.MainCurrency);
        Assert.Equal(Today.AddDays(10), booking.TravelDate);
    }

    [Fact]
    public void Update_CanClearTravelDate()
    {
        var booking = CreateBooking(travelDate: Today);

        booking.Update(_customerId, _languageId, "PEN", null);

        Assert.Null(booking.TravelDate);
    }

    [Fact]
    public void Update_AfterConfirm_ThrowsDomainException()
    {
        var booking = CreateConfirmable();
        booking.Confirm(hasTourLine: true);

        Assert.Throws<DomainException>(() =>
            booking.Update(_customerId, _languageId, "PEN", Today)
        );
    }

    [Fact]
    public void RecalculateTotal_WithNegativeAmount_ThrowsDomainException()
    {
        var booking = CreateBooking();

        Assert.Throws<DomainException>(() => booking.RecalculateTotal(-1m));
    }

    [Fact]
    public void Constructor_WithPaxCount_SetsIt()
    {
        var booking = CreateBooking(paxCount: 5);

        Assert.Equal(5, booking.PaxCount);
    }

    [Fact]
    public void Constructor_WithZeroPax_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => CreateBooking(paxCount: 0));

        Assert.Equal("El PAX debe ser mayor a 0.", ex.Message);
    }

    [Fact]
    public void SetPaxCount_InQuote_UpdatesIt()
    {
        var booking = CreateBooking(paxCount: 2);

        booking.SetPaxCount(5);

        Assert.Equal(5, booking.PaxCount);
    }

    [Fact]
    public void SetPaxCount_WithZero_ThrowsDomainException()
    {
        var booking = CreateBooking();

        Assert.Throws<DomainException>(() => booking.SetPaxCount(0));
    }

    [Fact]
    public void SetPaxCount_AfterConfirm_ThrowsDomainException()
    {
        var booking = CreateConfirmable();
        booking.Confirm(hasTourLine: true);

        var ex = Assert.Throws<DomainException>(() => booking.SetPaxCount(5));

        Assert.Equal(
            "Solo se puede cambiar el PAX de una cotización en estado Cotización.",
            ex.Message
        );
    }

    [Fact]
    public void CheckPaxOverflows_ReturnsOnlyLinesAbovePax()
    {
        var booking = CreateBooking(paxCount: 5);
        var ok = Guid.NewGuid();
        var over = Guid.NewGuid();

        var result = booking.CheckPaxOverflows([(ok, 5), (over, 6)]);

        Assert.Equal([over], result);
    }

    [Fact]
    public void RevertToQuote_FromConfirmed_ReturnsToQuote()
    {
        var booking = CreateConfirmable();
        booking.Confirm(hasTourLine: true);

        booking.RevertToQuote(Guid.NewGuid());

        Assert.Equal(Booking.StatusQuote, booking.Status);
        Assert.True(booking.CanEdit);
    }

    [Fact]
    public void RevertToQuote_FromQuote_ThrowsDomainException()
    {
        var booking = CreateBooking();

        var ex = Assert.Throws<DomainException>(() => booking.RevertToQuote(Guid.NewGuid()));

        Assert.Equal("Solo se puede revertir una reserva que esté confirmada.", ex.Message);
    }

    [Fact]
    public void RevertToQuote_WithoutAuditId_ThrowsDomainException()
    {
        var booking = CreateConfirmable();
        booking.Confirm(hasTourLine: true);

        Assert.Throws<DomainException>(() => booking.RevertToQuote(Guid.Empty));
    }

    [Fact]
    public void Revive_FromCancelled_ReturnsToQuote()
    {
        var booking = CreateBooking();
        booking.Cancel();

        booking.Revive();

        Assert.Equal(Booking.StatusQuote, booking.Status);
        Assert.True(booking.CanEdit);
    }

    [Fact]
    public void Revive_FromQuote_ThrowsDomainException()
    {
        var booking = CreateBooking();

        var ex = Assert.Throws<DomainException>(() => booking.Revive());

        Assert.Equal("Solo se puede revivir una reserva que esté cancelada.", ex.Message);
    }
}
