using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Setup.Domain.Exceptions;
using Storage.Domain.ValueObjects;

namespace Billing.UnitTests.Domain;

/// <summary>
/// El saldo de una reserva sale de estas reglas, así que son las que más caro cuesta romper: un
/// error acá no da excepción, da un número equivocado en una cuenta por cobrar.
/// </summary>
public sealed class PaymentTests
{
    private static readonly Guid HolderId = Guid.NewGuid();
    private static readonly DateTimeOffset Today = DateTimeOffset.UtcNow;

    private static Payment RegisterUsd(
        decimal amount = 100m,
        PaymentMethod method = PaymentMethod.Cash
    ) => Payment.Register(HolderId, amount, "USD", 1m, Today, method);

    private static Payment ApprovedUsd(decimal amount = 100m)
    {
        var payment = RegisterUsd(amount);
        payment.Approve();
        return payment;
    }

    // ── Conversión ───────────────────────────────────────────────────────────

    /// <summary>
    /// La tasa es la del voucher (3.80 soles por dólar) y se divide, no se multiplica. Al revés
    /// que <c>booking_items</c>, a propósito: este número tiene que poder compararse a simple
    /// vista con el comprobante del banco.
    /// </summary>
    [Fact]
    public void Register_ConvertsWithTheFrozenRate()
    {
        var payment = Payment.Register(HolderId, 380m, "PEN", 3.80m, Today, PaymentMethod.Transfer);

        Assert.Equal(380m, payment.Amount);
        Assert.Equal("PEN", payment.Currency);
        Assert.Equal(100m, payment.ConvertedAmount);
    }

    [Fact]
    public void Register_RoundsTheConvertedAmountToCents()
    {
        var payment = Payment.Register(HolderId, 100m, "PEN", 3.786m, Today, PaymentMethod.Cash);

        // 26.4131... redondeado a centavos.
        Assert.Equal(26.41m, payment.ConvertedAmount);
    }

