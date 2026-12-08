using FluentValidation.TestHelper;
using Purchases.Application.SupplierPayments.Commands;
using Purchases.Domain.Entities;
using Purchases.Domain.Enums;
using Storage.Abstractions;

namespace Purchases.UnitTests.Application;

public sealed class SupplierPaymentValidatorTests
{
    private static readonly DateTimeOffset PaidAt = new(2026, 11, 20, 15, 0, 0, TimeSpan.Zero);

    private readonly RegisterSupplierPaymentValidator _register = new();
    private readonly VoidSupplierPaymentValidator _void = new();
    private readonly AttachSupplierPaymentReceiptValidator _attach = new();

    private static StorageFileDto Voucher(byte[] buffer) =>
        new(buffer, "voucher.pdf", "voucher.pdf", "application/pdf", buffer.Length);

    private static RegisterSupplierPaymentCommand Payment(
        decimal amount = 150m,
        SupplierPaymentMethod? method = SupplierPaymentMethod.Transfer,
        string? reference = "OP-77"
    ) => new(Guid.NewGuid(), amount, PaidAt, method, reference);

    [Fact]
    public void Register_Valid_Passes() =>
        _register.TestValidate(Payment()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Register_EmptyOrder_Fails() =>
        _register
            .TestValidate(Payment() with { PurchaseOrderId = Guid.Empty })
            .ShouldHaveValidationErrorFor(x => x.PurchaseOrderId);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Register_NonPositiveAmount_Fails(decimal amount) =>
        _register
            .TestValidate(Payment(amount))
            .ShouldHaveValidationErrorFor(x => x.Amount)
            .WithErrorMessage("El monto debe ser mayor a cero.");

    [Theory]
    [InlineData(10.001)]
    [InlineData(10_000_000_000.0)]
    public void Register_AmountThatDoesNotFitNumeric12_2_Fails(decimal amount) =>
        _register
            .TestValidate(Payment(amount))
            .ShouldHaveValidationErrorFor(x => x.Amount)
            .WithErrorMessage("El monto admite como máximo 10 enteros y 2 decimales.");

    [Fact]
    public void Register_LargestAmountThatFits_Passes() =>
        _register.TestValidate(Payment(9_999_999_999.99m)).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Register_UnknownMethod_Fails() =>
        _register
            .TestValidate(Payment(method: (SupplierPaymentMethod)99))
            .ShouldHaveValidationErrorFor(x => x.Method)
            .WithErrorMessage("El método de pago no es válido.");

    [Fact]
    public void Register_WithoutMethod_Fails() =>
        _register
            .TestValidate(Payment() with { Method = null })
            .ShouldHaveValidationErrorFor(x => x.Method)
            .WithErrorMessage("El método de pago es obligatorio.");

    [Fact]
    public void Register_WithoutPaymentDate_Fails() =>
        _register
            .TestValidate(Payment() with { PaymentDate = default })
            .ShouldHaveValidationErrorFor(x => x.PaymentDate);

    [Fact]
    public void Register_ReferenceIsMeasuredWithoutSurroundingSpaces()
    {
        var atTheLimit = new string('x', SupplierPayment.ReferenceMaxLength);

        _register
            .TestValidate(Payment(reference: "  " + atTheLimit + "  "))
            .ShouldNotHaveAnyValidationErrors();
        _register
            .TestValidate(Payment(reference: atTheLimit + "x"))
            .ShouldHaveValidationErrorFor(x => x.Reference);
    }

    [Fact]
    public void Void_Valid_Passes() =>
        _void
            .TestValidate(new VoidSupplierPaymentCommand(Guid.NewGuid(), "Duplicado"))
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Void_EmptyPayment_Fails() =>
        _void
            .TestValidate(new VoidSupplierPaymentCommand(Guid.Empty, "Duplicado"))
            .ShouldHaveValidationErrorFor(x => x.PaymentId);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Void_BlankReason_Fails(string reason) =>
        _void
            .TestValidate(new VoidSupplierPaymentCommand(Guid.NewGuid(), reason))
            .ShouldHaveValidationErrorFor(x => x.Reason)
            .WithErrorMessage("El motivo de anulación es obligatorio.");

    [Fact]
    public void Void_ReasonIsMeasuredWithoutSurroundingSpaces()
    {
        var atTheLimit = new string('m', SupplierPayment.VoidReasonMaxLength);

        _void
            .TestValidate(new VoidSupplierPaymentCommand(Guid.NewGuid(), "  " + atTheLimit + "  "))
            .ShouldNotHaveAnyValidationErrors();
        _void
            .TestValidate(new VoidSupplierPaymentCommand(Guid.NewGuid(), atTheLimit + "m"))
            .ShouldHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void Attach_Valid_Passes() =>
        _attach
            .TestValidate(
                new AttachSupplierPaymentReceiptCommand(Guid.NewGuid(), Voucher([1, 2, 3]))
            )
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Attach_EmptyPayment_Fails() =>
        _attach
            .TestValidate(new AttachSupplierPaymentReceiptCommand(Guid.Empty, Voucher([1, 2, 3])))
            .ShouldHaveValidationErrorFor(x => x.PaymentId);

    [Fact]
    public void Attach_WithoutFile_Fails() =>
        _attach
            .TestValidate(new AttachSupplierPaymentReceiptCommand(Guid.NewGuid(), null!))
            .ShouldHaveValidationErrorFor(x => x.File)
            .WithErrorMessage("El archivo es obligatorio.");

    [Fact]
    public void Attach_EmptyFile_Fails() =>
        _attach
            .TestValidate(new AttachSupplierPaymentReceiptCommand(Guid.NewGuid(), Voucher([])))
            .ShouldHaveValidationErrorFor(x => x.File.Buffer)
            .WithErrorMessage("El archivo está vacío.");
}
