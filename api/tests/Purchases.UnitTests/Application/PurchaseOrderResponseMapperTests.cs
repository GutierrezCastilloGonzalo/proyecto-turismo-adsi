using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Entities;
using Purchases.Domain.Enums;
using Storage.Domain.ValueObjects;

namespace Purchases.UnitTests.Application;

public sealed class PurchaseOrderResponseMapperTests
{
    private static PurchaseOrder OrderOf100()
    {
        var order = new PurchaseOrder(
            "OC-2026-0007",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid()
        );
        order.AddLine(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Hotel Cusco",
            2,
            new DateOnly(2026, 12, 2),
            "PER_ROOM_NIGHT",
            2m,
            30m
        );
        order.AddLine(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Entrada Machu Picchu",
            1,
            new DateOnly(2026, 12, 1),
            "PER_PERSON",
            1m,
            40m
        );
        return order;
    }

    [Fact]
    public void ToResponse_CopiesTheOrderAndSortsLinesByDay()
    {
        var order = OrderOf100();

        var response = order.ToResponse("Hoteles SAC", "USD", 0m, bookingIsCancelled: false);

        Assert.Equal(order.Id, response.Id);
        Assert.Equal("OC-2026-0007", response.Code);
        Assert.Equal("Hoteles SAC", response.SupplierName);
        Assert.Equal("USD", response.CurrencyCode);
        Assert.Equal(PurchaseOrder.StatusDraft, response.Status);
        Assert.Equal(100m, response.TotalAmount);
        Assert.Equal(2, response.Lines.Count);
        Assert.Equal("Entrada Machu Picchu", response.Lines[0].ServiceName);
        Assert.Equal(1, response.Lines[0].DayNumber);
        Assert.Equal(60m, response.Lines[1].LineTotal);
    }

    [Fact]
    public void ToResponse_Unpaid_HasFullBalance()
    {
        var response = OrderOf100().ToResponse(null, null, 0m, false);

        Assert.Equal(0m, response.PaidAmount);
        Assert.Equal(100m, response.Balance);
        Assert.Equal(PurchaseOrder.PaymentUnpaid, response.PaymentStatus);
        Assert.False(response.RequiresSupplierRefund);
    }

    [Fact]
    public void ToResponse_PartiallyPaid()
    {
        var response = OrderOf100().ToResponse(null, null, 40m, false);

        Assert.Equal(40m, response.PaidAmount);
        Assert.Equal(60m, response.Balance);
        Assert.Equal(PurchaseOrder.PaymentPartial, response.PaymentStatus);
    }

    [Fact]
    public void ToResponse_FullyPaid()
    {
        var response = OrderOf100().ToResponse(null, null, 100m, false);

        Assert.Equal(0m, response.Balance);
        Assert.Equal(PurchaseOrder.PaymentPaid, response.PaymentStatus);
    }

    [Fact]
    public void ToResponse_CancelledWithMoneyPaid_RequiresRefund()
    {
        var order = OrderOf100();
        order.Send();
        order.Cancel("El hotel cerró");

        var response = order.ToResponse(null, null, 40m, false);

        Assert.True(response.RequiresSupplierRefund);
        Assert.Equal(40m, response.PaidAmount);
        Assert.Equal(0m, response.Balance);
        Assert.Equal(PurchaseOrder.PaymentPartial, response.PaymentStatus);
        Assert.Equal(100m, response.TotalAmount);
        Assert.All(response.Lines, l => Assert.Null(l.BookingItineraryCostId));
    }

    [Fact]
    public void ToResponse_CancelledUnpaid_HasZeroBalance_AndNoRefund()
    {
        var order = OrderOf100();
        order.Cancel("Duplicada");

        var response = order.ToResponse(null, null, 0m, false);

        Assert.Equal(0m, response.Balance);
        Assert.Equal(PurchaseOrder.PaymentUnpaid, response.PaymentStatus);
        Assert.False(response.RequiresSupplierRefund);
    }

    [Fact]
    public void ToResponse_BookingCancelled_FlagsOnlyLiveOrders()
    {
        var live = OrderOf100();
        var cancelled = OrderOf100();
        cancelled.Cancel("Reserva cancelada");

        Assert.True(live.ToResponse(null, null, 0m, bookingIsCancelled: true).BookingCancelled);
        Assert.False(
            cancelled.ToResponse(null, null, 0m, bookingIsCancelled: true).BookingCancelled
        );
        Assert.False(live.ToResponse(null, null, 0m, bookingIsCancelled: false).BookingCancelled);
    }

    [Fact]
    public void ToResponse_WithoutPayments_HasAnEmptyPaymentList() =>
        Assert.Empty(OrderOf100().ToResponse(null, null, 0m, false).Payments);

    [Fact]
    public void ToResponse_ListsThePayments_NewestFirst_VoidedIncluded()
    {
        var order = OrderOf100();
        var older = SupplierPayment.Register(
            order.Id,
            30m,
            new DateTimeOffset(2026, 11, 1, 9, 0, 0, TimeSpan.Zero),
            SupplierPaymentMethod.Cash
        );
        var newer = SupplierPayment.Register(
            order.Id,
            20m,
            new DateTimeOffset(2026, 11, 5, 9, 0, 0, TimeSpan.Zero),
            SupplierPaymentMethod.Transfer,
            "OP-9"
        );
        newer.AttachReceipt(new StoredFile("https://cdn.test/voucher.pdf", "voucher.pdf"));
        older.Void("Duplicado");

        var response = order.ToResponse(null, null, 20m, false, payments: [older, newer]);

        Assert.Equal(new[] { newer.Id, older.Id }, response.Payments.Select(p => p.Id));
        var active = response.Payments[0];
        Assert.Equal(order.Id, active.PurchaseOrderId);
        Assert.Equal(20m, active.Amount);
        Assert.Equal(new DateTimeOffset(2026, 11, 5, 9, 0, 0, TimeSpan.Zero), active.PaymentDate);
        Assert.Equal(SupplierPaymentMethod.Transfer, active.Method);
        Assert.Equal("OP-9", active.Reference);
        Assert.Equal("https://cdn.test/voucher.pdf", active.ReceiptUrl);
        Assert.True(active.IsActive);
        Assert.Null(active.VoidReason);
        var voided = response.Payments[1];
        Assert.False(voided.IsActive);
        Assert.Equal("Duplicado", voided.VoidReason);
        Assert.Null(voided.ReceiptUrl);
    }
}
