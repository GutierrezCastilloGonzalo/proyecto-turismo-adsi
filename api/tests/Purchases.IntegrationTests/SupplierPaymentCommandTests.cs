using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Application.SupplierPayments.Commands;
using Purchases.Domain.Entities;
using Purchases.Domain.Enums;
using Purchases.Infrastructure.Repositories;
using Sales.Application;
using Sales.Infrastructure.Repositories;
using Setup.Domain.Exceptions;
using Setup.Infrastructure.Sync;
using TourismHub.Infrastructure.Persistence;

namespace Purchases.IntegrationTests;

/// <summary>
/// Registrar y anular pagos contra la base real: el tope (no pagar más que el total) con la orden
/// bloqueada, que un pago anulado libere el saldo, y la concurrencia de dos pagos a la misma orden.
///
/// <para>
/// Los tests de concurrencia usan <see cref="PurchasesFixture.RunWhileAnotherTransactionHoldsAsync"/>:
/// otro comando real corre dentro de una transacción que no confirma (y retiene el lock de la
/// orden), el comando del test arranca y tiene que quedar esperando; recién entonces se confirma.
/// Sin el <c>FOR UPDATE</c> el segundo comando no espera a nadie y el fixture falla con
/// <see cref="TimeoutException"/>; si además se le diera tiempo, sumaría lo pagado sin el primer
/// pago y sobrepagaría.
/// </para>
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class SupplierPaymentCommandTests(PurchasesFixture fixture)
{
    private static readonly DateTimeOffset PaidAt = new(2026, 11, 20, 15, 0, 0, TimeSpan.Zero);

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

    private static RegisterSupplierPaymentHandler RegisterHandler(ApplicationDbContext db) =>
        new(
            db,
            new RegisterSupplierPaymentValidator(),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        );

    private static VoidSupplierPaymentHandler VoidHandler(ApplicationDbContext db) =>
        new(
            db,
            new VoidSupplierPaymentValidator(),
            new PurchaseOrderRepository(db),
            new SupplierPaymentRepository(db)
        );

    private static RegisterSupplierPaymentCommand Pay(
        Guid orderId,
        decimal amount,
        string? reference = null
    ) => new(orderId, amount, PaidAt, SupplierPaymentMethod.Transfer, reference);

    private async Task<PurchaseOrderResponse> RegisterAsync(
        Guid orderId,
        decimal amount,
        string? reference = null
    )
    {
        await using var db = fixture.CreateContext();
        return await RegisterHandler(db).Handle(Pay(orderId, amount, reference), default);
    }

    private async Task<PurchaseOrderResponse> VoidAsync(
        Guid paymentId,
        string reason = "Monto mal digitado"
    )
    {
        await using var db = fixture.CreateContext();
        return await VoidHandler(db)
            .Handle(new VoidSupplierPaymentCommand(paymentId, reason), default);
    }

    private async Task<List<SupplierPayment>> PaymentsOfAsync(Guid orderId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<SupplierPayment>()
            .Where(p => p.PurchaseOrderId == orderId)
            .ToListAsync();
    }

    /// <summary>
    /// Orden de Ana por 100 USD (2 × 50) generada desde una reserva confirmada y llevada a
    /// <paramref name="status"/> (CANCELLED: enviada y después anulada).
    /// </summary>
    private async Task<Guid> SeedOrderAsync(string status)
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
        var orderId = Assert.Single((await GenerateAsync(bookingId)).Created).Id;

        await using var db = fixture.CreateContext();
        var order = (await new PurchaseOrderRepository(db).FindByIdAsync(orderId))!;
        if (status != PurchaseOrder.StatusDraft)
            order.Send();
        if (status == PurchaseOrder.StatusConfirmed)
            order.Confirm("RES-1");
        if (status == PurchaseOrder.StatusCancelled)
            order.Cancel("El proveedor no tiene cupo");
        await db.SaveChangesAsync();
        return orderId;
    }

    [Fact]
    public async Task Register_WithinTheBalance_SavesThePayment_AndReturnsTheOrderWithIt()
    {
        var orderId = await SeedOrderAsync(PurchaseOrder.StatusSent);

        var order = await RegisterAsync(orderId, 40m, "  OP-1  ");

        Assert.Equal(40m, order.PaidAmount);
        Assert.Equal(60m, order.Balance);
        Assert.Equal(PurchaseOrder.PaymentPartial, order.PaymentStatus);
        var payment = Assert.Single(order.Payments);
        Assert.Equal(40m, payment.Amount);
        Assert.Equal(PaidAt, payment.PaymentDate);
        Assert.Equal(SupplierPaymentMethod.Transfer, payment.Method);
        Assert.Equal("OP-1", payment.Reference);
        Assert.True(payment.IsActive);
        var saved = Assert.Single(await PaymentsOfAsync(orderId));
        Assert.Equal(payment.Id, saved.Id);
        Assert.Equal(40m, saved.Amount);
        Assert.True(saved.IsActive);
    }

    [Fact]
    public async Task Register_OnAConfirmedOrder_CanPayExactlyTheBalance()
    {
        var orderId = await SeedOrderAsync(PurchaseOrder.StatusConfirmed);
        await RegisterAsync(orderId, 60m);

        var order = await RegisterAsync(orderId, 40m);

        Assert.Equal(100m, order.PaidAmount);
        Assert.Equal(0m, order.Balance);
        Assert.Equal(PurchaseOrder.PaymentPaid, order.PaymentStatus);
        Assert.Equal(2, order.Payments.Count);
    }

    [Fact]
    public async Task Register_OverTheBalance_IsRejected_AndNothingIsSaved()
    {
        var orderId = await SeedOrderAsync(PurchaseOrder.StatusSent);
        await RegisterAsync(orderId, 60m);

        var ex = await Assert.ThrowsAsync<DomainException>(() => RegisterAsync(orderId, 50m));

        Assert.Equal("El pago supera el saldo de la orden (40.00).", ex.Message);
        Assert.Equal(60m, Assert.Single(await PaymentsOfAsync(orderId)).Amount);
    }

    [Theory]
    [InlineData(PurchaseOrder.StatusDraft)]
    [InlineData(PurchaseOrder.StatusCancelled)]
    public async Task Register_OnADraftOrCancelledOrder_IsRejected(string status)
    {
        var orderId = await SeedOrderAsync(status);

        var ex = await Assert.ThrowsAsync<DomainException>(() => RegisterAsync(orderId, 10m));

        Assert.Equal("Sólo se registran pagos de una orden enviada o confirmada.", ex.Message);
        Assert.Empty(await PaymentsOfAsync(orderId));
    }

    [Fact]
    public async Task Register_OnAnUnknownOrder_IsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => RegisterAsync(Guid.NewGuid(), 10m));

    [Fact]
    public async Task Void_FreesTheBalance_AndTheOrderCanBePaidAgain()
    {
        var orderId = await SeedOrderAsync(PurchaseOrder.StatusSent);
        var paymentId = Assert.Single((await RegisterAsync(orderId, 100m)).Payments).Id;

        var afterVoid = await VoidAsync(paymentId, "  Monto mal digitado  ");

        Assert.Equal(0m, afterVoid.PaidAmount);
        Assert.Equal(100m, afterVoid.Balance);
        Assert.Equal(PurchaseOrder.PaymentUnpaid, afterVoid.PaymentStatus);
        var voided = Assert.Single(afterVoid.Payments);
        Assert.False(voided.IsActive);
        Assert.Equal("Monto mal digitado", voided.VoidReason);

        var repaid = await RegisterAsync(orderId, 100m);

        Assert.Equal(100m, repaid.PaidAmount);
        Assert.Equal(2, repaid.Payments.Count);
        var saved = await PaymentsOfAsync(orderId);
        Assert.Single(saved, p => p.IsActive);
        Assert.Equal("Monto mal digitado", Assert.Single(saved, p => !p.IsActive).VoidReason);
    }

    [Fact]
    public async Task Void_Twice_IsRejected()
    {
        var orderId = await SeedOrderAsync(PurchaseOrder.StatusSent);
        var paymentId = Assert.Single((await RegisterAsync(orderId, 30m)).Payments).Id;
        await VoidAsync(paymentId);

        var ex = await Assert.ThrowsAsync<DomainException>(() => VoidAsync(paymentId));

        Assert.Equal("Este pago ya está anulado.", ex.Message);
    }

    [Fact]
    public async Task Void_OfAnUnknownPayment_IsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => VoidAsync(Guid.NewGuid()));

    [Fact]
    public async Task Register_TwoConcurrentPaymentsOverTheBalance_OnlyTheFirstIsSaved()
    {
        var orderId = await SeedOrderAsync(PurchaseOrder.StatusSent);

        // El primero (60 de 100) queda guardado sin confirmar y con la orden bloqueada; el
        // segundo (otros 60) arranca mientras tanto y tiene que esperarlo.
        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            db => RegisterHandler(db).Handle(Pay(orderId, 60m, "PRIMERO"), default),
            () => RegisterAsync(orderId, 60m, "SEGUNDO")
        );

        var ex = await Assert.ThrowsAsync<DomainException>(() => running);
        Assert.Equal("El pago supera el saldo de la orden (40.00).", ex.Message);
        Assert.Equal("PRIMERO", Assert.Single(await PaymentsOfAsync(orderId)).Reference);
    }

    [Fact]
    public async Task Void_TwoConcurrentVoids_TheSecondSeesItAlreadyVoided()
    {
        var orderId = await SeedOrderAsync(PurchaseOrder.StatusSent);
        var paymentId = Assert.Single((await RegisterAsync(orderId, 30m)).Payments).Id;

        // El primero anula y retiene el lock de la orden sin confirmar; el segundo tiene que
        // esperar ese lock ANTES de cargar el pago. Si lo cargara antes, lo vería vigente, lo
        // anularía otra vez y pisaría el motivo.
        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            db =>
                VoidHandler(db)
                    .Handle(new VoidSupplierPaymentCommand(paymentId, "Primero"), default),
            () => VoidAsync(paymentId, "Segundo")
        );

        var ex = await Assert.ThrowsAsync<DomainException>(() => running);
        Assert.Equal("Este pago ya está anulado.", ex.Message);
        Assert.Equal("Primero", Assert.Single(await PaymentsOfAsync(orderId)).VoidReason);
    }

    [Fact]
    public async Task Register_WaitsForAConcurrentVoid_AndThenUsesTheFreedBalance()
    {
        var orderId = await SeedOrderAsync(PurchaseOrder.StatusSent);
        var paymentId = Assert.Single((await RegisterAsync(orderId, 100m)).Payments).Id;

        var running = await fixture.RunWhileAnotherTransactionHoldsAsync(
            db =>
                VoidHandler(db)
                    .Handle(new VoidSupplierPaymentCommand(paymentId, "Duplicado"), default),
            () => RegisterAsync(orderId, 100m, "REEMPLAZO")
        );

        var order = await running;
        Assert.Equal(100m, order.PaidAmount);
        Assert.Equal(2, order.Payments.Count);
        var saved = await PaymentsOfAsync(orderId);
        Assert.Equal("REEMPLAZO", Assert.Single(saved, p => p.IsActive).Reference);
    }
}
