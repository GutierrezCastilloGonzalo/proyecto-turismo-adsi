using Billing.Application.Payments;
using Billing.Domain.Enums;
using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Billing.UnitTests.Application;

public sealed class PaymentPolicyTests
{
    private static Booking BookingWith(string status)
    {
        var booking = new Booking(
            "RES-0001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "USD",
            2,
            travelDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
        );

        if (status == Booking.StatusConfirmed)
            booking.Confirm(hasTourLine: true);
        if (status == Booking.StatusCancelled)
            booking.Cancel();

        return booking;
    }

    // ── Estado de la reserva ─────────────────────────────────────────────────

    [Theory]
    [InlineData(Booking.StatusQuote)]
    [InlineData(Booking.StatusConfirmed)]
    public void AcceptsPayments_InQuoteAndConfirmed(string status)
    {
        // Cobrar en cotización es válido a propósito: el depósito suele ser lo que confirma la venta.
        PaymentPolicy.EnsureBookingAcceptsPayments(BookingWith(status));
    }

    [Fact]
    public void RejectsPayments_WhenCancelled() =>
        Assert.Throws<ConflictException>(() =>
            PaymentPolicy.EnsureBookingAcceptsPayments(BookingWith(Booking.StatusCancelled))
        );

    // ── Forma de pago ────────────────────────────────────────────────────────

    [Theory]
    [InlineData("Cash", PaymentMethod.Cash)]
    [InlineData("transfer", PaymentMethod.Transfer)]
    [InlineData("CARD", PaymentMethod.Card)]
    public void ParseMethod_IsCaseInsensitive(string raw, PaymentMethod expected) =>
        Assert.Equal(expected, PaymentPolicy.ParseMethod(raw));

    [Fact]
    public void ParseMethod_Throws_OnUnknownMethod() =>
        Assert.Throws<DomainException>(() => PaymentPolicy.ParseMethod("BITCOIN"));

    // ── Sobrepago ────────────────────────────────────────────────────────────

    [Fact]
    public void Approval_Fits_WhenItLandsExactlyOnTheAssignedAmount() =>
        PaymentPolicy.EnsureApprovalFitsAssignment(
            alreadyPaid: 600m,
            movementEffect: 400m,
            assignedAmount: 1000m,
            currency: "USD"
        );

    [Fact]
    public void Approval_Throws_WhenItWouldExceedTheAssignedAmount()
    {
        var ex = Assert.Throws<ConflictException>(() =>
            PaymentPolicy.EnsureApprovalFitsAssignment(
                alreadyPaid: 600m,
                movementEffect: 500m,
                assignedAmount: 1000m,
                currency: "USD"
            )
        );

        // El mensaje dice cuánto sobra: sin eso, el asesor no sabe qué corregir.
        Assert.Contains("100", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Approval_Fits_WhenNothingWasPaidYet() =>
        PaymentPolicy.EnsureApprovalFitsAssignment(0m, 250m, 1000m, "USD");
}
