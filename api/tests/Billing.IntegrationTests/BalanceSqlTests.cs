using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Infrastructure.Repositories;
using Xunit;

namespace Billing.IntegrationTests;

/// <summary>
/// El neto cobrado se calcula en SQL con un CASE sobre <c>ReversesPaymentId</c>. Un fake en memoria
/// pasaría en verde aunque la expresión no se tradujera o sumara mal: esto corre contra Postgres.
/// </summary>
[Collection(nameof(BillingCollection))]
public sealed class BalanceSqlTests(BillingFixture fixture)
{
    private static readonly DateTimeOffset Today = DateTimeOffset.UtcNow;

    /// <summary>
    /// El titular se crea a mano: el fixture arma el <c>DbContext</c> directamente y ahí no corren
    /// los interceptores, así que el alta automática por evento no se dispara. Esa ruta se prueba
    /// aparte, en <see cref="OpenReceivableTests"/>.
    /// </summary>
    private async Task<Guid> SeedHolderAsync(decimal assigned = 1000m)
    {
        var bookingId = await fixture.SeedBookingAsync(assigned);

        await using var db = fixture.CreateContext();
        var holder = new PaymentHolder(bookingId, "Titular de prueba", assigned);
        db.Set<PaymentHolder>().Add(holder);
        await db.SaveChangesAsync();

        return holder.Id;
    }

    private async Task AddAsync(params Payment[] payments)
    {
        await using var db = fixture.CreateContext();
        db.Set<Payment>().AddRange(payments);
        await db.SaveChangesAsync();
    }

    private static Payment Approved(Guid holderId, decimal amount)
    {
        var payment = Payment.Register(holderId, amount, "USD", 1m, Today, PaymentMethod.Cash);
        payment.Approve();
        return payment;
    }

    [Fact]
    public async Task Sums_OnlyApprovedPayments()
    {
        var holderId = await SeedHolderAsync();
        var pending = Payment.Register(holderId, 500m, "USD", 1m, Today, PaymentMethod.Cash);
        await AddAsync(Approved(holderId, 300m), pending);

        await using var db = fixture.CreateContext();
        var total = await new PaymentRepository(db).SumApprovedAmountAsync(holderId);

        Assert.Equal(300m, total);
    }

    [Fact]
    public async Task Subtracts_ApprovedRefunds()
    {
        var holderId = await SeedHolderAsync();
        var original = Approved(holderId, 300m);
        await AddAsync(original);

        var refund = Payment.Reverse(original, 120m, 1m, Today, PaymentMethod.Cash);
        refund.Approve();
        await AddAsync(refund);

        await using var db = fixture.CreateContext();
        var total = await new PaymentRepository(db).SumApprovedAmountAsync(holderId);

        Assert.Equal(180m, total);
    }

    [Fact]
    public async Task Ignores_PendingRefunds()
    {
        var holderId = await SeedHolderAsync();
        var original = Approved(holderId, 300m);
        await AddAsync(original);

        // Sin aprobar: no debe mover nada todavía.
        await AddAsync(Payment.Reverse(original, 120m, 1m, Today, PaymentMethod.Cash));

        await using var db = fixture.CreateContext();
        var total = await new PaymentRepository(db).SumApprovedAmountAsync(holderId);

        Assert.Equal(300m, total);
    }

    /// <summary>
    /// El neto suma <c>ConvertedAmount</c>, nunca <c>Amount</c>: 380 PEN a 3.80 son 100 USD, y
    /// sumar 380 contra un total en dólares daría un saldo absurdo.
    /// </summary>
    [Fact]
    public async Task Sums_InBookingCurrency_NotInTheOneThatCameIn()
    {
        var holderId = await SeedHolderAsync();
        var soles = Payment.Register(holderId, 380m, "PEN", 3.80m, Today, PaymentMethod.Cash);
        soles.Approve();
        await AddAsync(soles, Approved(holderId, 50m));

        await using var db = fixture.CreateContext();
        var total = await new PaymentRepository(db).SumApprovedAmountAsync(holderId);

        Assert.Equal(150m, total);
    }

    [Fact]
    public async Task Ignores_ArchivedPayments()
    {
        var holderId = await SeedHolderAsync();
        var archived = Approved(holderId, 200m);
        archived.Deactivate();
        await AddAsync(Approved(holderId, 100m), archived);

        await using var db = fixture.CreateContext();
        var total = await new PaymentRepository(db).SumApprovedAmountAsync(holderId);

        Assert.Equal(100m, total);
    }

    [Fact]
    public async Task GroupsByHolder_InASingleQuery()
    {
        var firstHolder = await SeedHolderAsync();
        var secondHolder = await SeedHolderAsync();
        await AddAsync(Approved(firstHolder, 100m), Approved(secondHolder, 250m));

        await using var db = fixture.CreateContext();
        var totals = await new PaymentRepository(db).SumApprovedAmountByHoldersAsync([
            firstHolder,
            secondHolder,
        ]);

        Assert.Equal(100m, totals[firstHolder]);
        Assert.Equal(250m, totals[secondHolder]);
    }

    [Fact]
    public async Task ReturnsEmpty_WithoutHolders()
    {
        await using var db = fixture.CreateContext();
        var totals = await new PaymentRepository(db).SumApprovedAmountByHoldersAsync([]);

        Assert.Empty(totals);
    }
}
