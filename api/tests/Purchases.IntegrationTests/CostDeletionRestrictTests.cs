using I18n.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Infrastructure.Repositories;
using Sales.Application;
using Sales.Application.Bookings.Itineraries.Commands;
using Sales.Domain.Entities;
using Sales.Infrastructure.Repositories;
using Setup.Infrastructure.Sync;
using TourismHub.Infrastructure.Persistence;

namespace Purchases.IntegrationTests;

/// <summary>
/// Un costo de la venta con una orden de compra viva no se puede borrar por ninguno de los tres
/// caminos de Sales (quitar el costo, quitar el día, volver a la plantilla): Postgres responde
/// 23503 en <c>purchase_order_lines_cost_fkey</c>, que el <c>ForeignKeyDeleteConstraintMap</c> del
/// host traduce a 422. Al anular la orden la línea suelta el costo y el borrado pasa.
///
/// <para>
/// Se usan los handlers reales de Sales a propósito: el borrado del día y el de "volver a la
/// plantilla" no tocan el costo en C#, lo borra la cascada de Postgres, y es justamente esa
/// cascada la que tiene que chocar con la FK Restrict.
/// </para>
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class CostDeletionRestrictTests(PurchasesFixture fixture)
{
    private const string CostFk = "purchase_order_lines_cost_fkey";

    private async Task DeleteCostAsync(Guid bookingId, Guid dayId, Guid costId)
    {
        await using var scope = fixture.CreateScope();
        await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new DeleteBookingItineraryCostCommand(bookingId, dayId, costId));
    }

    private async Task DeleteDayAsync(Guid bookingId, Guid dayId)
    {
        await using var scope = fixture.CreateScope();
        await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new DeleteBookingItineraryCommand(bookingId, dayId));
    }

    private async Task ResetToTemplateAsync(Guid bookingId, Guid bookingItemId)
    {
        await using var scope = fixture.CreateScope();
        await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new ResetBookingItemItinerariesCommand(bookingId, bookingItemId));
    }

    /// <summary>Genera la orden del único costo elegible de la reserva y devuelve su id.</summary>
    private async Task<Guid> OrderAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();
        var result = await new GeneratePurchaseOrdersHandler(
            db,
            new GeneratePurchaseOrdersValidator(),
            new PostgresDistributedSyncLock(db),
            new BookingRepository(db),
            new BookingItineraryRepository(db),
            new BookingItineraryCostRepository(db),
            new PurchaseOrderRepository(db),
            new SaleTextFreezer(new EntityTranslationRepository(db))
        ).Handle(new GeneratePurchaseOrdersCommand(bookingId), default);
        return Assert.Single(result.Created).Id;
    }

    /// <summary>
    /// Por <c>FindByIdAsync</c> (rastreado, con líneas): si las líneas no estuvieran cargadas el
    /// <c>DetachCost</c> no se persistiría y el costo seguiría bloqueado.
    /// </summary>
    private async Task CancelOrderAsync(Guid orderId)
    {
        await using var db = fixture.CreateContext();
        var order = await new PurchaseOrderRepository(db).FindByIdAsync(orderId);
        order!.Cancel("Se rehace la compra");
        await db.SaveChangesAsync();
    }

    private async Task RevertBookingToQuoteAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();
        var booking = await db.Set<Booking>().SingleAsync(b => b.Id == bookingId);
        // Revierte por dominio, sin la fila de auditoría ni el evento de Billing: acá sólo importa que la reserva vuelva a cotización.
        booking.RevertToQuote(Guid.NewGuid());
        await db.SaveChangesAsync();
    }

    private static void AssertBlockedByPurchaseLine(DbUpdateException exception)
    {
        var pg = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, pg.SqlState);
        Assert.Equal(CostFk, pg.ConstraintName);
    }

    private async Task<bool> CostExistsAsync(Guid costId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<BookingItineraryCost>().AnyAsync(c => c.Id == costId);
    }

    private async Task<(Guid BookingId, Guid DayId, Guid CostId)> SeedOrderedCostAsync(
        Guid? bookingItemId = null,
        Guid? bookingId = null
    )
    {
        var booking = bookingId ?? await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var day = await fixture.SeedDayAsync(booking, 1, bookingItemId);
        var service = await fixture.SeedServiceAsync(("es", "Hotel"));
        var supplier = await fixture.SeedSupplierAsync("Ana");
        var cost = await fixture.SeedCostAsync(day, service, supplier, fixture.UsdId);
        await fixture.ConfirmBookingAsync(booking);
        return (booking, day, cost);
    }

    [Fact]
    public async Task DeletingTheCost_WithALiveOrder_FailsOnTheCostFk_AndPassesAfterCancelling()
    {
        var (bookingId, dayId, costId) = await SeedOrderedCostAsync();
        var orderId = await OrderAsync(bookingId);
        await RevertBookingToQuoteAsync(bookingId);

        var blocked = await Assert.ThrowsAsync<DbUpdateException>(() =>
            DeleteCostAsync(bookingId, dayId, costId)
        );
        AssertBlockedByPurchaseLine(blocked);
        Assert.True(await CostExistsAsync(costId));

        await CancelOrderAsync(orderId);
        await DeleteCostAsync(bookingId, dayId, costId);

        Assert.False(await CostExistsAsync(costId));
    }

    [Fact]
    public async Task DeletingTheDay_WithALiveOrder_FailsOnTheCostFk_AndPassesAfterCancelling()
    {
        var (bookingId, dayId, costId) = await SeedOrderedCostAsync();
        var orderId = await OrderAsync(bookingId);
        await RevertBookingToQuoteAsync(bookingId);

        var blocked = await Assert.ThrowsAsync<DbUpdateException>(() =>
            DeleteDayAsync(bookingId, dayId)
        );
        AssertBlockedByPurchaseLine(blocked);
        Assert.True(await CostExistsAsync(costId));

        await CancelOrderAsync(orderId);
        await DeleteDayAsync(bookingId, dayId);

        Assert.False(await CostExistsAsync(costId));
    }

    [Fact]
    public async Task ResettingToTemplate_WithALiveOrder_FailsOnTheCostFk_AndPassesAfterCancelling()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var itemId = await fixture.SeedTourLineAsync(bookingId);
        var (_, _, costId) = await SeedOrderedCostAsync(
            bookingItemId: itemId,
            bookingId: bookingId
        );
        var orderId = await OrderAsync(bookingId);
        await RevertBookingToQuoteAsync(bookingId);

        var blocked = await Assert.ThrowsAsync<DbUpdateException>(() =>
            ResetToTemplateAsync(bookingId, itemId)
        );
        AssertBlockedByPurchaseLine(blocked);
        Assert.True(await CostExistsAsync(costId));

        await CancelOrderAsync(orderId);
        await ResetToTemplateAsync(bookingId, itemId);

        Assert.False(await CostExistsAsync(costId));
    }
}
