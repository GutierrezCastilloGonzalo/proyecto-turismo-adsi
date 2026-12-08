using System.Text;
using Microsoft.EntityFrameworkCore;
using Purchases.Application.SupplierPayments.Commands;
using Purchases.Application.SupplierPayments.Dtos;
using Purchases.Domain.Entities;
using Purchases.Infrastructure.Repositories;
using Setup.Domain.Exceptions;
using Storage.Abstractions;

namespace Purchases.IntegrationTests;

/// <summary>
/// Adjuntar el voucher de un pago contra la base real y un storage en memoria
/// (<see cref="FakeStorageService"/>) que valida con el mismo <c>[FileConfig]</c> que el real:
/// ruta bajo el id del pago, reemplazo del anterior, rechazo por tipo o tamaño antes de subir, y
/// que no espera el lock de la orden.
/// </summary>
[Collection(nameof(PurchasesCollection))]
public sealed class SupplierPaymentReceiptTests(PurchasesFixture fixture)
{
    private static StorageFileDto Pdf(string name = "voucher.pdf")
    {
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.7\n% voucher de prueba\n");
        return new StorageFileDto(bytes, name, name, "application/pdf", bytes.Length);
    }

    private async Task<SupplierPaymentResponse> AttachAsync(
        Guid paymentId,
        StorageFileDto file,
        FakeStorageService storage
    )
    {
        await using var db = fixture.CreateContext();
        return await new AttachSupplierPaymentReceiptHandler(
            db,
            new AttachSupplierPaymentReceiptValidator(),
            new SupplierPaymentRepository(db),
            storage
        ).Handle(new AttachSupplierPaymentReceiptCommand(paymentId, file), default);
    }

    private async Task<SupplierPayment> LoadAsync(Guid paymentId)
    {
        await using var db = fixture.CreateContext();
        return await db.Set<SupplierPayment>().SingleAsync(p => p.Id == paymentId);
    }

    /// <summary>Orden enviada de 100 USD con un pago vigente de 40. Devuelve (orden, pago).</summary>
    private async Task<(Guid OrderId, Guid PaymentId)> SeedPaymentAsync(bool voided = false)
    {
        var bookingId = await fixture.SeedBookingAsync(new DateOnly(2026, 12, 1));
        var supplierId = await fixture.SeedSupplierAsync("Vera");
        var orderId = await fixture.SeedOrderAsync(
            bookingId,
            supplierId,
            fixture.UsdId,
            100m,
            PurchaseOrder.StatusSent
        );
        return (orderId, await fixture.SeedPaymentAsync(orderId, 40m, voided));
    }

    [Fact]
    public async Task Attach_StoresTheVoucherUnderThePaymentPath_AndSavesIt()
    {
        var (_, paymentId) = await SeedPaymentAsync();
        var storage = new FakeStorageService();

        var response = await AttachAsync(paymentId, Pdf(), storage);

        var key = Assert.Single(storage.Uploads);
        Assert.StartsWith($"supplier-payments/{paymentId}/receipt/", key);
        Assert.Equal($"{FakeStorageService.PublicUrl}/{key}", response.ReceiptUrl);
        Assert.Equal(paymentId, response.Id);
        var saved = await LoadAsync(paymentId);
        Assert.Equal(response.ReceiptUrl, saved.Receipt!.Url);
        Assert.Equal("voucher.pdf", saved.Receipt.FileName);
        Assert.Equal("application/pdf", saved.Receipt.ContentType);
    }

    [Fact]
    public async Task Attach_Again_ReplacesTheVoucher_AndDeletesThePreviousOne()
    {
        var (_, paymentId) = await SeedPaymentAsync();
        var storage = new FakeStorageService();
        var first = await AttachAsync(paymentId, Pdf("primero.pdf"), storage);

        var second = await AttachAsync(paymentId, Pdf("segundo.pdf"), storage);

        Assert.Equal(2, storage.Uploads.Count);
        Assert.Equal(first.ReceiptUrl, Assert.Single(storage.Deleted));
        Assert.Equal("segundo.pdf", (await LoadAsync(paymentId)).Receipt!.FileName);
        Assert.NotEqual(first.ReceiptUrl, second.ReceiptUrl);
    }

    [Fact]
    public async Task Attach_AFileThatIsNotAnImageOrPdf_IsRejected_BeforeUploading()
    {
        var (_, paymentId) = await SeedPaymentAsync();
        var storage = new FakeStorageService();
        var csv = Encoding.ASCII.GetBytes("monto,fecha\n40,2026-11-20\n");

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            AttachAsync(
                paymentId,
                new StorageFileDto(csv, "voucher.csv", "voucher.csv", "text/csv", csv.Length),
                storage
            )
        );

        Assert.StartsWith("Tipo de archivo no permitido", ex.Message);
        Assert.Empty(storage.Uploads);
        Assert.Null((await LoadAsync(paymentId)).Receipt);
    }

    [Fact]
    public async Task Attach_OverTheSizeLimit_IsRejected_BeforeUploading()
    {
        var (_, paymentId) = await SeedPaymentAsync();
        var storage = new FakeStorageService();
        var big = new byte[SupplierPayment.ReceiptMaxSizeBytes + 1];
        Encoding.ASCII.GetBytes("%PDF-1.7\n").CopyTo(big, 0);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            AttachAsync(
                paymentId,
                new StorageFileDto(big, "grande.pdf", "grande.pdf", "application/pdf", big.Length),
                storage
            )
        );

        Assert.StartsWith("El archivo excede el tamaño máximo", ex.Message);
        Assert.Empty(storage.Uploads);
    }

    [Fact]
    public async Task Attach_OnAVoidedPayment_IsRejected_BeforeUploading()
    {
        var (_, paymentId) = await SeedPaymentAsync(voided: true);
        var storage = new FakeStorageService();

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            AttachAsync(paymentId, Pdf(), storage)
        );

        Assert.Equal("Un pago anulado no admite voucher.", ex.Message);
        Assert.Empty(storage.Uploads);
    }

    [Fact]
    public async Task Attach_OfAnUnknownPayment_IsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            AttachAsync(Guid.NewGuid(), Pdf(), new FakeStorageService())
        );

    [Fact]
    public async Task Attach_DoesNotWaitForTheOrderLock()
    {
        var (orderId, paymentId) = await SeedPaymentAsync();
        await using var holder = fixture.CreateContext();
        await holder.BeginTransactionAsync();
        await new PurchaseOrderRepository(holder).FindDetailByIdForUpdateAsync(orderId);

        // Con la orden bloqueada por otra transacción, adjuntar termina igual (con lock esperaría
        // al commit y el WaitAsync vencería).
        var response = await AttachAsync(paymentId, Pdf(), new FakeStorageService())
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.NotNull(response.ReceiptUrl);
        await holder.RollbackTransactionAsync();
    }
}
