using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Entities;
using Purchases.Infrastructure.Repositories;
using Sales.Application;
using Sales.Infrastructure.Repositories;
using Setup.Domain.Exceptions;
using Setup.Infrastructure.Sync;

namespace Purchases.IntegrationTests;

/// <summary>
/// Enviar, confirmar y anular contra la base real: que el estado y su rastro se persistan, que
/// anular suelte el costo de la venta (la línea sobrevive con <c>BookingItineraryCostId</c> null)
/// desde cualquier estado vivo, y que una transición desde el estado equivocado sea
/// <see cref="DomainException"/> (422 en el host).
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class PurchaseOrderTransitionTests(PurchasesFixture fixture)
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

    private async Task<PurchaseOrderResponse> SendAsync(Guid orderId)
    {
        await using var db = fixture.CreateContext();
        return await new SendPurchaseOrderHandler(
            db,
            new SendPurchaseOrderValidator(),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        ).Handle(new SendPurchaseOrderCommand(orderId), default);
    }

    private async Task<PurchaseOrderResponse> ConfirmAsync(Guid orderId, string code)
    {
        await using var db = fixture.CreateContext();
        return await new ConfirmPurchaseOrderHandler(
            db,
            new ConfirmPurchaseOrderValidator(),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        ).Handle(new ConfirmPurchaseOrderCommand(orderId, code), default);
    }

    private async Task<PurchaseOrderResponse> CancelAsync(Guid orderId, string reason)
    {
        await using var db = fixture.CreateContext();
        return await new CancelPurchaseOrderHandler(
            db,
            new CancelPurchaseOrderValidator(),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        ).Handle(new CancelPurchaseOrderCommand(orderId, reason), default);
    }

    private async Task<PurchaseOrder> LoadAsync(Guid orderId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<PurchaseOrder>()
            .Include(o => o.Lines)
            .SingleAsync(o => o.Id == orderId);
    }

    /// <summary>Reserva con un costo de Ana (2 × 50 USD) ya pedido en un borrador.</summary>
    private async Task<(Guid BookingId, Guid CostId, PurchaseOrderResponse Order)> SeedDraftAsync()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var service = await fixture.SeedServiceAsync(("es", "Hotel"));
        var supplier = await fixture.SeedSupplierAsync("Ana");
        var costId = await fixture.SeedCostAsync(
            day,
            service,
            supplier,
            fixture.UsdId,
            "PER_ROOM_NIGHT",
            2m,
            50m
        );
        await fixture.ConfirmBookingAsync(bookingId);
        return (bookingId, costId, Assert.Single((await GenerateAsync(bookingId)).Created));
    }

    [Fact]
    public async Task SendThenConfirm_PersistsStatusCodeAndTimestamps()
    {
        var (_, _, draft) = await SeedDraftAsync();

        var sent = await SendAsync(draft.Id);
        Assert.Equal(PurchaseOrder.StatusSent, sent.Status);
        Assert.NotNull(sent.SentAt);
        Assert.Equal("Ana Proveedor", sent.SupplierName);

        var confirmed = await ConfirmAsync(draft.Id, "  RES-889  ");
        Assert.Equal(PurchaseOrder.StatusConfirmed, confirmed.Status);
        Assert.Equal("RES-889", confirmed.ConfirmationCode);

        var saved = await LoadAsync(draft.Id);
        Assert.Equal(PurchaseOrder.StatusConfirmed, saved.Status);
        Assert.Equal("RES-889", saved.ConfirmationCode);
        Assert.NotNull(saved.SentAt);
        Assert.NotNull(saved.ConfirmedAt);
    }

    [Fact]
    public async Task Send_WithoutLines_IsRejected()
    {
        var (_, _, draft) = await SeedDraftAsync();
        await using (var db = fixture.CreateContext())
        {
            var order = await new PurchaseOrderRepository(db).FindByIdAsync(draft.Id);
            order!.RemoveLine(Assert.Single(draft.Lines).Id);
            await db.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<DomainException>(() => SendAsync(draft.Id));
        Assert.Equal(PurchaseOrder.StatusDraft, (await LoadAsync(draft.Id)).Status);
    }

    [Fact]
    public async Task Transitions_FromTheWrongState_AreRejected()
    {
        var (_, _, draft) = await SeedDraftAsync();

        await Assert.ThrowsAsync<DomainException>(() => ConfirmAsync(draft.Id, "RES-1"));
        await SendAsync(draft.Id);
        await Assert.ThrowsAsync<DomainException>(() => SendAsync(draft.Id));
        await CancelAsync(draft.Id, "Duplicada");
        await Assert.ThrowsAsync<DomainException>(() => CancelAsync(draft.Id, "Otra vez"));
        await Assert.ThrowsAsync<DomainException>(() => ConfirmAsync(draft.Id, "RES-1"));

        var saved = await LoadAsync(draft.Id);
        Assert.Equal(PurchaseOrder.StatusCancelled, saved.Status);
        Assert.Equal("Duplicada", saved.CancellationReason);
        Assert.Null(saved.ConfirmationCode);
    }

    [Fact]
    public async Task Transitions_OfAnUnknownOrder_AreNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => SendAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<NotFoundException>(() => ConfirmAsync(Guid.NewGuid(), "R"));
        await Assert.ThrowsAsync<NotFoundException>(() => CancelAsync(Guid.NewGuid(), "R"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancel_FromSentOrConfirmed_KeepsTheLine_AndFreesTheCost(bool confirmFirst)
    {
        var (bookingId, costId, draft) = await SeedDraftAsync();
        await SendAsync(draft.Id);
        if (confirmFirst)
            await ConfirmAsync(draft.Id, "RES-1");

        var cancelled = await CancelAsync(draft.Id, "  El proveedor no tiene cupo  ");

        Assert.Equal(PurchaseOrder.StatusCancelled, cancelled.Status);
        Assert.Equal("El proveedor no tiene cupo", cancelled.CancellationReason);
        Assert.NotNull(cancelled.CancelledAt);
        var line = Assert.Single(cancelled.Lines);
        Assert.Null(line.BookingItineraryCostId);
        Assert.Equal(100m, cancelled.TotalAmount);

        var saved = await LoadAsync(draft.Id);
        Assert.Equal(line.Id, Assert.Single(saved.Lines).Id);
        Assert.Null(saved.Lines.Single().BookingItineraryCostId);

        // El costo quedó libre: la siguiente generación lo pide en una orden nueva.
        var again = await GenerateAsync(bookingId);
        Assert.Equal(
            costId,
            Assert.Single(Assert.Single(again.Created).Lines).BookingItineraryCostId
        );
    }

    [Fact]
    public async Task Confirm_WaitsForAConcurrentCancel_AndThenRefusesTheCancelledOrder()
    {
        var (_, _, draft) = await SeedDraftAsync();
        await SendAsync(draft.Id);

        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            async db =>
                (await new PurchaseOrderRepository(db).FindByIdAsync(draft.Id))!.Cancel(
                    "La anuló otro usuario"
                ),
            () => ConfirmAsync(draft.Id, "RES-1")
        );

        await Assert.ThrowsAsync<DomainException>(() => running);
        var saved = await LoadAsync(draft.Id);
        Assert.Equal(PurchaseOrder.StatusCancelled, saved.Status);
        Assert.Null(saved.ConfirmationCode);
    }
}
