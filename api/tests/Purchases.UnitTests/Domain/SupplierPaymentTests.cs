using Purchases.Domain.Entities;
using Purchases.Domain.Enums;
using Setup.Domain.Exceptions;
using Storage.Domain.ValueObjects;

namespace Purchases.UnitTests.Domain;

public sealed class SupplierPaymentTests
{
    private static readonly Guid OrderId = Guid.NewGuid();
    private static readonly DateTimeOffset PaidAt = new(2026, 11, 12, 10, 0, 0, TimeSpan.Zero);

    private static SupplierPayment NewPayment(decimal amount = 150m, string? reference = "OP-77") =>
        SupplierPayment.Register(
            OrderId,
            amount,
            PaidAt,
            SupplierPaymentMethod.Transfer,
            reference
        );

    [Fact]
    public void Register_KeepsTheMovementActive()
    {
        var payment = NewPayment(reference: "  OP-77  ");

        Assert.Equal(OrderId, payment.PurchaseOrderId);
        Assert.Equal(150m, payment.Amount);
        Assert.Equal(PaidAt, payment.PaymentDate);
        Assert.Equal(SupplierPaymentMethod.Transfer, payment.Method);
        Assert.Equal("OP-77", payment.Reference);
        Assert.True(payment.CountsTowardsBalance);
        Assert.False(payment.HasReceipt);
    }

    [Fact]
    public void Register_NormalizesBlankReferenceToNull() =>
        Assert.Null(NewPayment(reference: "   ").Reference);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Register_Throws_WhenAmountIsNotPositive(decimal amount) =>
        Assert.Throws<DomainException>(() => NewPayment(amount));

    [Theory]
    [InlineData(0.004)]
    [InlineData(10.001)]
    public void Register_Throws_WhenAmountHasMoreThanTwoDecimals(decimal amount) =>
        Assert.Throws<DomainException>(() => NewPayment(amount));

    [Fact]
    public void Register_Throws_WithoutOrder() =>
        Assert.Throws<DomainException>(() =>
            SupplierPayment.Register(Guid.Empty, 10m, PaidAt, SupplierPaymentMethod.Cash)
        );

    [Fact]
    public void Register_Throws_WhenReferenceIsTooLong() =>
        Assert.Throws<DomainException>(() =>
            NewPayment(reference: new string('x', SupplierPayment.ReferenceMaxLength + 1))
        );

    [Fact]
    public void Void_StopsCountingAndKeepsTheReason()
    {
        var payment = NewPayment();

        payment.Void("  Monto mal digitado  ");

        Assert.False(payment.IsActive);
        Assert.False(payment.CountsTowardsBalance);
        Assert.Equal("Monto mal digitado", payment.VoidReason);
        Assert.NotNull(payment.DeletedAt);
    }

    [Fact]
    public void Void_Throws_WithoutReason() =>
        Assert.Throws<DomainException>(() => NewPayment().Void(" "));

    [Fact]
    public void Void_Throws_WhenAlreadyVoided()
    {
        var payment = NewPayment();
        payment.Void("Duplicado");

        Assert.Throws<DomainException>(() => payment.Void("Otra vez"));
    }

    [Fact]
    public void AttachReceipt_StoresTheVoucher()
    {
        var payment = NewPayment();

        payment.AttachReceipt(new StoredFile("https://files/voucher.pdf", "voucher.pdf"));

        Assert.True(payment.HasReceipt);
        Assert.Equal("voucher.pdf", payment.Receipt!.FileName);
    }

    [Fact]
    public void Register_MeasuresTheReferenceWithoutSurroundingSpaces()
    {
        var atTheLimit = new string('x', SupplierPayment.ReferenceMaxLength);

        Assert.Equal(atTheLimit, NewPayment(reference: "  " + atTheLimit + "  ").Reference);
    }

    [Fact]
    public void Void_AcceptsAReasonAtTheLimit_AndRejectsOneMore()
    {
        var atTheLimit = new string('m', SupplierPayment.VoidReasonMaxLength);
        var payment = NewPayment();

        Assert.Throws<DomainException>(() => NewPayment().Void(atTheLimit + "m"));
        payment.Void("  " + atTheLimit + "  ");

        Assert.Equal(atTheLimit, payment.VoidReason);
    }

    [Fact]
    public void AttachReceipt_Throws_WithoutFile() =>
        Assert.Throws<ArgumentNullException>(() => NewPayment().AttachReceipt(null!));

    [Fact]
    public void AttachReceipt_Throws_OnAVoidedPayment()
    {
        var payment = NewPayment();
        payment.Void("Duplicado");

        var ex = Assert.Throws<DomainException>(() =>
            payment.AttachReceipt(new StoredFile("https://files/voucher.pdf", "voucher.pdf"))
        );
        Assert.Equal("Un pago anulado no admite voucher.", ex.Message);
        Assert.False(payment.HasReceipt);
    }
}
