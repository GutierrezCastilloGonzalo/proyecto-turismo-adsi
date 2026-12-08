using FluentValidation.TestHelper;
using Purchases.Application.Payables.Queries;

namespace Purchases.UnitTests.Application;

public sealed class SearchPayablesQueryValidatorTests
{
    private readonly SearchPayablesQueryValidator _validator = new();

    [Fact]
    public void Defaults_Pass() =>
        _validator.TestValidate(new SearchPayablesQuery()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void PageZero_Fails() =>
        _validator
            .TestValidate(new SearchPayablesQuery { Page = 0 })
            .ShouldHaveValidationErrorFor(x => x.Page);

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void PageSizeOutOfRange_Fails(int pageSize) =>
        _validator
            .TestValidate(new SearchPayablesQuery { PageSize = pageSize })
            .ShouldHaveValidationErrorFor(x => x.PageSize);
}
