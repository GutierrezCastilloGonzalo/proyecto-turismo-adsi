using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Entities;
using Purchases.Infrastructure.Repositories;
using Sales.Application;
using Sales.Domain.Entities;
using Sales.Infrastructure.Repositories;
using Setup.Domain.Exceptions;
using Setup.Infrastructure.Sync;
using TourismHub.Infrastructure.Persistence;

namespace Purchases.IntegrationTests;

/// <summary>
/// Serialización por orden: dos comandos sobre la misma orden no se pisan. Otra transacción
/// cambia la orden (o la reserva) y NO confirma; el comando arranca y tiene que quedar esperando
/// el lock de fila; recién entonces se confirma y se mira qué hizo el comando con lo que encontró.
///
/// <para>
/// Por qué así y no con <c>lock_timeout</c>: sin el <c>FOR UPDATE</c> previo el comando también
/// termina bloqueado (en su propio UPDATE de la orden), así que "se bloqueó" no distingue nada. Lo
/// que distingue es QUÉ ve después: con el lock lee la orden ya cambiada y la rechaza; sin él
/// aplica su cambio sobre la foto vieja y pisa al otro. La espera es determinista: se consulta
/// <c>pg_stat_activity</c> hasta ver al comando bloqueado (sin <c>Task.Delay</c> a ciegas).
/// </para>
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class PurchaseOrderLockingTests(PurchasesFixture fixture)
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

    private async Task<PurchaseOrderResponse> UpdateDetailsAsync(UpdatePurchaseOrderCommand command)
    {
        await using var db = fixture.CreateContext();
        return await new UpdatePurchaseOrderHandler(
            db,
            new UpdatePurchaseOrderValidator(),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        ).Handle(command, default);
    }

    private async Task<PurchaseOrderResponse> UpdateLineAsync(
        UpdatePurchaseOrderLineCommand command
    )
    {
        await using var db = fixture.CreateContext();
        return await new UpdatePurchaseOrderLineHandler(
            db,
            new UpdatePurchaseOrderLineValidator(),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        ).Handle(command, default);
    }

    private async Task<PurchaseOrderResponse> RemoveLineAsync(
        RemovePurchaseOrderLineCommand command
    )
    {
        await using var db = fixture.CreateContext();
        return await new RemovePurchaseOrderLineHandler(
            db,
            new RemovePurchaseOrderLineValidator(),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        ).Handle(command, default);
    }

    private static Func<ApplicationDbContext, Task> ChangeOrder(
        Guid orderId,
        Action<PurchaseOrder> change
    ) =>
        async db =>
        {
            var order = await new PurchaseOrderRepository(db).FindByIdAsync(orderId);
            change(order!);
        };

    private async Task<PurchaseOrder> LoadAsync(Guid orderId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<PurchaseOrder>()
            .Include(o => o.Lines)
            .SingleAsync(o => o.Id == orderId);
    }

    /// <summary>Reserva con un costo de Ana (2 × 50 USD) ya pedido en un borrador.</summary>
    private async Task<(Guid BookingId, Guid DayId, PurchaseOrderResponse Order)> SeedDraftAsync()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var service = await fixture.SeedServiceAsync(("es", "Hotel"));
        var supplier = await fixture.SeedSupplierAsync("Ana");
        await fixture.SeedCostAsync(
            day,
            service,
            supplier,
            fixture.UsdId,
            "PER_ROOM_NIGHT",
            2m,
            50m
        );
        await fixture.ConfirmBookingAsync(bookingId);
        return (bookingId, day, Assert.Single((await GenerateAsync(bookingId)).Created));
    }

    [Fact]
    public async Task UpdateDetails_WaitsForAConcurrentCancel_AndThenRefusesTheCancelledOrder()
    {
        var (_, _, draft) = await SeedDraftAsync();

        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            ChangeOrder(draft.Id, o => o.Cancel("La anuló otro usuario")),
            () => UpdateDetailsAsync(new UpdatePurchaseOrderCommand(draft.Id, "Tarde", null))
        );

        await Assert.ThrowsAsync<DomainException>(() => running);
        var saved = await LoadAsync(draft.Id);
        Assert.Equal(PurchaseOrder.StatusCancelled, saved.Status);
        Assert.Null(saved.Notes);
    }

    [Fact]
    public async Task UpdateLine_WaitsForAConcurrentSend_AndThenRefusesTheSentOrder()
    {
        var (_, _, draft) = await SeedDraftAsync();
        var lineId = Assert.Single(draft.Lines).Id;

        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            ChangeOrder(draft.Id, o => o.Send()),
            () => UpdateLineAsync(new UpdatePurchaseOrderLineCommand(draft.Id, lineId, 9m, 9m))
        );

        await Assert.ThrowsAsync<DomainException>(() => running);
        var saved = await LoadAsync(draft.Id);
        Assert.Equal(PurchaseOrder.StatusSent, saved.Status);
        Assert.Equal(100m, saved.TotalAmount);
        Assert.Equal(2m, Assert.Single(saved.Lines).Quantity);
    }

    [Fact]
    public async Task RemoveLine_WaitsForAConcurrentSend_AndKeepsTheLine()
    {
        var (_, _, draft) = await SeedDraftAsync();
        var lineId = Assert.Single(draft.Lines).Id;

        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            ChangeOrder(draft.Id, o => o.Send()),
            () => RemoveLineAsync(new RemovePurchaseOrderLineCommand(draft.Id, lineId))
        );

        await Assert.ThrowsAsync<DomainException>(() => running);
        var saved = await LoadAsync(draft.Id);
        Assert.Equal(lineId, Assert.Single(saved.Lines).Id);
        Assert.Equal(100m, saved.TotalAmount);
    }

    [Fact]
    public async Task Generate_WaitsForAConcurrentSend_AndOpensANewOrderInsteadOfTouchingIt()
    {
        var (bookingId, day, draft) = await SeedDraftAsync();
        var service = await fixture.SeedServiceAsync(("es", "Desayuno"));
        var newCost = await fixture.SeedCostAsync(day, service, draft.SupplierId, fixture.UsdId);

        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            ChangeOrder(draft.Id, o => o.Send()),
            () => GenerateAsync(bookingId)
        );

        var result = await running;
        Assert.Empty(result.Updated);
        var created = Assert.Single(result.Created);
        Assert.Equal(newCost, Assert.Single(created.Lines).BookingItineraryCostId);
        var sent = await LoadAsync(draft.Id);
        Assert.Equal(PurchaseOrder.StatusSent, sent.Status);
        Assert.Single(sent.Lines);
    }

    [Fact]
    public async Task Generate_WaitsForAConcurrentBookingCancel_AndThenRejects()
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
        await fixture.ConfirmBookingAsync(bookingId);

        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            async db => (await db.Set<Booking>().SingleAsync(b => b.Id == bookingId)).Cancel(),
            () => GenerateAsync(bookingId)
        );

        await Assert.ThrowsAsync<ConflictException>(() => running);
        await using var check = fixture.CreateContext();
        Assert.False(await check.Set<PurchaseOrder>().AnyAsync(o => o.BookingId == bookingId));
    }
}
