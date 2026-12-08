using FluentValidation.TestHelper;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Domain.Entities;

namespace Purchases.UnitTests.Application;

public sealed class PurchaseOrderEditValidatorTests
{
    private readonly UpdatePurchaseOrderValidator _details = new();
    private readonly UpdatePurchaseOrderLineValidator _line = new();
    private readonly RemovePurchaseOrderLineValidator _remove = new();

    private static UpdatePurchaseOrderLineCommand Line(decimal quantity, decimal unitPrice) =>
        new(Guid.NewGuid(), Guid.NewGuid(), quantity, unitPrice);

    [Fact]
    public void Details_WithNullNotesAndDate_IsValid() =>
        _details
            .TestValidate(new UpdatePurchaseOrderCommand(Guid.NewGuid(), null, null))
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Details_EmptyOrderId_Fails() =>
        _details
            .TestValidate(new UpdatePurchaseOrderCommand(Guid.Empty, "x", null))
            .ShouldHaveValidationErrorFor(x => x.PurchaseOrderId);

    [Fact]
    public void Details_NotesAtTheLimit_WithSurroundingSpaces_Pass() =>
        _details
            .TestValidate(
                new UpdatePurchaseOrderCommand(
                    Guid.NewGuid(),
                    "  " + new string('a', PurchaseOrder.NotesMaxLength) + "  ",
                    null
                )
            )
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Details_NotesAtTheLimit_Pass_OneMore_Fails()
    {
        _details
            .TestValidate(
                new UpdatePurchaseOrderCommand(
                    Guid.NewGuid(),
                    new string('a', PurchaseOrder.NotesMaxLength),
                    null
                )
            )
            .ShouldNotHaveAnyValidationErrors();
        _details
            .TestValidate(
                new UpdatePurchaseOrderCommand(
                    Guid.NewGuid(),
                    new string('a', PurchaseOrder.NotesMaxLength + 1),
                    null
                )
            )
            .ShouldHaveValidationErrorFor(x => x.Notes);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2.5, 99.99)]
    [InlineData(0.01, 1234567.89)]
    public void Line_ValidAmounts_Pass(decimal quantity, decimal unitPrice) =>
        _line.TestValidate(Line(quantity, unitPrice)).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Line_NonPositiveQuantity_Fails(decimal quantity) =>
        _line.TestValidate(Line(quantity, 10m)).ShouldHaveValidationErrorFor(x => x.Quantity);

    [Fact]
    public void Line_NegativePrice_Fails() =>
        _line.TestValidate(Line(1m, -0.01m)).ShouldHaveValidationErrorFor(x => x.UnitPrice);

    [Fact]
    public void Line_ThreeDecimals_Fail()
    {
        _line.TestValidate(Line(1.005m, 10m)).ShouldHaveValidationErrorFor(x => x.Quantity);
        _line.TestValidate(Line(1m, 10.001m)).ShouldHaveValidationErrorFor(x => x.UnitPrice);
    }

    [Fact]
    public void Line_TrailingZeros_DoNotCountAsDecimals() =>
        _line.TestValidate(Line(2.500m, 10.000m)).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Line_PriceAboveNumeric12_2_Fails() =>
        _line
            .TestValidate(Line(1m, 10_000_000_000m))
            .ShouldHaveValidationErrorFor(x => x.UnitPrice);

    [Fact]
    public void Line_TotalAboveNumeric12_2_Fails()
    {
        var result = _line.TestValidate(Line(1_000_000m, 1_000_000m));

        result.ShouldNotHaveValidationErrorFor(x => x.Quantity);
        result.ShouldNotHaveValidationErrorFor(x => x.UnitPrice);
        result.ShouldHaveValidationErrorFor("LineTotal");
    }

    [Fact]
    public void Line_HugeFactors_DoNotOverflowTheValidator()
    {
        var result = _line.TestValidate(Line(decimal.MaxValue, decimal.MaxValue));

        result.ShouldHaveValidationErrorFor("LineTotal");
    }

    [Fact]
    public void Line_EmptyIds_Fail()
    {
        var result = _line.TestValidate(
            new UpdatePurchaseOrderLineCommand(Guid.Empty, Guid.Empty, 1m, 1m)
        );

        result.ShouldHaveValidationErrorFor(x => x.PurchaseOrderId);
        result.ShouldHaveValidationErrorFor(x => x.LineId);
    }

    [Fact]
    public void Remove_EmptyIds_Fail()
    {
        var result = _remove.TestValidate(
            new RemovePurchaseOrderLineCommand(Guid.Empty, Guid.Empty)
        );

        result.ShouldHaveValidationErrorFor(x => x.PurchaseOrderId);
        result.ShouldHaveValidationErrorFor(x => x.LineId);
    }
}
