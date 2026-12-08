using Purchases.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Purchases.UnitTests.Domain;

public sealed class PurchaseOrderTests
{
    private static readonly Guid BookingId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid ServiceId = Guid.NewGuid();

    private static PurchaseOrder NewOrder() =>
        new("OC-2026-0001", BookingId, SupplierId, CurrencyId);

    private static PurchaseOrderLine AddHotelLine(
        PurchaseOrder order,
        Guid? costId = null,
        decimal quantity = 2m,
        decimal unitPrice = 50m
    ) =>
        order.AddLine(
            costId ?? Guid.NewGuid(),
            ServiceId,
            "  Hotel Cusco  ",
            1,
            new DateOnly(2026, 12, 1),
            "PER_ROOM_NIGHT",
            quantity,
            unitPrice
        );

    [Fact]
    public void Create_StartsAsDraftWithZeroTotal()
    {
        var order = NewOrder();

        Assert.Equal(PurchaseOrder.StatusDraft, order.Status);
        Assert.Equal("OC-2026-0001", order.Code);
        Assert.Equal(0m, order.TotalAmount);
        Assert.Empty(order.Lines);
        Assert.True(order.CanEditLines);
        Assert.True(order.IsLive);
        Assert.False(order.CanReceivePayments);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Throws_WhenCodeIsBlank(string code) =>
        Assert.Throws<DomainException>(() =>
            new PurchaseOrder(code, BookingId, SupplierId, CurrencyId)
        );

    [Fact]
    public void Create_Throws_WithoutBookingSupplierOrCurrency()
    {
        Assert.Throws<DomainException>(() =>
            new PurchaseOrder("OC-1", Guid.Empty, SupplierId, CurrencyId)
        );
        Assert.Throws<DomainException>(() =>
            new PurchaseOrder("OC-1", BookingId, Guid.Empty, CurrencyId)
        );
        Assert.Throws<DomainException>(() =>
            new PurchaseOrder("OC-1", BookingId, SupplierId, Guid.Empty)
        );
    }

    [Fact]
    public void AddLine_SnapshotsTheCostAndRecalculatesTotal()
    {
        var order = NewOrder();
        var costId = Guid.NewGuid();

        var line = AddHotelLine(order, costId, quantity: 3m, unitPrice: 45.5m);

        Assert.Equal(order.Id, line.PurchaseOrderId);
        Assert.Equal(costId, line.BookingItineraryCostId);
        Assert.Equal("Hotel Cusco", line.ServiceName);
        Assert.Equal(136.5m, line.LineTotal);
        Assert.Equal(136.5m, order.TotalAmount);
        Assert.Single(order.Lines);
    }

    [Fact]
    public void AddLine_Throws_ForFreeCosts()
    {
        var order = NewOrder();

        Assert.Throws<DomainException>(() =>
            order.AddLine(Guid.NewGuid(), ServiceId, "Entrada", 1, null, "FREE", 1m, 0m)
        );
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, -1)]
    [InlineData(1.005, 10)]
    [InlineData(1, 10.001)]
    public void AddLine_Throws_ForInvalidQuantityOrPrice(decimal quantity, decimal unitPrice)
    {
        var order = NewOrder();

        Assert.Throws<DomainException>(() =>
            AddHotelLine(order, quantity: quantity, unitPrice: unitPrice)
        );
    }

    [Fact]
    public void AddLine_Throws_WhenTheSameCostIsAddedTwice()
    {
        var order = NewOrder();
        var costId = Guid.NewGuid();
        AddHotelLine(order, costId);

        Assert.Throws<DomainException>(() => AddHotelLine(order, costId));
    }

    [Fact]
    public void AddLine_Throws_WhenOrderIsNotDraft()
    {
        var order = NewOrder();
        AddHotelLine(order);
        order.Send();

        Assert.Throws<DomainException>(() => AddHotelLine(order));
    }

    [Fact]
    public void UpdateLine_Throws_WhenOrderIsNotDraft()
    {
        var order = NewOrder();
        var line = AddHotelLine(order);
        order.Send();

        Assert.Throws<DomainException>(() => order.UpdateLine(line.Id, 1m, 10m));
    }

    [Fact]
    public void RemoveLine_Throws_WhenOrderIsNotDraft()
    {
        var order = NewOrder();
        var line = AddHotelLine(order);
        order.Send();

        Assert.Throws<DomainException>(() => order.RemoveLine(line.Id));
        Assert.Single(order.Lines);
    }

    [Fact]
    public void UpdateLine_ChangesAgreedPriceAndTotal()
    {
        var order = NewOrder();
        var line = AddHotelLine(order, quantity: 2m, unitPrice: 50m);

        order.UpdateLine(line.Id, 2m, 40m);

        Assert.Equal(40m, line.UnitPrice);
        Assert.Equal(80m, order.TotalAmount);
    }

