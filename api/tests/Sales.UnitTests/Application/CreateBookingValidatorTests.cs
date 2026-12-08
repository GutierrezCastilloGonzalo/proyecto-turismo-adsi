using FluentValidation.TestHelper;
using Sales.Application.Bookings.Commands;
using Xunit;

namespace Sales.UnitTests.Application;

public sealed class CreateBookingValidatorTests
{
    private readonly CreateBookingValidator _validator = new();

    [Fact]
    public void Validator_WhenSellerIdIsEmptyGuid_ShouldHaveValidationError()
    {
        var command = new CreateBookingCommand(
            CustomerId: Guid.NewGuid(),
            NewCustomer: null,
            SellerId: Guid.Empty,
            LanguageId: Guid.NewGuid(),
            CurrencyId: Guid.NewGuid(),
            PaxCount: 2,
            Name: "Test",
            TravelDate: null
        );

        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.SellerId);
    }

    [Fact]
    public void Validator_WhenSellerIdIsValidGuidOrNull_ShouldPassSellerValidation()
    {
        var validSeller = new CreateBookingCommand(
            CustomerId: Guid.NewGuid(),
            NewCustomer: null,
            SellerId: Guid.NewGuid(),
            LanguageId: Guid.NewGuid(),
            CurrencyId: Guid.NewGuid(),
            PaxCount: 2,
            Name: "Test",
            TravelDate: null
        );
        var nullSeller = validSeller with { SellerId = null };

        var resultValid = _validator.TestValidate(validSeller);
        var resultNull = _validator.TestValidate(nullSeller);

        resultValid.ShouldNotHaveValidationErrorFor(x => x.SellerId);
        resultNull.ShouldNotHaveValidationErrorFor(x => x.SellerId);
    }
}
