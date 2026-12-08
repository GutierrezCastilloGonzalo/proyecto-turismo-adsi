using I18n.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Application.PurchaseOrders.EventHandlers;
using Purchases.Application.PurchaseOrders.Queries;
using Purchases.Domain.Entities;
using Purchases.Infrastructure.Repositories;
using Sales.Application;
using Sales.Application.Bookings.Commands;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Events;
using Sales.Infrastructure.Repositories;
using Setup.Infrastructure.Sync;
using TourismHub.Infrastructure.Persistence;

namespace Purchases.IntegrationTests;

/// <summary>
/// Cancelar la reserva anula sus borradores de compra. Se prueba por el camino de producción: el
/// <c>CancelBookingCommand</c> real de Sales, despachado por el <c>ISender</c> de un scope armado
/// con <c>AddInfrastructure</c> del host, así el <c>BookingCancelledEvent</c> pasa por el
/// <c>DomainEventInterceptor</c> real y el handler de Compras corre dentro del guardado de Sales,
/// en su transacción.
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class BookingCancelledTests(PurchasesFixture fixture)
{
    private static GeneratePurchaseOrdersHandler GenerateHandler(ApplicationDbContext db) =>
        new(
            db,
            new GeneratePurchaseOrdersValidator(),
            new PostgresDistributedSyncLock(db),
            new BookingRepository(db),
            new BookingItineraryRepository(db),
            new BookingItineraryCostRepository(db),
            new PurchaseOrderRepository(db),
            new SaleTextFreezer(new EntityTranslationRepository(db))
        );

    private async Task<GeneratePurchaseOrdersResponse> GenerateAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();
        return await GenerateHandler(db)
            .Handle(new GeneratePurchaseOrdersCommand(bookingId), default);
    }

    private async Task<BookingResponse> CancelBookingAsync(Guid bookingId)
    {
        await using var scope = fixture.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new CancelBookingCommand(bookingId));
    }

    private async Task<IReadOnlyList<PurchaseOrderResponse>> ListAsync(Guid bookingId)
    {
        await using var scope = fixture.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new GetBookingPurchaseOrdersQuery(bookingId));
    }

    private async Task ChangeAsync(Guid orderId, Action<PurchaseOrder> change)
    {
        await using var db = fixture.CreateContext();
        var order = await new PurchaseOrderRepository(db).FindByIdAsync(orderId);
        change(order!);
        await db.SaveChangesAsync();
    }

    private async Task<PurchaseOrder> LoadAsync(Guid orderId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<PurchaseOrder>()
            .Include(o => o.Lines)
            .SingleAsync(o => o.Id == orderId);
    }

    /// <summary>Reserva con un costo por proveedor (uno por nombre) y sus órdenes en borrador.</summary>
    private async Task<(Guid BookingId, IReadOnlyList<PurchaseOrderResponse> Drafts)> SeedAsync(
        params string[] suppliers
    )
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var service = await fixture.SeedServiceAsync(("es", "Hotel"));
        foreach (var name in suppliers)
            await fixture.SeedCostAsync(
                day,
                service,
                await fixture.SeedSupplierAsync(name),
                fixture.UsdId
            );
        await fixture.ConfirmBookingAsync(bookingId);
        var drafts = (await GenerateAsync(bookingId)).Created;
        return (
            bookingId,
            [.. suppliers.Select(n => drafts.Single(d => d.SupplierName == $"{n} Proveedor"))]
        );
    }

    [Fact]
    public async Task CancellingTheBooking_CancelsOnlyItsDrafts_AndFreesTheirCosts()
    {
        var (bookingId, orders) = await SeedAsync("Ana", "Beto", "Carla");
        var (draft, sent, confirmed) = (orders[0], orders[1], orders[2]);
        await ChangeAsync(sent.Id, o => o.Send());
        await ChangeAsync(
            confirmed.Id,
            o =>
            {
                o.Send();
                o.Confirm("RES-1");
            }
        );
        var (_, others) = await SeedAsync("Dario");

        await CancelBookingAsync(bookingId);

        var cancelledDraft = await LoadAsync(draft.Id);
        Assert.Equal(PurchaseOrder.StatusCancelled, cancelledDraft.Status);
        Assert.Equal(
            CancelDraftOrdersOnBookingCancelled.AutomaticReason,
            cancelledDraft.CancellationReason
        );
        Assert.Null(Assert.Single(cancelledDraft.Lines).BookingItineraryCostId);

        var stillSent = await LoadAsync(sent.Id);
        Assert.Equal(PurchaseOrder.StatusSent, stillSent.Status);
        Assert.NotNull(Assert.Single(stillSent.Lines).BookingItineraryCostId);
        var stillConfirmed = await LoadAsync(confirmed.Id);
        Assert.Equal(PurchaseOrder.StatusConfirmed, stillConfirmed.Status);
        Assert.NotNull(Assert.Single(stillConfirmed.Lines).BookingItineraryCostId);
        Assert.Equal(PurchaseOrder.StatusDraft, (await LoadAsync(others[0].Id)).Status);

        // Las vivas quedan avisadas para anularlas con el proveedor; la anulada no.
        var list = await ListAsync(bookingId);
        Assert.False(list.Single(o => o.Id == draft.Id).BookingCancelled);
        Assert.True(list.Single(o => o.Id == sent.Id).BookingCancelled);
        Assert.True(list.Single(o => o.Id == confirmed.Id).BookingCancelled);
    }

    [Fact]
    public async Task CancellingTheBooking_WaitsForAGenerationInProgress_AndCancelsItsNewDraft()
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

        // La generación corre dentro de la transacción de la otra conexión (el handler ve que ya
        // hay una abierta y no la confirma): deja la reserva FOR SHARE y un borrador sin confirmar.
        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            db => GenerateHandler(db).Handle(new GeneratePurchaseOrdersCommand(bookingId), default),
            () => CancelBookingAsync(bookingId)
        );

        Assert.Equal(Booking.StatusCancelled, (await running).Status);
        await using var db = fixture.CreateContext();
        var order = await db.Set<PurchaseOrder>().SingleAsync(o => o.BookingId == bookingId);
        Assert.Equal(PurchaseOrder.StatusCancelled, order.Status);
        Assert.Equal(CancelDraftOrdersOnBookingCancelled.AutomaticReason, order.CancellationReason);
    }

    [Fact]
    public async Task RevivingTheBooking_DoesNotReviveTheCancelledDrafts()
    {
        var (bookingId, orders) = await SeedAsync("Ana");
        await CancelBookingAsync(bookingId);

        await using (var scope = fixture.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            (await db.Set<Booking>().SingleAsync(b => b.Id == bookingId)).Revive();
            await db.SaveChangesAsync();
        }

        await fixture.ConfirmBookingAsync(bookingId);
        Assert.Equal(PurchaseOrder.StatusCancelled, (await LoadAsync(orders[0].Id)).Status);
        var regenerated = Assert.Single((await GenerateAsync(bookingId)).Created);
        Assert.NotEqual(orders[0].Id, regenerated.Id);
    }

    [Fact]
    public async Task TheHandler_IsIdempotent_AndIgnoresUnknownBookings()
    {
        var (bookingId, orders) = await SeedAsync("Ana");

        await HandleAsync(bookingId);
        var first = await LoadAsync(orders[0].Id);
        await HandleAsync(bookingId);
        await HandleAsync(Guid.NewGuid());

        var second = await LoadAsync(orders[0].Id);
        Assert.Equal(PurchaseOrder.StatusCancelled, second.Status);
        Assert.Equal(first.CancelledAt, second.CancelledAt);
    }

    private async Task HandleAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();
        await db.BeginTransactionAsync();
        await new CancelDraftOrdersOnBookingCancelled(new PurchaseOrderRepository(db)).Handle(
            new BookingCancelledEvent(bookingId),
            default
        );
        await db.SaveChangesAsync();
        await db.CommitTransactionAsync();
    }
}
