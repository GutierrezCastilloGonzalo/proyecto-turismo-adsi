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
/// Edición del borrador contra la base real: que la línea agregada o quitada se persista (EF tiene
/// que ver el cambio en la colección <c>_lines</c>) y que la respuesta salga con los nombres de las
/// navegaciones.
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class PurchaseOrderEditingTests(PurchasesFixture fixture)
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

    private async Task<PurchaseOrder> LoadAsync(Guid orderId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<PurchaseOrder>()
            .Include(o => o.Lines)
            .SingleAsync(o => o.Id == orderId);
    }

    private async Task ChangeAsync(Guid orderId, Action<PurchaseOrder> change)
    {
        await using var db = fixture.CreateContext();
        var order = await new PurchaseOrderRepository(db).FindByIdAsync(orderId);
        change(order!);
        await db.SaveChangesAsync();
    }

    /// <summary>Reserva con un costo de Ana (2 × 50 USD) ya pedido en un borrador.</summary>
    private async Task<(Guid BookingId, PurchaseOrderResponse Order)> SeedDraftAsync()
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
        return (bookingId, Assert.Single((await GenerateAsync(bookingId)).Created));
    }

    [Fact]
    public async Task UpdateDetails_PersistsNotesAndDueDate_AndAnswersWithNames()
    {
        var (_, draft) = await SeedDraftAsync();

        var response = await UpdateDetailsAsync(
            new UpdatePurchaseOrderCommand(
                draft.Id,
                "  Llegada tarde  ",
                new DateOnly(2026, 11, 20)
            )
        );

        Assert.Equal("Llegada tarde", response.Notes);
        Assert.Equal(new DateOnly(2026, 11, 20), response.PaymentDueDate);
        Assert.Equal("Ana Proveedor", response.SupplierName);
        Assert.Equal("USD", response.CurrencyCode);
        var saved = await LoadAsync(draft.Id);
        Assert.Equal("Llegada tarde", saved.Notes);
        Assert.Equal(new DateOnly(2026, 11, 20), saved.PaymentDueDate);
    }

    [Fact]
    public async Task UpdateDetails_OnASentOrder_IsAllowed_OnACancelledOne_IsNot()
    {
        var (_, draft) = await SeedDraftAsync();
        await ChangeAsync(draft.Id, o => o.Send());

        var sent = await UpdateDetailsAsync(
            new UpdatePurchaseOrderCommand(draft.Id, "Pagar al llegar", null)
        );
        Assert.Equal("Pagar al llegar", sent.Notes);

        await ChangeAsync(draft.Id, o => o.Cancel("Ya no va"));
        await Assert.ThrowsAsync<DomainException>(() =>
            UpdateDetailsAsync(new UpdatePurchaseOrderCommand(draft.Id, "otra", null))
        );
    }

    [Fact]
    public async Task UpdateDetails_FlagsBookingCancelled_OnALiveOrder()
    {
        var (bookingId, draft) = await SeedDraftAsync();
        await using (var db = fixture.CreateContext())
        {
            var booking = await db.Set<Booking>().SingleAsync(b => b.Id == bookingId);
            booking.Cancel();
            await db.SaveChangesAsync();
        }

        var response = await UpdateDetailsAsync(
            new UpdatePurchaseOrderCommand(draft.Id, null, null)
        );

        Assert.True(response.BookingCancelled);
    }

    [Fact]
    public async Task UpdateLine_ChangesTheAgreedPrice_AndTheTotal()
    {
        var (_, draft) = await SeedDraftAsync();
        var lineId = Assert.Single(draft.Lines).Id;

        var response = await UpdateLineAsync(
            new UpdatePurchaseOrderLineCommand(draft.Id, lineId, 3m, 45.5m)
        );

        Assert.Equal(136.5m, response.TotalAmount);
        Assert.Equal(136.5m, Assert.Single(response.Lines).LineTotal);
        var saved = await LoadAsync(draft.Id);
        Assert.Equal(136.5m, saved.TotalAmount);
        Assert.Equal(3m, Assert.Single(saved.Lines).Quantity);
        Assert.Equal(45.5m, saved.Lines.Single().UnitPrice);
    }

    [Fact]
    public async Task UpdateLine_OfAnotherOrder_IsNotFound_AndOnASentOrder_IsRejected()
    {
        var (_, draft) = await SeedDraftAsync();
        var lineId = Assert.Single(draft.Lines).Id;

        await Assert.ThrowsAsync<NotFoundException>(() =>
            UpdateLineAsync(new UpdatePurchaseOrderLineCommand(draft.Id, Guid.NewGuid(), 1m, 1m))
        );

        await ChangeAsync(draft.Id, o => o.Send());
        await Assert.ThrowsAsync<DomainException>(() =>
            UpdateLineAsync(new UpdatePurchaseOrderLineCommand(draft.Id, lineId, 1m, 1m))
        );
        Assert.Equal(100m, (await LoadAsync(draft.Id)).TotalAmount);
    }

    [Fact]
    public async Task RemoveLine_DeletesTheRow_AndFreesTheCostForTheSameDraft()
    {
        var (bookingId, draft) = await SeedDraftAsync();
        var line = Assert.Single(draft.Lines);

        var response = await RemoveLineAsync(new RemovePurchaseOrderLineCommand(draft.Id, line.Id));

        Assert.Empty(response.Lines);
        Assert.Equal(0m, response.TotalAmount);
        await using (var db = fixture.CreateContext())
            Assert.False(await db.Set<PurchaseOrderLine>().AnyAsync(l => l.Id == line.Id));

        // El costo quedó libre: la siguiente generación lo vuelve a sumar al mismo borrador.
        var again = await GenerateAsync(bookingId);
        Assert.Empty(again.Created);
        var updated = Assert.Single(again.Updated);
        Assert.Equal(draft.Id, updated.Id);
        Assert.Equal(
            line.BookingItineraryCostId,
            Assert.Single(updated.Lines).BookingItineraryCostId
        );
    }
}