    [Fact]
    public void RemoveLine_DropsItAndRecalculatesTotal()
    {
        var order = NewOrder();
        var first = AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        AddHotelLine(order, quantity: 1m, unitPrice: 30m);

        order.RemoveLine(first.Id);

        Assert.Single(order.Lines);
        Assert.Equal(30m, order.TotalAmount);
    }

    [Fact]
    public void RemoveLine_Throws_ForUnknownLine()
    {
        var order = NewOrder();

        Assert.Throws<DomainException>(() => order.RemoveLine(Guid.NewGuid()));
    }

    [Fact]
    public void Send_Throws_WithoutLines() =>
        Assert.Throws<DomainException>(() => NewOrder().Send());

    [Fact]
    public void Send_MovesDraftToSent()
    {
        var order = NewOrder();
        AddHotelLine(order);

        order.Send();

        Assert.Equal(PurchaseOrder.StatusSent, order.Status);
        Assert.NotNull(order.SentAt);
        Assert.False(order.CanEditLines);
        Assert.True(order.CanReceivePayments);
    }

    [Fact]
    public void Confirm_Throws_WhenOrderWasNotSent()
    {
        var order = NewOrder();
        AddHotelLine(order);

        Assert.Throws<DomainException>(() => order.Confirm("ABC123"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Confirm_Throws_WithoutConfirmationCode(string code)
    {
        var order = NewOrder();
        AddHotelLine(order);
        order.Send();

        Assert.Throws<DomainException>(() => order.Confirm(code));
    }

    [Fact]
    public void Confirm_StoresTheSupplierCode()
    {
        var order = NewOrder();
        AddHotelLine(order);
        order.Send();

        order.Confirm("  RES-889  ");

        Assert.Equal(PurchaseOrder.StatusConfirmed, order.Status);
        Assert.Equal("RES-889", order.ConfirmationCode);
        Assert.NotNull(order.ConfirmedAt);
    }

    [Fact]
    public void Cancel_DetachesCostsSoTheyCanBeOrderedAgain()
    {
        var order = NewOrder();
        var line = AddHotelLine(order, Guid.NewGuid());

        order.Cancel("  El cliente cambió de hotel  ");

        Assert.Equal(PurchaseOrder.StatusCancelled, order.Status);
        Assert.Equal("El cliente cambió de hotel", order.CancellationReason);
        Assert.NotNull(order.CancelledAt);
        Assert.Null(line.BookingItineraryCostId);
        Assert.False(order.IsLive);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cancel_FromSentOrConfirmed_AlsoDetachesTheCosts(bool confirmFirst)
    {
        var order = NewOrder();
        var line = AddHotelLine(order, Guid.NewGuid());
        order.Send();
        if (confirmFirst)
            order.Confirm("RES-1");

        order.Cancel("El proveedor no tiene cupo");

        Assert.Equal(PurchaseOrder.StatusCancelled, order.Status);
        Assert.Single(order.Lines);
        Assert.Null(line.BookingItineraryCostId);
    }

    [Fact]
    public void Confirm_AcceptsACodeAtTheMaxLength_AndRejectsOneMore()
    {
        var order = NewOrder();
        AddHotelLine(order);
        order.Send();

        Assert.Throws<DomainException>(() =>
            order.Confirm(new string('A', PurchaseOrder.ConfirmationCodeMaxLength + 1))
        );
        order.Confirm(new string('A', PurchaseOrder.ConfirmationCodeMaxLength));

        Assert.Equal(PurchaseOrder.ConfirmationCodeMaxLength, order.ConfirmationCode!.Length);
    }

    [Fact]
    public void Send_Throws_WhenAlreadySent()
    {
        var order = NewOrder();
        AddHotelLine(order);
        order.Send();

        Assert.Throws<DomainException>(() => order.Send());
    }

    [Fact]
    public void Cancel_Throws_WithoutReason()
    {
        var order = NewOrder();

        Assert.Throws<DomainException>(() => order.Cancel("  "));
    }

    [Fact]
    public void Cancel_Throws_WhenAlreadyCancelled()
    {
        var order = NewOrder();
        order.Cancel("Duplicada");

        Assert.Throws<DomainException>(() => order.Cancel("Otra vez"));
    }

    [Fact]
    public void UpdateDetails_IsAllowedOnConfirmedOrders()
    {
        var order = NewOrder();
        AddHotelLine(order);
        order.Send();
        order.Confirm("RES-1");

        order.UpdateDetails("  Llegada tarde  ", new DateOnly(2026, 11, 30));

        Assert.Equal("Llegada tarde", order.Notes);
        Assert.Equal(new DateOnly(2026, 11, 30), order.PaymentDueDate);
    }

    [Fact]
    public void UpdateDetails_Throws_OnCancelledOrders()
    {
        var order = NewOrder();
        order.Cancel("Duplicada");

        Assert.Throws<DomainException>(() => order.UpdateDetails("x", null));
    }

    [Fact]
    public void UpdateDetails_Throws_WhenNotesAreTooLong()
    {
        var order = NewOrder();

        Assert.Throws<DomainException>(() =>
            order.UpdateDetails(new string('x', PurchaseOrder.NotesMaxLength + 1), null)
        );
    }

    [Theory]
    [InlineData(0, "UNPAID")]
    [InlineData(40, "PARTIAL")]
    [InlineData(100, "PAID")]
    public void PaymentStatusFor_ComparesPaidAgainstTotal(decimal paid, string expected)
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);

        Assert.Equal(expected, order.PaymentStatusFor(paid));
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(40, 60)]
    [InlineData(100, 0)]
    public void BalanceFor_ALiveOrder_IsTotalMinusPaid(decimal paid, decimal expected)
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        order.Send();

        Assert.Equal(expected, order.BalanceFor(paid));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(40)]
    [InlineData(100)]
    public void BalanceFor_ACancelledOrder_IsZero_WhateverWasPaid(decimal paid)
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        order.Send();
        order.Cancel("El hotel cerró");

        Assert.Equal(0m, order.BalanceFor(paid));
        Assert.Equal(100m, order.TotalAmount);
    }

