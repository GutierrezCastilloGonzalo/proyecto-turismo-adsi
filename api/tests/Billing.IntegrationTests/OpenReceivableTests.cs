using Billing.Application.PaymentHolders.EventHandlers;
using Billing.Domain.Entities;
using Billing.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Events;
using Sales.Infrastructure.Repositories;
using Xunit;

namespace Billing.IntegrationTests;

/// <summary>
/// El alta automática de la cuenta por cobrar. Se prueba contra la base real porque el handler
/// resuelve el nombre del titular navegando <c>Customer → Person → DisplayName</c>, que es
/// justamente lo que un doble en memoria no comprueba.
/// </summary>
[Collection(nameof(BillingCollection))]
public sealed class OpenReceivableTests(BillingFixture fixture)
{
    private async Task HandleAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();

        var booking = await db.Set<Booking>().FirstAsync(x => x.Id == bookingId);

        var handler = new OpenReceivableOnBookingChargeable(
            new PaymentHolderRepository(db),
            new CustomerRepository(db)
        );

        await handler.Handle(
            new BookingBecameChargeableEvent(booking.Id, booking.CustomerId, booking.TotalAmount),
            CancellationToken.None
        );

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Opens_AHolderWithTheCustomerAndTheFullTotal()
    {
        var bookingId = await fixture.SeedBookingAsync(1500m);

        await HandleAsync(bookingId);

        await using var db = fixture.CreateContext();
        var holder = await db.Set<PaymentHolder>().SingleAsync(x => x.BookingId == bookingId);

        Assert.Equal(1500m, holder.AssignedAmount);
        Assert.True(holder.IsActive);
        // DisplayName de la persona natural del cliente, no un placeholder.
        Assert.Contains("Cliente", holder.FullName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Si el evento llegara dos veces no deberían nacer dos cuentas por cobrar para la misma
    /// reserva: el saldo se duplicaría.
    /// </summary>
    [Fact]
    public async Task DoesNotOpenASecondHolder_IfHandledTwice()
    {
        var bookingId = await fixture.SeedBookingAsync(800m);

        await HandleAsync(bookingId);
        await HandleAsync(bookingId);

        await using var db = fixture.CreateContext();
        var holders = await db.Set<PaymentHolder>()
            .Where(x => x.BookingId == bookingId)
            .ToListAsync();

        Assert.Single(holders);
    }
}
