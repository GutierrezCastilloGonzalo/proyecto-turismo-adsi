using Microsoft.EntityFrameworkCore;
using Purchases.Application.Payables.Dtos;
using Purchases.Application.Payables.Queries;
using Purchases.Domain.Entities;
using Purchases.Infrastructure.Repositories;
using Sales.Domain.Entities;

namespace Purchases.IntegrationTests;

/// <summary>
/// Cuentas por pagar contra la base real: qué órdenes entran (enviadas/confirmadas con saldo), el
/// saldo calculado en SQL con la regla de <c>BalanceFor</c>, el orden, los filtros y los totales
/// por moneda. El listado es de toda la agencia y la colección comparte la base, así que cada test
/// filtra por un proveedor propio.
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class PayablesTests(PurchasesFixture fixture)
{
    private async Task<PayablesResponse> SearchAsync(SearchPayablesQuery query)
    {
        await using var db = fixture.CreateContext();
        return await new SearchPayablesQueryHandler(
            new PurchaseOrderRepository(db),
            new SearchPayablesQueryValidator()
        ).Handle(query, default);
    }

    /// <summary>
    /// Un proveedor con seis órdenes en la misma reserva; deben A (70 USD, vence 10/12), B (200
    /// PEN, sin vencimiento) y F (40 USD, vence 01/12). C está pagada, D es borrador y E está
    /// anulada con 20 pagados.
    /// </summary>
    private async Task<Ledger> SeedLedgerAsync()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var supplierId = await fixture.SeedSupplierAsync("Pablo");
        var usd = fixture.UsdId;

        var a = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            usd,
            100m,
            PurchaseOrder.StatusSent,
            new DateOnly(2026, 12, 10)
        );
        await fixture.SeedPaymentAsync(a, 30m);
        var b = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            fixture.PenId,
            200m,
            PurchaseOrder.StatusConfirmed
        );
        var c = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            usd,
            50m,
            PurchaseOrder.StatusConfirmed,
            new DateOnly(2026, 12, 2)
        );
        await fixture.SeedPaymentAsync(c, 50m);
        await fixture.SeedOrderAsync(bookingId, supplierId, usd, 80m, PurchaseOrder.StatusDraft);
        var e = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            usd,
            90m,
            PurchaseOrder.StatusCancelled
        );
        await fixture.SeedPaymentAsync(e, 20m);
        var f = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            usd,
            40m,
            PurchaseOrder.StatusSent,
            new DateOnly(2026, 12, 1)
        );
        await fixture.SeedPaymentAsync(f, 40m, voided: true);

        await using var db = fixture.CreateContext();
        var bookingCode = await db.Set<Booking>()
            .Where(x => x.Id == bookingId)
            .Select(x => x.Code)
            .SingleAsync();

        return new Ledger(supplierId, bookingId, bookingCode, a, b, f);
    }

    private sealed record Ledger(
        Guid SupplierId,
        Guid BookingId,
        string BookingCode,
        Guid A,
        Guid B,
        Guid F
    );

    [Fact]
    public async Task Search_ListsOnlyWhatIsStillOwed_ByDueDate_WithTotalsPerCurrency()
    {
        var ledger = await SeedLedgerAsync();

        var result = await SearchAsync(new SearchPayablesQuery { SupplierId = ledger.SupplierId });

        Assert.Equal(
            new[] { ledger.F, ledger.A, ledger.B },
            result.Items.Select(x => x.PurchaseOrderId)
        );
        Assert.Equal(3, result.Total);
        var f = result.Items[0];
        Assert.Equal(40m, f.TotalAmount);
        Assert.Equal(0m, f.PaidAmount);
        Assert.Equal(40m, f.Balance);
        Assert.Equal(PurchaseOrder.StatusSent, f.Status);
        Assert.Equal(new DateOnly(2026, 12, 1), f.PaymentDueDate);
        var a = result.Items[1];
        Assert.Equal(30m, a.PaidAmount);
        Assert.Equal(70m, a.Balance);
        Assert.Equal("USD", a.CurrencyCode);
        Assert.Equal("Pablo Proveedor", a.SupplierName);
        Assert.Equal(ledger.BookingId, a.BookingId);
        Assert.Equal(ledger.BookingCode, a.BookingCode);
        Assert.StartsWith("OC-T-", a.Code);
        var b = result.Items[2];
        Assert.Equal(PurchaseOrder.StatusConfirmed, b.Status);
        Assert.Equal("PEN", b.CurrencyCode);
        Assert.Null(b.PaymentDueDate);
        Assert.Equal(200m, b.Balance);

        Assert.Equal(new[] { "PEN", "USD" }, result.Totals.Select(t => t.CurrencyCode));
        Assert.Equal(1, result.Totals[0].OrderCount);
        Assert.Equal(200m, result.Totals[0].Balance);
        Assert.Equal(fixture.UsdId, result.Totals[1].CurrencyId);
        Assert.Equal(2, result.Totals[1].OrderCount);
        Assert.Equal(110m, result.Totals[1].Balance);
    }

    [Fact]
    public async Task Search_FiltersByCurrency_AndByDueDateInclusive()
    {
        var ledger = await SeedLedgerAsync();

        var usd = await SearchAsync(
            new SearchPayablesQuery { SupplierId = ledger.SupplierId, CurrencyId = fixture.UsdId }
        );
        var dueBy5th = await SearchAsync(
            new SearchPayablesQuery
            {
                SupplierId = ledger.SupplierId,
                DueBefore = new DateOnly(2026, 12, 5),
            }
        );
        var dueBy10th = await SearchAsync(
            new SearchPayablesQuery
            {
                SupplierId = ledger.SupplierId,
                DueBefore = new DateOnly(2026, 12, 10),
            }
        );

        Assert.Equal(new[] { ledger.F, ledger.A }, usd.Items.Select(x => x.PurchaseOrderId));
        Assert.Equal(110m, Assert.Single(usd.Totals).Balance);
        Assert.Equal(ledger.F, Assert.Single(dueBy5th.Items).PurchaseOrderId);
        Assert.Equal(40m, Assert.Single(dueBy5th.Totals).Balance);
        Assert.Equal(new[] { ledger.F, ledger.A }, dueBy10th.Items.Select(x => x.PurchaseOrderId));
    }

    [Fact]
    public async Task Search_Pages_ButTheTotalsCoverTheWholeFilter()
    {
        var ledger = await SeedLedgerAsync();

        var second = await SearchAsync(
            new SearchPayablesQuery
            {
                SupplierId = ledger.SupplierId,
                Page = 2,
                PageSize = 2,
            }
        );

        Assert.Equal(ledger.B, Assert.Single(second.Items).PurchaseOrderId);
        Assert.Equal(3, second.Total);
        Assert.Equal(2, second.TotalPages);
        Assert.True(second.HasPrevious);
        Assert.False(second.HasNext);
        Assert.Equal(new[] { 200m, 110m }, second.Totals.Select(t => t.Balance));
    }
}