    [Fact]
    public void RequiresSupplierRefund_OnlyWhenCancelledWithPayments()
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        order.Send();

        Assert.False(order.RequiresSupplierRefund(50m));

        order.Cancel("Se cayó la reserva");

        Assert.True(order.RequiresSupplierRefund(50m));
        Assert.False(order.RequiresSupplierRefund(0m));
    }

    [Fact]
    public void EnsureCanReceivePayment_Throws_OnDraftOrders()
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);

        Assert.Throws<DomainException>(() => order.EnsureCanReceivePayment(0m, 10m));
    }

    [Fact]
    public void EnsureCanReceivePayment_Throws_WhenPaymentExceedsBalance()
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        order.Send();

        Assert.Throws<DomainException>(() => order.EnsureCanReceivePayment(60m, 50m));
    }

    [Fact]
    public void EnsureCanReceivePayment_AllowsPayingTheExactBalance()
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        order.Send();

        order.EnsureCanReceivePayment(60m, 40m);
    }

    [Fact]
    public void EnsureCanReceivePayment_Throws_WhenAlreadyPaidIsNegative()
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        order.Send();

        Assert.Throws<ArgumentOutOfRangeException>(() => order.EnsureCanReceivePayment(-50m, 120m));
    }

    [Fact]
    public void EnsureCanReceivePayment_Throws_WhenAmountHasMoreThanTwoDecimals()
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        order.Send();

        var ex = Assert.Throws<DomainException>(() => order.EnsureCanReceivePayment(0m, 10.005m));
        Assert.Equal("El monto admite como máximo 2 decimales.", ex.Message);
    }

    [Fact]
    public void EnsureCanReceivePayment_OverTheBalance_NamesWhatIsLeftToPay()
    {
        var order = NewOrder();
        AddHotelLine(order, quantity: 1m, unitPrice: 100m);
        order.Send();
        order.Confirm("RES-1");

        var ex = Assert.Throws<DomainException>(() => order.EnsureCanReceivePayment(60m, 50m));
        Assert.Equal("El pago supera el saldo de la orden (40.00).", ex.Message);
    }

    [Theory]
    [InlineData("DRAFT", 30, 70)]
    [InlineData("SENT", 30, 70)]
    [InlineData("CONFIRMED", 100, 0)]
    [InlineData("CANCELLED", 30, 0)]
    public void BalanceOf_IsTotalMinusPaid_AndZeroOnceCancelled(
        string status,
        decimal paid,
        decimal expected
    ) => Assert.Equal(expected, PurchaseOrder.BalanceOf(status, 100m, paid));

    [Theory]
    [InlineData(0, "UNPAID")]
    [InlineData(40, "PARTIAL")]
    [InlineData(100, "PAID")]
    public void PaymentStatusOf_ComparesPaidAgainstTotal(decimal paid, string expected) =>
        Assert.Equal(expected, PurchaseOrder.PaymentStatusOf(100m, paid));

    [Theory]
    [InlineData("CANCELLED", 20, true)]
    [InlineData("CANCELLED", 0, false)]
    [InlineData("SENT", 20, false)]
    public void RequiresSupplierRefundOf_OnlyWhenCancelledWithPayments(
        string status,
        decimal paid,
        bool expected
    ) => Assert.Equal(expected, PurchaseOrder.RequiresSupplierRefundOf(status, paid));

    [Fact]
    public void AllowedStatuses_AreTheFourLifecycleStates() =>
        Assert.Equal(
            new[] { "DRAFT", "SENT", "CONFIRMED", "CANCELLED" },
            PurchaseOrder.AllowedStatuses
        );
}
