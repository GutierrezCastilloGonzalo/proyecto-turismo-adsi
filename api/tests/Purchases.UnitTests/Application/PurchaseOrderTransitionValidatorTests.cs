using FluentValidation.TestHelper;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Domain.Entities;

namespace Purchases.UnitTests.Application;

public sealed class PurchaseOrderTransitionValidatorTests
{
    private readonly SendPurchaseOrderValidator _send = new();
    private readonly ConfirmPurchaseOrderValidator _confirm = new();
    private readonly CancelPurchaseOrderValidator _cancel = new();

    [Fact]
    public void Send_EmptyOrderId_Fails() =>
        _send
            .TestValidate(new SendPurchaseOrderCommand(Guid.Empty))
            .ShouldHaveValidationErrorFor(x => x.PurchaseOrderId);

    [Fact]
    public void Send_WithOrderId_IsValid() =>
        _send
            .TestValidate(new SendPurchaseOrderCommand(Guid.NewGuid()))
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Confirm_WithoutCode_Fails(string? code) =>
        _confirm
            .TestValidate(new ConfirmPurchaseOrderCommand(Guid.NewGuid(), code!))
            .ShouldHaveValidationErrorFor(x => x.ConfirmationCode);

    [Fact]
    public void Confirm_CodeAtTheLimit_Passes_EvenWithSurroundingSpaces() =>
        _confirm
            .TestValidate(
                new ConfirmPurchaseOrderCommand(
                    Guid.NewGuid(),
                    "  " + new string('A', PurchaseOrder.ConfirmationCodeMaxLength) + "  "
                )
            )
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Confirm_CodeOneOverTheLimit_Fails() =>
        _confirm
            .TestValidate(
                new ConfirmPurchaseOrderCommand(
                    Guid.NewGuid(),
                    new string('A', PurchaseOrder.ConfirmationCodeMaxLength + 1)
                )
            )
            .ShouldHaveValidationErrorFor(x => x.ConfirmationCode);

    [Fact]
    public void Confirm_EmptyOrderId_Fails() =>
        _confirm
            .TestValidate(new ConfirmPurchaseOrderCommand(Guid.Empty, "RES-1"))
            .ShouldHaveValidationErrorFor(x => x.PurchaseOrderId);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cancel_WithoutReason_Fails(string? reason) =>
        _cancel
            .TestValidate(new CancelPurchaseOrderCommand(Guid.NewGuid(), reason!))
            .ShouldHaveValidationErrorFor(x => x.Reason);

    [Fact]
    public void Cancel_ReasonAtTheLimit_Passes_OneMore_Fails()
    {
        _cancel
            .TestValidate(
                new CancelPurchaseOrderCommand(
                    Guid.NewGuid(),
                    new string('x', PurchaseOrder.CancellationReasonMaxLength)
                )
            )
            .ShouldNotHaveAnyValidationErrors();
        _cancel
            .TestValidate(
                new CancelPurchaseOrderCommand(
                    Guid.NewGuid(),
                    new string('x', PurchaseOrder.CancellationReasonMaxLength + 1)
                )
            )
            .ShouldHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void Cancel_EmptyOrderId_Fails() =>
        _cancel
            .TestValidate(new CancelPurchaseOrderCommand(Guid.Empty, "Duplicada"))
            .ShouldHaveValidationErrorFor(x => x.PurchaseOrderId);
}
