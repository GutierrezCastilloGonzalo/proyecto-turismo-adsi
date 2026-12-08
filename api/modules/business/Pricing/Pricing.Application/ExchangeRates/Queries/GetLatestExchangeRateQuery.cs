using FluentValidation;
using MediatR;
using Pricing.Application.ExchangeRates.Dtos;
using Pricing.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Pricing.Application.ExchangeRates.Queries;

public sealed record GetLatestExchangeRateQuery(
    string? BaseCurrency = null,
    string? TargetCurrency = null,
    Guid? BaseCurrencyId = null,
    Guid? TargetCurrencyId = null,
    DateOnly? UpToDate = null
) : IRequest<ExchangeRateResponse>;

public sealed class GetLatestExchangeRateQueryValidator
    : AbstractValidator<GetLatestExchangeRateQuery>
{
    public GetLatestExchangeRateQueryValidator()
    {
        RuleFor(x => x)
            .Must(x => x.BaseCurrencyId.HasValue || !string.IsNullOrWhiteSpace(x.BaseCurrency))
            .WithMessage("Debe especificar la moneda base por ID o código.");

        RuleFor(x => x)
            .Must(x => x.TargetCurrencyId.HasValue || !string.IsNullOrWhiteSpace(x.TargetCurrency))
            .WithMessage("Debe especificar la moneda destino por ID o código.");

        RuleFor(x => x.BaseCurrency!)
            .Length(3)
            .When(x => !string.IsNullOrWhiteSpace(x.BaseCurrency))
            .WithMessage("La moneda base debe ser un código ISO 4217 de 3 letras.");

        RuleFor(x => x.TargetCurrency!)
            .Length(3)
            .When(x => !string.IsNullOrWhiteSpace(x.TargetCurrency))
            .WithMessage("La moneda objetivo debe ser un código ISO 4217 de 3 letras.");
    }
}

public sealed class GetLatestExchangeRateQueryHandler(
    IExchangeRateRepository repository,
    IValidator<GetLatestExchangeRateQuery> validator
) : IRequestHandler<GetLatestExchangeRateQuery, ExchangeRateResponse>
{
    public async Task<ExchangeRateResponse> Handle(
        GetLatestExchangeRateQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var entity = await repository.GetLatestAsync(
            request.BaseCurrencyId,
            request.TargetCurrencyId,
            request.BaseCurrency,
            request.TargetCurrency,
            request.UpToDate,
            ct
        );

        if (entity is null)
        {
            var pair =
                $"{request.BaseCurrency ?? request.BaseCurrencyId?.ToString()}/{request.TargetCurrency ?? request.TargetCurrencyId?.ToString()}";
            var dateInfo = request.UpToDate.HasValue
                ? $" a la fecha {request.UpToDate.Value:yyyy-MM-dd}"
                : string.Empty;

            throw new NotFoundException(
                $"No se encontró tipo de cambio activo para {pair}{dateInfo}."
            );
        }

        return entity.ToResponse();
    }
}
