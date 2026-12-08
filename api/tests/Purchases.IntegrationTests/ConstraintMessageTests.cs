using Microsoft.EntityFrameworkCore;
using Npgsql;
using Purchases.Domain.Entities;
using Setup.Domain.Exceptions;
using TourismHub.Api.Errors;

namespace Purchases.IntegrationTests;

/// <summary>
/// Los mapas de errores del host buscan por NOMBRE de constraint. Estos tests provocan la
/// violación real en Postgres y comprueban que el nombre que llega es una clave del mapa: si
/// alguien renombra un índice o una FK en una migración, el mensaje amigable se perdería en
/// silencio (caería al genérico).
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class ConstraintMessageTests(PurchasesFixture fixture)
{
    private async Task<(
        Guid BookingId,
        Guid SupplierId,
        Guid ServiceId,
        Guid CostId
    )> SeedCostAsync()
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var day = await fixture.SeedDayAsync(bookingId, 1);
        var serviceId = await fixture.SeedServiceAsync(("es", "Hotel"));
        var supplierId = await fixture.SeedSupplierAsync("Ana");
        var costId = await fixture.SeedCostAsync(day, serviceId, supplierId, fixture.UsdId);
        return (bookingId, supplierId, serviceId, costId);
    }

    /// <summary>Código único de 20 caracteres (el máximo) para no chocar con otros tests.</summary>
    private static string UniqueCode() => $"OC-T-{Guid.NewGuid():N}"[..PurchaseOrder.CodeMaxLength];

    private static PostgresException PostgresError(DbUpdateException exception) =>
        Assert.IsType<PostgresException>(exception.InnerException);

    [Fact]
    public async Task SameCostInTwoLiveOrders_HitsTheMappedUniqueIndex()
    {
        var (bookingId, supplierId, serviceId, costId) = await SeedCostAsync();

        await using var context = fixture.CreateContext();
        for (var i = 0; i < 2; i++)
        {
            var order = new PurchaseOrder(UniqueCode(), bookingId, supplierId, fixture.UsdId);
            order.AddLine(costId, serviceId, "Hotel", 1, null, "PER_PERSON", 1m, 10m);
            context.Set<PurchaseOrder>().Add(order);
        }

        var error = PostgresError(
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync())
        );

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Equal("purchase_order_lines_cost_live_uidx", error.ConstraintName);
        Assert.True(UniqueConstraintMap.TryGetMessage(error.ConstraintName, out var message));
        Assert.Equal(UniqueConstraintMessages.BookingCostAlreadyOrdered, message);
    }

    [Fact]
    public async Task TwoOrdersWithTheSameCode_HitTheMappedUniqueIndex()
    {
        var (bookingId, supplierId, _, _) = await SeedCostAsync();
        var code = UniqueCode();

        await using var context = fixture.CreateContext();
        context
            .Set<PurchaseOrder>()
            .Add(new PurchaseOrder(code, bookingId, supplierId, fixture.UsdId));
        context
            .Set<PurchaseOrder>()
            .Add(new PurchaseOrder(code, bookingId, supplierId, fixture.UsdId));

        var error = PostgresError(
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync())
        );

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Equal("IX_purchase_orders_Code", error.ConstraintName);
        Assert.True(UniqueConstraintMap.TryGetMessage(error.ConstraintName, out var message));
        Assert.Equal(UniqueConstraintMessages.PurchaseOrderCodeTaken, message);
    }

    /// <summary>El 422 del borrado de un costo comprado (entrada agregada en T1).</summary>
    [Fact]
    public void TheCostForeignKey_HasItsFriendlyMessage()
    {
        Assert.True(
            ForeignKeyDeleteConstraintMap.TryGetMessage(
                "purchase_order_lines_cost_fkey",
                out var message
            )
        );
        Assert.Equal(DeleteConflictMessages.BookingCostInUseByPurchaseOrders, message);
    }
}
