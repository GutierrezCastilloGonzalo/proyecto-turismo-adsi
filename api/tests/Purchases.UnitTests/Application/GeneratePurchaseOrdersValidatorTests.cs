using FluentValidation.TestHelper;
using Purchases.Application.PurchaseOrders.Commands;

namespace Purchases.UnitTests.Application;

public sealed class GeneratePurchaseOrdersValidatorTests
{
    private readonly GeneratePurchaseOrdersValidator _validator = new();

    [Fact]
    public void WithoutCostIds_IsValid() =>
        _validator
            .TestValidate(new GeneratePurchaseOrdersCommand(Guid.NewGuid()))
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void WithSomeCostIds_IsValid() =>
        _validator
            .TestValidate(
                new GeneratePurchaseOrdersCommand(Guid.NewGuid(), [Guid.NewGuid(), Guid.NewGuid()])
            )
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void EmptyBookingId_Fails() =>
        _validator
            .TestValidate(new GeneratePurchaseOrdersCommand(Guid.Empty))
            .ShouldHaveValidationErrorFor(x => x.BookingId);

    [Fact]
    public void EmptyCostIdsList_Fails() =>
        _validator
            .TestValidate(new GeneratePurchaseOrdersCommand(Guid.NewGuid(), []))
            .ShouldHaveValidationErrorFor(x => x.CostIds);

    [Fact]
    public void RepeatedCostIds_Fail()
    {
        var id = Guid.NewGuid();

        _validator
            .TestValidate(new GeneratePurchaseOrdersCommand(Guid.NewGuid(), [id, id]))
            .ShouldHaveValidationErrorFor(x => x.CostIds);
    }

    [Fact]
    public void AnEmptyCostId_Fails()
    {
        var result = _validator.TestValidate(
            new GeneratePurchaseOrdersCommand(Guid.NewGuid(), [Guid.NewGuid(), Guid.Empty])
        );

        Assert.Contains(result.Errors, e => e.PropertyName == "CostIds[1]");
    }

    [Fact]
    public void TooManyCostIds_Fail() =>
        _validator
            .TestValidate(
                new GeneratePurchaseOrdersCommand(
                    Guid.NewGuid(),
                    [
                        .. Enumerable
                            .Range(0, GeneratePurchaseOrdersValidator.MaxCostIds + 1)
                            .Select(_ => Guid.NewGuid()),
                    ]
                )
            )
            .ShouldHaveValidationErrorFor(x => x.CostIds);
}
