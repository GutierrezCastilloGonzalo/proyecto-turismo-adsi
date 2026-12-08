using Microsoft.EntityFrameworkCore;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Application.PurchaseOrders.Queries;
using Purchases.Domain.Entities;
using Purchases.Infrastructure.Repositories;
using Sales.Domain.Entities;
using Setup.Domain.Pagination;

namespace Purchases.IntegrationTests;

/// <summary>
/// El listado de órdenes contra la base real (sección "Órdenes de compra/servicios" de la ficha
/// del proveedor): todos los estados, de la más nueva a la más vieja, lo pagado sumado en SQL sólo
/// con pagos vigentes y el saldo con la regla de <c>BalanceFor</c> (0 en una anulada). La colección
/// comparte la base, así que cada test filtra por un proveedor propio salvo el que prueba el
/// listado sin filtro.
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class PurchaseOrderSearchTests(PurchasesFixture fixture)
{
    private async Task<PagedResponse<PurchaseOrderSummaryResponse>> SearchAsync(
        SearchPurchaseOrdersQuery query
    )
    {
        await using var db = fixture.CreateContext();
        return await new SearchPurchaseOrdersQueryHandler(
            new PurchaseOrderRepository(db),
            new SearchPurchaseOrdersQueryValidator()
        ).Handle(query, default);
    }

    private async Task<string> BookingCodeAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<Booking>()
            .Where(x => x.Id == bookingId)
            .Select(x => x.Code)
            .SingleAsync();
    }

    /// <summary>
    /// Rosa tiene cuatro órdenes en la misma reserva, sembradas en este orden: A borrador (80 USD),
    /// B enviada (100 USD, vence 10/12, 30 pagados y 40 anulados), C confirmada (50 PEN, pagada
    /// entera) y D anulada (90 USD, 20 pagados). Otro proveedor tiene una orden en la misma reserva.
    /// </summary>
    private async Task<Ledger> SeedLedgerAsync()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var supplierId = await fixture.SeedSupplierAsync("Rosa");
        var otherSupplierId = await fixture.SeedSupplierAsync("Otro");
        var usd = fixture.UsdId;

        var a = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            usd,
            80m,
            PurchaseOrder.StatusDraft
        );
        var b = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            usd,
            100m,
            PurchaseOrder.StatusSent,
            new DateOnly(2026, 12, 10)
        );
        await fixture.SeedPaymentAsync(b, 30m);
        await fixture.SeedPaymentAsync(b, 40m, voided: true);
        var c = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            fixture.PenId,
            50m,
            PurchaseOrder.StatusConfirmed
        );
        await fixture.SeedPaymentAsync(c, 50m);
        var d = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            usd,
            90m,
            PurchaseOrder.StatusCancelled
        );
        await fixture.SeedPaymentAsync(d, 20m);
        await fixture.SeedOrderAsync(
            bookingId,
            otherSupplierId,
            usd,
            10m,
            PurchaseOrder.StatusSent
        );

        return new Ledger(supplierId, bookingId, await BookingCodeAsync(bookingId), a, b, c, d);
    }

    private sealed record Ledger(
        Guid SupplierId,
        Guid BookingId,
        string BookingCode,
        Guid A,
        Guid B,
        Guid C,
        Guid D
    );

    [Fact]
    public async Task Search_BySupplier_ListsEveryStatus_NewestFirst_WithWhatWasPaid()
    {
        var ledger = await SeedLedgerAsync();

        var result = await SearchAsync(
            new SearchPurchaseOrdersQuery { SupplierId = ledger.SupplierId }
        );

        Assert.Equal(
            new[] { ledger.D, ledger.C, ledger.B, ledger.A },
            result.Items.Select(x => x.Id)
        );
        Assert.Equal(4, result.Total);
        Assert.Equal(1, result.TotalPages);

        var d = result.Items[0];
        Assert.Equal(PurchaseOrder.StatusCancelled, d.Status);
        Assert.Equal(90m, d.TotalAmount);
        Assert.Equal(20m, d.PaidAmount);
        Assert.Equal(0m, d.Balance);
        Assert.Equal(PurchaseOrder.PaymentPartial, d.PaymentStatus);
        Assert.True(d.RequiresSupplierRefund);

        var c = result.Items[1];
        Assert.Equal("PEN", c.CurrencyCode);
        Assert.Equal(fixture.PenId, c.CurrencyId);
        Assert.Equal(0m, c.Balance);
        Assert.Equal(PurchaseOrder.PaymentPaid, c.PaymentStatus);

        var b = result.Items[2];
        Assert.Equal(PurchaseOrder.StatusSent, b.Status);
        Assert.Equal(30m, b.PaidAmount);
        Assert.Equal(70m, b.Balance);
        Assert.Equal(PurchaseOrder.PaymentPartial, b.PaymentStatus);
        Assert.False(b.RequiresSupplierRefund);
        Assert.Equal(new DateOnly(2026, 12, 10), b.PaymentDueDate);
        Assert.NotNull(b.SentAt);
        Assert.Equal("USD", b.CurrencyCode);
        Assert.Equal("Rosa Proveedor", b.SupplierName);
        Assert.Equal(ledger.SupplierId, b.SupplierId);
        Assert.Equal(ledger.BookingId, b.BookingId);
        Assert.Equal(ledger.BookingCode, b.BookingCode);
        Assert.StartsWith("OC-T-", b.Code);

        var a = result.Items[3];
        Assert.Equal(PurchaseOrder.StatusDraft, a.Status);
        Assert.Equal(0m, a.PaidAmount);
        Assert.Equal(80m, a.Balance);
        Assert.Equal(PurchaseOrder.PaymentUnpaid, a.PaymentStatus);
        Assert.Null(a.SentAt);
        Assert.Null(a.PaymentDueDate);

        Assert.All(result.Items, x => Assert.False(x.BookingCancelled));
    }

    [Fact]
    public async Task Search_FiltersByStatus()
    {
        var ledger = await SeedLedgerAsync();

        var cancelled = await SearchAsync(
            new SearchPurchaseOrdersQuery
            {
                SupplierId = ledger.SupplierId,
                Status = PurchaseOrder.StatusCancelled,
            }
        );
        var sent = await SearchAsync(
            new SearchPurchaseOrdersQuery
            {
                SupplierId = ledger.SupplierId,
                Status = PurchaseOrder.StatusSent,
            }
        );

        Assert.Equal(ledger.D, Assert.Single(cancelled.Items).Id);
        Assert.Equal(1, cancelled.Total);
        Assert.Equal(ledger.B, Assert.Single(sent.Items).Id);
    }

    [Fact]
    public async Task Search_Pages_NewestFirst()
    {
        var ledger = await SeedLedgerAsync();

        var first = await SearchAsync(
            new SearchPurchaseOrdersQuery
            {
                SupplierId = ledger.SupplierId,
                Page = 1,
                PageSize = 3,
            }
        );
        var second = await SearchAsync(
            new SearchPurchaseOrdersQuery
            {
                SupplierId = ledger.SupplierId,
                Page = 2,
                PageSize = 3,
            }
        );

        Assert.Equal(new[] { ledger.D, ledger.C, ledger.B }, first.Items.Select(x => x.Id));
        Assert.True(first.HasNext);
        Assert.Equal(ledger.A, Assert.Single(second.Items).Id);
        Assert.Equal(4, second.Total);
        Assert.Equal(2, second.TotalPages);
        Assert.True(second.HasPrevious);
        Assert.False(second.HasNext);
    }

    [Fact]
    public async Task Search_FlagsTheLiveOrdersOfACancelledBooking()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var supplierId = await fixture.SeedSupplierAsync("Teo");
        var live = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            fixture.UsdId,
            60m,
            PurchaseOrder.StatusSent
        );
        var cancelled = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            fixture.UsdId,
            40m,
            PurchaseOrder.StatusCancelled
        );
        await using (var db = fixture.CreateContext())
        {
            var booking = await db.Set<Booking>().SingleAsync(x => x.Id == bookingId);
            booking.Cancel();
            await db.SaveChangesAsync();
        }

        var result = await SearchAsync(new SearchPurchaseOrdersQuery { SupplierId = supplierId });

        Assert.True(Assert.Single(result.Items, x => x.Id == live).BookingCancelled);
        Assert.False(Assert.Single(result.Items, x => x.Id == cancelled).BookingCancelled);
    }

    [Fact]
    public async Task Search_ReturnsAnEmptyPage_ForASupplierWithoutOrders()
    {
        var supplierId = await fixture.SeedSupplierAsync("Nadie");

        var result = await SearchAsync(new SearchPurchaseOrdersQuery { SupplierId = supplierId });

        Assert.Empty(result.Items);
        Assert.Equal(0, result.Total);
        Assert.Equal(0, result.TotalPages);
        Assert.False(result.HasNext);
    }

    [Fact]
    public async Task Search_WithoutSupplier_ListsEveryonesOrders_NewestFirst()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var older = await fixture.SeedOrderAsync(
            bookingId,
            await fixture.SeedSupplierAsync("Uno"),
            fixture.UsdId,
            10m,
            PurchaseOrder.StatusDraft
        );
        var newer = await fixture.SeedOrderAsync(
            bookingId,
            await fixture.SeedSupplierAsync("Dos"),
            fixture.PenId,
            20m,
            PurchaseOrder.StatusDraft
        );

        // Los tests de la colección corren de a uno: estas dos son las últimas órdenes creadas.
        var result = await SearchAsync(new SearchPurchaseOrdersQuery { PageSize = 2 });

        Assert.Equal(new[] { newer, older }, result.Items.Select(x => x.Id));
        Assert.Equal(
            new[] { "Dos Proveedor", "Uno Proveedor" },
            result.Items.Select(x => x.SupplierName)
        );
    }
}
