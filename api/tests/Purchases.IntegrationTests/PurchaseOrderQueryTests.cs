using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Application.PurchaseOrders.Queries;
using Purchases.Domain.Entities;
using Purchases.Domain.Enums;
using Purchases.Infrastructure.Repositories;
using Sales.Application;
using Sales.Domain.Entities;
using Sales.Infrastructure.Repositories;
using Setup.Domain.Exceptions;
using Setup.Infrastructure.Sync;

namespace Purchases.IntegrationTests;

/// <summary>
/// Las lecturas del tab Compras: que lo pagado salga de la suma real de pagos vigentes (un pago
/// anulado no cuenta) y que los avisos de reserva cancelada y devolución pendiente se calculen.
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class PurchaseOrderQueryTests(PurchasesFixture fixture)
{
    private async Task<GeneratePurchaseOrdersResponse> GenerateAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();
        return await new GeneratePurchaseOrdersHandler(
            db,
            new GeneratePurchaseOrdersValidator(),
            new PostgresDistributedSyncLock(db),
            new BookingRepository(db),
            new BookingItineraryRepository(db),
            new BookingItineraryCostRepository(db),
            new PurchaseOrderRepository(db),
            new SaleTextFreezer(new EntityTranslationRepository(db))
        ).Handle(new GeneratePurchaseOrdersCommand(bookingId), default);
    }

    private async Task<IReadOnlyList<PurchaseOrderResponse>> ListAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();
        return await new GetBookingPurchaseOrdersQueryHandler(
            new BookingRepository(db),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        ).Handle(new GetBookingPurchaseOrdersQuery(bookingId), default);
    }

    private async Task<PurchaseOrderResponse> GetAsync(Guid orderId)
    {
        await using var db = fixture.CreateContext();
        return await new GetPurchaseOrderQueryHandler(
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        ).Handle(new GetPurchaseOrderQuery(orderId), default);
    }

    /// <summary>Reserva con dos órdenes: Ana (2 × 50 = 100 USD) y Beto (2 × 50 = 100 PEN).</summary>
    private async Task<(
        Guid BookingId,
        PurchaseOrderResponse Ana,
        PurchaseOrderResponse Beto
    )> SeedTwoOrdersAsync()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var service = await fixture.SeedServiceAsync(("es", "Hotel"));
        await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Ana"),
            fixture.UsdId
        );
        await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Beto"),
            fixture.PenId
        );
        await fixture.ConfirmBookingAsync(bookingId);
        var created = (await GenerateAsync(bookingId)).Created;
        return (
            bookingId,
            created.Single(o => o.CurrencyCode == "USD"),
            created.Single(o => o.CurrencyCode == "PEN")
        );
    }

    /// <summary>Envía la orden y le registra pagos; el último se anula si <paramref name="voidLast"/>.</summary>
    private async Task PayAsync(Guid orderId, bool voidLast, params decimal[] amounts)
    {
        await using var db = fixture.CreateContext();
        var order = await new PurchaseOrderRepository(db).FindByIdAsync(orderId);
        if (order!.Status == PurchaseOrder.StatusDraft)
            order.Send();
        var payments = amounts
            .Select(a =>
                SupplierPayment.Register(
                    orderId,
                    a,
                    DateTimeOffset.UtcNow,
                    SupplierPaymentMethod.Transfer
                )
            )
            .ToList();
        if (voidLast)
            payments[^1].Void("Monto equivocado");
        db.Set<SupplierPayment>().AddRange(payments);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task List_ReturnsTheBookingOrders_WithPaidAmountFromActivePaymentsOnly()
    {
        var (bookingId, ana, beto) = await SeedTwoOrdersAsync();
        await PayAsync(ana.Id, voidLast: true, 40m, 30m);

        var list = await ListAsync(bookingId);

        Assert.Equal(2, list.Count);
        Assert.False(string.IsNullOrEmpty(ana.BookingCode));
        Assert.All(list, o => Assert.Equal(ana.BookingCode, o.BookingCode));
        var anaRow = list.Single(o => o.Id == ana.Id);
        Assert.Equal(PurchaseOrder.StatusSent, anaRow.Status);
        Assert.Equal(40m, anaRow.PaidAmount);
        Assert.Equal(60m, anaRow.Balance);
        Assert.Equal(PurchaseOrder.PaymentPartial, anaRow.PaymentStatus);
        Assert.Equal("Ana Proveedor", anaRow.SupplierName);
        var betoRow = list.Single(o => o.Id == beto.Id);
        Assert.Equal(0m, betoRow.PaidAmount);
        Assert.Equal(PurchaseOrder.PaymentUnpaid, betoRow.PaymentStatus);
        Assert.Equal("PEN", betoRow.CurrencyCode);
        Assert.All(list, o => Assert.False(o.BookingCancelled));
    }

    [Fact]
    public async Task List_AfterTheBookingIsCancelled_FlagsLiveOrders_AndRefunds()
    {
        var (bookingId, ana, beto) = await SeedTwoOrdersAsync();
        await PayAsync(ana.Id, voidLast: false, 100m);
        await using (var db = fixture.CreateContext())
        {
            var booking = await db.Set<Booking>().SingleAsync(b => b.Id == bookingId);
            booking.Cancel();
            var anaOrder = await new PurchaseOrderRepository(db).FindByIdAsync(ana.Id);
            anaOrder!.Cancel("La reserva se canceló");
            await db.SaveChangesAsync();
        }

        var list = await ListAsync(bookingId);

        var anaRow = list.Single(o => o.Id == ana.Id);
        Assert.Equal(PurchaseOrder.StatusCancelled, anaRow.Status);
        Assert.False(anaRow.BookingCancelled);
        Assert.True(anaRow.RequiresSupplierRefund);
        Assert.Equal(PurchaseOrder.PaymentPaid, anaRow.PaymentStatus);
        var betoRow = list.Single(o => o.Id == beto.Id);
        Assert.True(betoRow.BookingCancelled);
        Assert.False(betoRow.RequiresSupplierRefund);
    }

    [Fact]
    public async Task List_OfAnUnknownBooking_IsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => ListAsync(Guid.NewGuid()));

    [Fact]
    public async Task Get_ReturnsTheOrderWithLinesAndPaidAmount()
    {
        var (_, ana, _) = await SeedTwoOrdersAsync();
        await PayAsync(ana.Id, voidLast: false, 25m);

        var detail = await GetAsync(ana.Id);

        Assert.Equal(ana.Code, detail.Code);
        Assert.Equal(ana.BookingCode, detail.BookingCode);
        Assert.Equal("Ana Proveedor", detail.SupplierName);
        Assert.Equal("USD", detail.CurrencyCode);
        Assert.Equal(25m, detail.PaidAmount);
        Assert.Equal(75m, detail.Balance);
        var line = Assert.Single(detail.Lines);
        Assert.Equal("Hotel", line.ServiceName);
        Assert.Equal(new DateOnly(2026, 12, 1), line.ServiceDate);
    }

    [Fact]
    public async Task Get_ListsThePayments_NewestFirst_AndKeepsTheVoidedOnes()
    {
        var (_, ana, _) = await SeedTwoOrdersAsync();
        await PayAsync(ana.Id, voidLast: true, 40m, 30m);

        var detail = await GetAsync(ana.Id);

        Assert.Equal(40m, detail.PaidAmount);
        Assert.Equal(2, detail.Payments.Count);
        Assert.True(detail.Payments[0].PaymentDate >= detail.Payments[1].PaymentDate);
        var active = Assert.Single(detail.Payments, p => p.IsActive);
        Assert.Equal(40m, active.Amount);
        Assert.Equal(SupplierPaymentMethod.Transfer, active.Method);
        Assert.Equal(ana.Id, active.PurchaseOrderId);
        var voided = Assert.Single(detail.Payments, p => !p.IsActive);
        Assert.Equal(30m, voided.Amount);
        Assert.Equal("Monto equivocado", voided.VoidReason);
    }

    [Fact]
    public async Task List_BringsEachOrderItsOwnPayments()
    {
        var (bookingId, ana, beto) = await SeedTwoOrdersAsync();
        await PayAsync(ana.Id, voidLast: false, 10m);
        await PayAsync(beto.Id, voidLast: false, 20m, 30m);

        var list = await ListAsync(bookingId);

        var anaRow = list.Single(o => o.Id == ana.Id);
        Assert.Equal(10m, Assert.Single(anaRow.Payments).Amount);
        var betoRow = list.Single(o => o.Id == beto.Id);
        Assert.Equal(2, betoRow.Payments.Count);
        Assert.All(betoRow.Payments, p => Assert.Equal(beto.Id, p.PurchaseOrderId));
        Assert.Equal(50m, betoRow.PaidAmount);
    }

    [Fact]
    public async Task Get_OfAnUnknownOrder_IsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => GetAsync(Guid.NewGuid()));
}