    [Fact]
    public void Register_UppercasesTheCurrency()
    {
        var payment = Payment.Register(HolderId, 10m, "pen", 3.8m, Today, PaymentMethod.Cash);

        Assert.Equal("PEN", payment.Currency);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Register_Throws_WhenAmountIsNotPositive(decimal amount) =>
        Assert.Throws<DomainException>(() =>
            Payment.Register(HolderId, amount, "USD", 1m, Today, PaymentMethod.Cash)
        );

    [Fact]
    public void Register_Throws_WhenExchangeRateIsZero() =>
        Assert.Throws<DomainException>(() =>
            Payment.Register(HolderId, 10m, "USD", 0m, Today, PaymentMethod.Cash)
        );

    [Theory]
    [InlineData("US")]
    [InlineData("DOLAR")]
    public void Register_Throws_WhenCurrencyIsNotThreeLetters(string currency) =>
        Assert.Throws<DomainException>(() =>
            Payment.Register(HolderId, 10m, currency, 1m, Today, PaymentMethod.Cash)
        );

    // ── Efecto sobre el saldo ────────────────────────────────────────────────

    [Fact]
    public void APendingPayment_DoesNotMoveTheBalance()
    {
        var payment = RegisterUsd();

        Assert.Equal(PaymentStatus.Verifying, payment.Status);
        Assert.Equal(0m, payment.BalanceEffect);
    }

    [Fact]
    public void AnApprovedPayment_AddsToTheBalance()
    {
        var payment = ApprovedUsd(250m);

        Assert.Equal(250m, payment.BalanceEffect);
    }

    [Fact]
    public void ARejectedPayment_DoesNotMoveTheBalance()
    {
        var payment = RegisterUsd();
        payment.Reject();

        Assert.Equal(0m, payment.BalanceEffect);
    }

    [Fact]
    public void AnArchivedPayment_StopsCountingEvenIfApproved()
    {
        var payment = ApprovedUsd();
        payment.Deactivate();

        Assert.Equal(0m, payment.BalanceEffect);
    }

    [Fact]
    public void AnApprovedRefund_SubtractsFromTheBalance()
    {
        var original = ApprovedUsd(100m);
        // En efectivo: la exigencia de comprobante aplica igual a las devoluciones, y acá lo que
        // se prueba es el efecto sobre el saldo.
        var refund = Payment.Reverse(original, 40m, 1m, Today, PaymentMethod.Cash);
        refund.Approve();

        Assert.True(refund.IsReversal);
        Assert.Equal(-40m, refund.BalanceEffect);
        // El original no se toca: el rastro de lo que entró se conserva.
        Assert.Equal(100m, original.BalanceEffect);
    }

    // ── Transiciones ─────────────────────────────────────────────────────────

    [Fact]
    public void Approve_Throws_WhenAlreadyResolved()
    {
        var payment = ApprovedUsd();

        Assert.Throws<DomainException>(payment.Approve);
        Assert.Throws<DomainException>(payment.Reject);
    }

    [Fact]
    public void Update_Throws_OnceApproved()
    {
        var payment = ApprovedUsd();

        Assert.Throws<DomainException>(() =>
            payment.Update(50m, "USD", 1m, Today, PaymentMethod.Cash, null)
        );
    }

    [Fact]
    public void Update_RecalculatesTheConvertedAmount()
    {
        var payment = RegisterUsd();

        payment.Update(350m, "PEN", 3.5m, Today, PaymentMethod.Transfer, "OP-9");

        Assert.Equal(100m, payment.ConvertedAmount);
        Assert.Equal("PEN", payment.Currency);
    }

    // ── Comprobante ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData(PaymentMethod.Transfer)]
    [InlineData(PaymentMethod.Card)]
    public void Approve_Throws_WithoutReceipt_ForBankBackedMethods(PaymentMethod method)
    {
        var payment = RegisterUsd(method: method);

        Assert.Throws<DomainException>(payment.Approve);
    }

    [Theory]
    [InlineData(PaymentMethod.Transfer)]
    [InlineData(PaymentMethod.Card)]
    public void Approve_Works_OnceTheReceiptIsAttached(PaymentMethod method)
    {
        var payment = RegisterUsd(method: method);
        payment.AttachReceipt(new StoredFile("https://files/voucher.pdf", "voucher.pdf"));

        payment.Approve();

        Assert.Equal(PaymentStatus.Approved, payment.Status);
    }

    [Fact]
    public void Approve_NeedsNoReceipt_ForCash()
    {
        var payment = RegisterUsd(method: PaymentMethod.Cash);

        payment.Approve();

        Assert.Equal(PaymentStatus.Approved, payment.Status);
    }

    // ── Devoluciones ─────────────────────────────────────────────────────────

    [Fact]
    public void Reverse_InheritsTheOriginalCurrency()
    {
        var original = Payment.Register(HolderId, 380m, "PEN", 3.80m, Today, PaymentMethod.Cash);
        original.Approve();

        var refund = Payment.Reverse(original, 100m, 3.90m, Today, PaymentMethod.Cash);

        Assert.Equal("PEN", refund.Currency);
        Assert.Equal(original.Id, refund.ReversesPaymentId);
    }

    [Fact]
    public void Reverse_Throws_WhenTheOriginalIsNotApproved()
    {
        var pending = RegisterUsd();

        Assert.Throws<DomainException>(() =>
            Payment.Reverse(pending, 10m, 1m, Today, PaymentMethod.Cash)
        );
    }

    [Fact]
    public void Reverse_Throws_WhenRefundingMoreThanTheOriginal()
    {
        var original = ApprovedUsd(100m);

        Assert.Throws<DomainException>(() =>
            Payment.Reverse(original, 101m, 1m, Today, PaymentMethod.Cash)
        );
    }

    /// <summary>
    /// El tope se compara en la moneda de la reserva, no en la original. Como la tasa divide, una
    /// tasa MÁS BAJA devuelve más dólares: los mismos 380 soles a 3.50 son 108.57, más que los 100
    /// que entraron.
    /// </summary>
    [Fact]
    public void Reverse_ComparesInBookingCurrency_NotInTheOriginalOne()
    {
        var original = Payment.Register(HolderId, 380m, "PEN", 3.80m, Today, PaymentMethod.Cash);
        original.Approve();

        Assert.Throws<DomainException>(() =>
            Payment.Reverse(original, 380m, 3.50m, Today, PaymentMethod.Cash)
        );
    }

    /// <summary>La contracara: a una tasa más alta, los mismos soles son menos dólares y entra.</summary>
    [Fact]
    public void Reverse_Allows_TheSameLocalAmountAtAHigherRate()
    {
        var original = Payment.Register(HolderId, 380m, "PEN", 3.80m, Today, PaymentMethod.Cash);
        original.Approve();

        var refund = Payment.Reverse(original, 380m, 4.00m, Today, PaymentMethod.Cash);

        Assert.Equal(95m, refund.ConvertedAmount);
    }

    [Fact]
    public void ARefundBankTransfer_AlsoNeedsAReceipt()
    {
        var original = ApprovedUsd(100m);
        var refund = Payment.Reverse(original, 40m, 1m, Today, PaymentMethod.Transfer);

        Assert.Throws<DomainException>(refund.Approve);
    }

    [Fact]
    public void Reverse_Throws_WhenReversingARefund()
    {
        var original = ApprovedUsd(100m);
        var refund = Payment.Reverse(original, 50m, 1m, Today, PaymentMethod.Cash);
        refund.Approve();

        Assert.Throws<DomainException>(() =>
            Payment.Reverse(refund, 10m, 1m, Today, PaymentMethod.Cash)
        );
    }

    [Fact]
    public void ARefund_StartsPendingLikeAnyOtherMovement()
    {
        var original = ApprovedUsd(100m);

        var refund = Payment.Reverse(original, 40m, 1m, Today, PaymentMethod.Cash);

        Assert.Equal(PaymentStatus.Verifying, refund.Status);
        Assert.Equal(0m, refund.BalanceEffect);
    }
}
