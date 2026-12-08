using Pricing.Application.ExchangeRates.Commands;
using Pricing.Application.ExchangeRates.Queries;

namespace Pricing.UnitTests.Application;

public sealed class ExchangeRateValidatorTests
{
    private readonly CreateExchangeRateCommandValidator _createValidator = new();
    private readonly UpdateExchangeRateCommandValidator _updateValidator = new();
    private readonly GetLatestExchangeRateQueryValidator _latestQueryValidator = new();

    private readonly Guid _usdId = Guid.NewGuid();
    private readonly Guid _penId = Guid.NewGuid();

    [Fact]
    public void CreateCommand_WithValidData_PassesValidation()
    {
        var command = new CreateExchangeRateCommand(
            new DateOnly(2026, 8, 22),
            _usdId,
            _penId,
            3.75m,
            3.78m
        );

        var result = _createValidator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateCommand_WithIdenticalCurrencies_FailsValidation()
    {
        var command = new CreateExchangeRateCommand(
            new DateOnly(2026, 8, 22),
            _usdId,
            _usdId,
            3.75m,
            3.78m
        );

        var result = _createValidator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateCommand_WithEmptyCurrencyId_FailsValidation()
    {
        var command = new CreateExchangeRateCommand(
            new DateOnly(2026, 8, 22),
            Guid.Empty,
            _penId,
            3.75m,
            3.78m
        );

        var result = _createValidator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0, 3.78)]
    [InlineData(3.75, 0)]
    [InlineData(-1, 3.78)]
    public void CreateCommand_WithInvalidRates_FailsValidation(decimal buy, decimal sell)
    {
        var command = new CreateExchangeRateCommand(
            new DateOnly(2026, 8, 22),
            _usdId,
            _penId,
            buy,
            sell
        );

        var result = _createValidator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void UpdateCommand_WithValidRates_PassesValidation()
    {
        var command = new UpdateExchangeRateCommand(Guid.NewGuid(), 3.75m, 3.78m);

        var result = _updateValidator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateCommand_WithEmptyId_FailsValidation()
    {
        var command = new UpdateExchangeRateCommand(Guid.Empty, 3.75m, 3.78m);

        var result = _updateValidator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void LatestQuery_WithValidCurrencies_PassesValidation()
    {
        var query = new GetLatestExchangeRateQuery("USD", "PEN");

        var result = _latestQueryValidator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void LatestQuery_WithValidCurrencyIds_PassesValidation()
    {
        var query = new GetLatestExchangeRateQuery(
            BaseCurrencyId: _usdId,
            TargetCurrencyId: _penId
        );

        var result = _latestQueryValidator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void LatestQuery_WithMissingCurrencies_FailsValidation()
    {
        var query = new GetLatestExchangeRateQuery();

        var result = _latestQueryValidator.Validate(query);

        Assert.False(result.IsValid);
    }
}
