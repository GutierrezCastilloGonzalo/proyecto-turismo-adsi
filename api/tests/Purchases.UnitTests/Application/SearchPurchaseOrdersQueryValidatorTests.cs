using FluentValidation.TestHelper;
using Purchases.Application.PurchaseOrders.Queries;

namespace Purchases.UnitTests.Application;

public sealed class SearchPurchaseOrdersQueryValidatorTests
{
    private readonly SearchPurchaseOrdersQueryValidator _validator = new();

    [Fact]
    public void Defaults_Pass() =>
        _validator.TestValidate(new SearchPurchaseOrdersQuery()).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("DRAFT")]
    [InlineData("SENT")]
    [InlineData("CONFIRMED")]
    [InlineData("CANCELLED")]
    public void KnownStatus_Passes(string status) =>
        _validator
            .TestValidate(new SearchPurchaseOrdersQuery { Status = status })
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("PAID")]
    [InlineData("draft")]
    public void UnknownStatus_Fails(string status) =>
        _validator
            .TestValidate(new SearchPurchaseOrdersQuery { Status = status })
            .ShouldHaveValidationErrorFor(x => x.Status)
            .WithErrorMessage(
                "El estado no es válido. Valores permitidos: DRAFT, SENT, CONFIRMED, CANCELLED."
            );

    [Fact]
    public void PageZero_Fails() =>
        _validator
            .TestValidate(new SearchPurchaseOrdersQuery { Page = 0 })
            .ShouldHaveValidationErrorFor(x => x.Page);

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void PageSizeOutOfRange_Fails(int pageSize) =>
        _validator
            .TestValidate(new SearchPurchaseOrdersQuery { PageSize = pageSize })
            .ShouldHaveValidationErrorFor(x => x.PageSize);
}
