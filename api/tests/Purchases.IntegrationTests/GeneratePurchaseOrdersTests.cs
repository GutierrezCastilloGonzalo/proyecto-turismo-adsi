using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Purchases.Application.PurchaseOrders;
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
/// La generación contra la base real: agrupación, reuso del borrador, motivos de omisión, el
/// snapshot de la línea y la secuencia de códigos con el advisory lock.
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class GeneratePurchaseOrdersTests(PurchasesFixture fixture)
{
    private static readonly DateOnly TravelDate = new(2026, 12, 1);

    private static GeneratePurchaseOrdersHandler Handler(ApplicationDbContext db) =>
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

    private async Task<GeneratePurchaseOrdersResponse> GenerateAsync(
        Guid bookingId,
        IReadOnlyList<Guid>? costIds = null
    )
    {
        await using var db = fixture.CreateContext();
        return await Handler(db)
            .Handle(new GeneratePurchaseOrdersCommand(bookingId, costIds), CancellationToken.None);
    }

    private async Task<List<PurchaseOrder>> OrdersOfAsync(Guid bookingId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<PurchaseOrder>()
            .Include(o => o.Lines)
            .Where(o => o.BookingId == bookingId)
            .OrderBy(o => o.Code)
            .ToListAsync();
    }

    [Fact]
    public async Task Generate_GroupsBySupplierAndCurrency_AndSkipsWithReason()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var ana = await fixture.SeedSupplierAsync("Ana");
        var beto = await fixture.SeedSupplierAsync("Beto");
        var hotel = await fixture.SeedServiceAsync(
            ("es", "Hotel en Cusco"),
            ("en", "Hotel in Cusco")
        );
        var ticket = await fixture.SeedServiceAsync(("es", "Entrada"));
        var day1 = await fixture.SeedDayAsync(bookingId, 1);
        var day2 = await fixture.SeedDayAsync(bookingId, 2);

        var anaUsdHotel = await fixture.SeedCostAsync(
            day1,
            hotel,
            ana,
            fixture.UsdId,
            "PER_ROOM_NIGHT",
            2m,
            50m
        );
        var anaUsdTicket = await fixture.SeedCostAsync(
            day2,
            ticket,
            ana,
            fixture.UsdId,
            "PER_PERSON",
            2m,
            30m
        );
        var anaPen = await fixture.SeedCostAsync(
            day1,
            ticket,
            ana,
            fixture.PenId,
            "PER_PERSON",
            2m,
            100m
        );
        var betoUsd = await fixture.SeedCostAsync(day2, hotel, beto, fixture.UsdId);
        var noSupplier = await fixture.SeedCostAsync(day1, ticket, null, fixture.UsdId);
        var free = await fixture.SeedCostAsync(day2, ticket, ana, null, "FREE", 1m, null);
        await fixture.ConfirmBookingAsync(bookingId);

        var result = await GenerateAsync(bookingId);

        Assert.Equal(3, result.Created.Count);
        Assert.Empty(result.Updated);
        Assert.Equal(
            new HashSet<(Guid, string)>
            {
                (noSupplier, PurchaseOrderGenerationPlanner.ReasonNoSupplier),
                (free, PurchaseOrderGenerationPlanner.ReasonFree),
            },
            result.Skipped.Select(s => (s.CostId, s.Reason)).ToHashSet()
        );

        var anaUsd = Assert.Single(
            result.Created,
            o => o.SupplierId == ana && o.CurrencyId == fixture.UsdId
        );
        Assert.Equal("Ana Proveedor", anaUsd.SupplierName);
        Assert.Equal("USD", anaUsd.CurrencyCode);
        Assert.Equal(PurchaseOrder.StatusDraft, anaUsd.Status);
        Assert.Equal(160m, anaUsd.TotalAmount);
        Assert.Equal(160m, anaUsd.Balance);
        Assert.Equal(PurchaseOrder.PaymentUnpaid, anaUsd.PaymentStatus);
        Assert.Collection(
            anaUsd.Lines,
            first =>
            {
                Assert.Equal(anaUsdHotel, first.BookingItineraryCostId);
                Assert.Equal("Hotel en Cusco", first.ServiceName);
                Assert.Equal(1, first.DayNumber);
                Assert.Equal(new DateOnly(2026, 12, 1), first.ServiceDate);
                Assert.Equal("PER_ROOM_NIGHT", first.BillingUnit);
                Assert.Equal(100m, first.LineTotal);
            },
            second =>
            {
                Assert.Equal(anaUsdTicket, second.BookingItineraryCostId);
                Assert.Equal("Entrada", second.ServiceName);
                Assert.Equal(2, second.DayNumber);
                Assert.Equal(new DateOnly(2026, 12, 2), second.ServiceDate);
            }
        );

        var anaPenOrder = Assert.Single(result.Created, o => o.CurrencyId == fixture.PenId);
        Assert.Equal(anaPen, Assert.Single(anaPenOrder.Lines).BookingItineraryCostId);
        var betoOrder = Assert.Single(result.Created, o => o.SupplierId == beto);
        Assert.Equal(betoUsd, Assert.Single(betoOrder.Lines).BookingItineraryCostId);

        var saved = await OrdersOfAsync(bookingId);
        Assert.Equal(3, saved.Count);
        Assert.Equal(160m, saved.Single(o => o.Id == anaUsd.Id).TotalAmount);
        Assert.Equal(4, saved.Sum(o => o.Lines.Count));
    }

    [Fact]
    public async Task Generate_NumbersNewOrdersConsecutively_WithinOneCall()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var service = await fixture.SeedServiceAsync(("es", "Traslado"));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        foreach (var name in new[] { "Carla", "Dario", "Elena" })
            await fixture.SeedCostAsync(
                day,
                service,
                await fixture.SeedSupplierAsync(name),
                fixture.UsdId
            );
        await fixture.ConfirmBookingAsync(bookingId);

        var result = await GenerateAsync(bookingId);

        var prefix = $"OC-{DateTime.UtcNow.Year}-";
        Assert.All(result.Created, o => Assert.StartsWith(prefix, o.Code));
        var numbers = result
            .Created.Select(o => int.Parse(o.Code[prefix.Length..]))
            .Order()
            .ToList();
        Assert.Equal(3, numbers.Count);
        Assert.Equal([numbers[0], numbers[0] + 1, numbers[0] + 2], numbers);
    }

    [Fact]
    public async Task Generate_SecondCall_AddsToTheDraft_AndReportsAlreadyOrdered()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var ana = await fixture.SeedSupplierAsync("Ana");
        var service = await fixture.SeedServiceAsync(("es", "Guiado"));
        var day1 = await fixture.SeedDayAsync(bookingId, 1);
        var day2 = await fixture.SeedDayAsync(bookingId, 2);
        var first = await fixture.SeedCostAsync(day1, service, ana, fixture.UsdId);
        await fixture.ConfirmBookingAsync(bookingId);

        var firstRun = await GenerateAsync(bookingId);
        var draftId = Assert.Single(firstRun.Created).Id;

        var second = await fixture.SeedCostAsync(day2, service, ana, fixture.UsdId);
        var secondRun = await GenerateAsync(bookingId);

        Assert.Empty(secondRun.Created);
        var updated = Assert.Single(secondRun.Updated);
        Assert.Equal(draftId, updated.Id);
        Assert.Equal([first, second], updated.Lines.Select(l => l.BookingItineraryCostId!.Value));
        Assert.Equal(200m, updated.TotalAmount);
        var skipped = Assert.Single(secondRun.Skipped);
        Assert.Equal(
            (first, PurchaseOrderGenerationPlanner.ReasonAlreadyOrdered),
            (skipped.CostId, skipped.Reason)
        );

        var saved = Assert.Single(await OrdersOfAsync(bookingId));
        Assert.Equal(2, saved.Lines.Count);
        Assert.Equal(200m, saved.TotalAmount);
    }

    [Fact]
    public async Task Generate_InOneCall_AddsToTheDraftAndCreatesANewOrder()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var ana = await fixture.SeedSupplierAsync("Ana");
        var beto = await fixture.SeedSupplierAsync("Beto");
        var service = await fixture.SeedServiceAsync(("es", "Guiado"));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var first = await fixture.SeedCostAsync(day, service, ana, fixture.UsdId);
        await fixture.ConfirmBookingAsync(bookingId);
        var draftId = Assert.Single((await GenerateAsync(bookingId)).Created).Id;

        var anaMore = await fixture.SeedCostAsync(day, service, ana, fixture.UsdId);
        var betoCost = await fixture.SeedCostAsync(day, service, beto, fixture.UsdId);
        var result = await GenerateAsync(bookingId);

        var updated = Assert.Single(result.Updated);
        Assert.Equal(draftId, updated.Id);
        Assert.Equal([first, anaMore], updated.Lines.Select(l => l.BookingItineraryCostId!.Value));
        var created = Assert.Single(result.Created);
        Assert.Equal(beto, created.SupplierId);
        Assert.Equal(betoCost, Assert.Single(created.Lines).BookingItineraryCostId);
        Assert.Equal(first, Assert.Single(result.Skipped).CostId);
        Assert.Equal(2, (await OrdersOfAsync(bookingId)).Count);
    }

    [Fact]
    public async Task Generate_WithAnExplicitCostAlreadyOrdered_SkipsIt_InsteadOfNotFound()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var service = await fixture.SeedServiceAsync(("es", "Guiado"));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var cost = await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Ana"),
            fixture.UsdId
        );
        await fixture.ConfirmBookingAsync(bookingId);
        Assert.Single((await GenerateAsync(bookingId, [cost])).Created);

        var again = await GenerateAsync(bookingId, [cost]);

        Assert.Empty(again.Created);
        Assert.Empty(again.Updated);
        var skipped = Assert.Single(again.Skipped);
        Assert.Equal(
            (cost, PurchaseOrderGenerationPlanner.ReasonAlreadyOrdered),
            (skipped.CostId, skipped.Reason)
        );
    }

    [Fact]
    public async Task Generate_DoesNotAddToASentOrder()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var ana = await fixture.SeedSupplierAsync("Ana");
        var service = await fixture.SeedServiceAsync(("es", "Guiado"));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        await fixture.SeedCostAsync(day, service, ana, fixture.UsdId);
        await fixture.ConfirmBookingAsync(bookingId);
        var sentId = Assert.Single((await GenerateAsync(bookingId)).Created).Id;

        await using (var db = fixture.CreateContext())
        {
            var order = await new PurchaseOrderRepository(db).FindByIdAsync(sentId);
            order!.Send();
            await db.SaveChangesAsync();
        }

        await fixture.SeedCostAsync(day, service, ana, fixture.UsdId);
        var result = await GenerateAsync(bookingId);

        Assert.Empty(result.Updated);
        Assert.NotEqual(sentId, Assert.Single(result.Created).Id);
    }

    [Fact]
    public async Task Generate_WithCostIds_TakesOnlyThose()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var service = await fixture.SeedServiceAsync(("es", "Almuerzo"));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Ana"),
            fixture.UsdId
        );
        var wanted = await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Beto"),
            fixture.UsdId
        );
        await fixture.ConfirmBookingAsync(bookingId);

        var result = await GenerateAsync(bookingId, [wanted]);

        var order = Assert.Single(result.Created);
        Assert.Equal(wanted, Assert.Single(order.Lines).BookingItineraryCostId);
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public async Task Generate_WithACostOfAnotherBooking_ThrowsNotFound()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var otherBookingId = await fixture.SeedBookingAsync(TravelDate);
        var service = await fixture.SeedServiceAsync(("es", "Almuerzo"));
        var otherDay = await fixture.SeedDayAsync(otherBookingId, 1);
        var foreignCost = await fixture.SeedCostAsync(
            otherDay,
            service,
            await fixture.SeedSupplierAsync("Ana"),
            fixture.UsdId
        );
        await fixture.ConfirmBookingAsync(bookingId);

        await Assert.ThrowsAsync<NotFoundException>(() => GenerateAsync(bookingId, [foreignCost]));
        Assert.Empty(await OrdersOfAsync(otherBookingId));
    }

    [Fact]
    public async Task Generate_OnACancelledBooking_IsRejected()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var service = await fixture.SeedServiceAsync(("es", "Almuerzo"));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Ana"),
            fixture.UsdId
        );
        await using (var db = fixture.CreateContext())
        {
            var booking = await db.Set<Booking>().SingleAsync(b => b.Id == bookingId);
            booking.Cancel();
            await db.SaveChangesAsync();
        }

        var exception = await Assert.ThrowsAsync<ConflictException>(() => GenerateAsync(bookingId));
        Assert.Equal("No se generan compras de una reserva cancelada.", exception.Message);
        Assert.Empty(await OrdersOfAsync(bookingId));
    }

    [Fact]
    public async Task Generate_OnAQuote_IsConflict()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var service = await fixture.SeedServiceAsync(("es", "Almuerzo"));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Ana"),
            fixture.UsdId
        );

        var exception = await Assert.ThrowsAsync<ConflictException>(() => GenerateAsync(bookingId));

        Assert.Equal("Sólo se generan compras de una reserva confirmada.", exception.Message);
        Assert.Empty(await OrdersOfAsync(bookingId));
    }

    [Fact]
    public async Task Generate_FreezesTheServiceNameInTheBookingLanguage_WithFallback()
    {
        var bookingId = await fixture.SeedBookingAsync(
            travelDate: TravelDate,
            languageId: fixture.EnglishId
        );
        var ana = await fixture.SeedSupplierAsync("Ana");
        var hotel = await fixture.SeedServiceAsync(
            ("es", "Hotel en Cusco"),
            ("en", "Hotel in Cusco")
        );
        var ticket = await fixture.SeedServiceAsync(("es", "Entrada"));
        var day = await fixture.SeedDayAsync(bookingId, 3);
        await fixture.SeedCostAsync(day, hotel, ana, fixture.UsdId);
        await fixture.SeedCostAsync(day, ticket, ana, fixture.UsdId);
        await fixture.ConfirmBookingAsync(bookingId);

        var order = Assert.Single((await GenerateAsync(bookingId)).Created);

        Assert.Equal(["Hotel in Cusco", "Entrada"], order.Lines.Select(l => l.ServiceName));
        Assert.All(order.Lines, l => Assert.Equal(TravelDate.AddDays(2), l.ServiceDate));
    }

    [Fact]
    public async Task Generate_AfterTheOrderIsCancelled_OrdersTheCostAgain()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var service = await fixture.SeedServiceAsync(("es", "Guiado"));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var cost = await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Ana"),
            fixture.UsdId
        );
        await fixture.ConfirmBookingAsync(bookingId);
        var cancelledId = Assert.Single((await GenerateAsync(bookingId)).Created).Id;

        await using (var db = fixture.CreateContext())
        {
            var order = await new PurchaseOrderRepository(db).FindByIdAsync(cancelledId);
            order!.Cancel("El proveedor no tiene cupo");
            await db.SaveChangesAsync();
        }

        var result = await GenerateAsync(bookingId);

        var reordered = Assert.Single(result.Created);
        Assert.NotEqual(cancelledId, reordered.Id);
        Assert.Equal(cost, Assert.Single(reordered.Lines).BookingItineraryCostId);
        var saved = await OrdersOfAsync(bookingId);
        Assert.Null(
            Assert.Single(saved.Single(o => o.Id == cancelledId).Lines).BookingItineraryCostId
        );
    }

    [Fact]
    public async Task Generate_WhileTheLockIsHeld_IsConflict_BeforeReadingTheBooking()
    {
        await using var holder = fixture.CreateContext();
        await using var tx = await holder.Database.BeginTransactionAsync();
        Assert.True(
            await new PostgresDistributedSyncLock(holder).TryAcquireAsync(
                GeneratePurchaseOrdersHandler.LockName
            )
        );

        // Reserva inexistente: si el lock no fuera lo primero, saldría NotFound y no Conflict.
        await Assert.ThrowsAsync<ConflictException>(() => GenerateAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Generate_OnAConfirmedBooking_IsAllowed()
    {
        var bookingId = await fixture.SeedBookingAsync(TravelDate);
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var service = await fixture.SeedServiceAsync(("es", "Hotel"));
        await fixture.SeedCostAsync(
            day,
            service,
            await fixture.SeedSupplierAsync("Ana"),
            fixture.UsdId
        );
        await fixture.ConfirmBookingAsync(bookingId);

        Assert.Single((await GenerateAsync(bookingId)).Created);
    }
}
