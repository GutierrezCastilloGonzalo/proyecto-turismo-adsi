using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Xunit;

namespace Billing.IntegrationTests;

/// <summary>
/// Las dos vistas transversales agregan y paginan en SQL. Es exactamente lo que un doble en
/// memoria daría por bueno sin probar: que la expresión se traduzca, que el neto reste las
/// devoluciones, y que una reserva cancelada deje de ser una cuenta por cobrar.
/// </summary>
[Collection(nameof(BillingCollection))]
public sealed class ReceivablesSqlTests(BillingFixture fixture)
{
    private static readonly DateTimeOffset Today = DateTimeOffset.UtcNow;

    /// <summary>Reserva con titular por el total. Devuelve (bookingId, holderId).</summary>
    private async Task<(Guid BookingId, Guid HolderId)> SeedAsync(decimal total)
    {
        var bookingId = await fixture.SeedBookingAsync(total);

        await using var db = fixture.CreateContext();
        var holder = new PaymentHolder(bookingId, "Titular de prueba", total);
        db.Set<PaymentHolder>().Add(holder);
        await db.SaveChangesAsync();

        return (bookingId, holder.Id);
    }

    private async Task ApproveAsync(Guid holderId, decimal amount)
    {
        await using var db = fixture.CreateContext();
        var payment = Payment.Register(holderId, amount, "USD", 1m, Today, PaymentMethod.Cash);
        payment.Approve();
        db.Set<Payment>().Add(payment);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Receivables_ReportTheOutstandingBalance()
    {
        var (bookingId, holderId) = await SeedAsync(1000m);
        await ApproveAsync(holderId, 400m);

        await using var db = fixture.CreateContext();
        var (items, _) = await new PaymentHolderRepository(db).SearchReceivablesAsync(
            search: null,
            onlyWithBalance: true,
            page: 1,
            pageSize: 50
        );

        var row = items.Single(x => x.BookingId == bookingId);
        Assert.Equal(1000m, row.TotalAmount);
        Assert.Equal(400m, row.PaidAmount);
        Assert.Contains("Cliente", row.CustomerName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Receivables_SubtractRefundsFromWhatWasPaid()
    {
        var (bookingId, holderId) = await SeedAsync(1000m);
        await ApproveAsync(holderId, 400m);

        await using (var db = fixture.CreateContext())
        {
            var original = await db.Set<Payment>().FirstAsync(x => x.PaymentHolderId == holderId);
            var refund = Payment.Reverse(original, 150m, 1m, Today, PaymentMethod.Cash);
            refund.Approve();
            db.Set<Payment>().Add(refund);
            await db.SaveChangesAsync();
        }

        await using var verify = fixture.CreateContext();
        var (items, _) = await new PaymentHolderRepository(verify).SearchReceivablesAsync(
            null,
            true,
            1,
            50
        );

        // 400 cobrados menos 150 devueltos.
        Assert.Equal(250m, items.Single(x => x.BookingId == bookingId).PaidAmount);
    }

    [Fact]
    public async Task Receivables_DropABookingOnceItIsFullyPaid()
    {
        var (bookingId, holderId) = await SeedAsync(500m);
        await ApproveAsync(holderId, 500m);

        await using var db = fixture.CreateContext();
        var (items, _) = await new PaymentHolderRepository(db).SearchReceivablesAsync(
            null,
            onlyWithBalance: true,
            1,
            50
        );

        Assert.DoesNotContain(items, x => x.BookingId == bookingId);
    }

    [Fact]
    public async Task Receivables_IncludeSettledBookings_WhenNotFilteringByBalance()
    {
        var (bookingId, holderId) = await SeedAsync(500m);
        await ApproveAsync(holderId, 500m);

        await using var db = fixture.CreateContext();
        var (items, _) = await new PaymentHolderRepository(db).SearchReceivablesAsync(
            null,
            onlyWithBalance: false,
            1,
            50
        );

        Assert.Contains(items, x => x.BookingId == bookingId);
    }

    /// <summary>Una reserva cancelada deja de ser una cuenta por cobrar.</summary>
    [Fact]
    public async Task Receivables_ExcludeCancelledBookings()
    {
        var (bookingId, _) = await SeedAsync(700m);

        await using (var db = fixture.CreateContext())
        {
            var booking = await db.Set<Booking>().FirstAsync(x => x.Id == bookingId);
            booking.Cancel();
            await db.SaveChangesAsync();
        }

        await using var verify = fixture.CreateContext();
        var (items, _) = await new PaymentHolderRepository(verify).SearchReceivablesAsync(
            null,
            true,
            1,
            50
        );

        Assert.DoesNotContain(items, x => x.BookingId == bookingId);
    }

    [Fact]
    public async Task Inbox_FiltersByStatus()
    {
        var (_, holderId) = await SeedAsync(1000m);
        await ApproveAsync(holderId, 100m);

        await using (var db = fixture.CreateContext())
        {
            db.Set<Payment>()
                .Add(Payment.Register(holderId, 50m, "USD", 1m, Today, PaymentMethod.Cash));
            await db.SaveChangesAsync();
        }

        await using var verify = fixture.CreateContext();
        var repo = new PaymentRepository(verify);

        var (pending, _) = await repo.SearchAsync("Verifying", null, null, null, 1, 50);
        var (approved, _) = await repo.SearchAsync("Approved", null, null, null, 1, 50);

        Assert.All(pending, x => Assert.Equal(PaymentStatus.Verifying, x.Status));
        Assert.All(approved, x => Assert.Equal(PaymentStatus.Approved, x.Status));
        Assert.Contains(pending, x => x.PaymentHolderId == holderId);
    }

    /// <summary>
    /// La bandeja tiene que traer la reserva y el titular cargados: sin ese contexto el revisor no
    /// puede decidir sin abrir la ficha, que es justo lo que la vista viene a evitar.
    /// </summary>
    [Fact]
    public async Task Inbox_BringsBookingAndHolderLoaded()
    {
        var (_, holderId) = await SeedAsync(1000m);
        await ApproveAsync(holderId, 100m);

        await using var db = fixture.CreateContext();
        var (items, _) = await new PaymentRepository(db).SearchAsync(null, null, null, null, 1, 50);

        var row = items.First(x => x.PaymentHolderId == holderId);
        Assert.NotNull(row.PaymentHolder);
        Assert.NotNull(row.PaymentHolder.Booking);
        Assert.False(string.IsNullOrWhiteSpace(row.PaymentHolder.Booking.Code));
    }

    [Fact]
    public async Task Inbox_FindsByBookingCode()
    {
        var (bookingId, holderId) = await SeedAsync(1000m);
        await ApproveAsync(holderId, 100m);

        string code;
        await using (var db = fixture.CreateContext())
            code = (await db.Set<Booking>().FirstAsync(x => x.Id == bookingId)).Code;

        await using var verify = fixture.CreateContext();
        var (items, total) = await new PaymentRepository(verify).SearchAsync(
            null,
            // En minúsculas a propósito: la búsqueda no distingue mayúsculas.
            code.ToLowerInvariant(),
            null,
            null,
            1,
            50
        );

        Assert.True(total > 0);
        Assert.All(items, x => Assert.Equal(bookingId, x.PaymentHolder.BookingId));
    }
}
