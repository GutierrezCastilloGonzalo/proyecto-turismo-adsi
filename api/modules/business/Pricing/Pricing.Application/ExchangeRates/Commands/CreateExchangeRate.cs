using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Pricing.Application.ExchangeRates.Dtos;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.ExchangeRates.Commands;

public sealed record CreateExchangeRateCommand(
    DateOnly RateDate,
    Guid BaseCurrencyId,
    Guid TargetCurrencyId,
    decimal BuyRate,
    decimal SellRate
) : IRequest<ExchangeRateResponse>;

public sealed class CreateExchangeRateCommandValidator
    : AbstractValidator<CreateExchangeRateCommand>
{
    public CreateExchangeRateCommandValidator()
    {
        RuleFor(x => x.RateDate)
            .NotEmpty()
            .WithMessage("La fecha del tipo de cambio es requerida.");
        RuleFor(x => x.BaseCurrencyId).NotEmpty().WithMessage("La moneda base es obligatoria.");
        RuleFor(x => x.TargetCurrencyId)
            .NotEmpty()
            .WithMessage("La moneda destino es obligatoria.");
        RuleFor(x => x)
            .Must(x => x.BaseCurrencyId != x.TargetCurrencyId)
            .WithMessage("La moneda base y la moneda destino no pueden ser iguales.");
        RuleFor(x => x.BuyRate)
            .GreaterThan(0)
            .WithMessage("El tipo de cambio de compra debe ser mayor a 0.");
        RuleFor(x => x.SellRate)
            .GreaterThan(0)
            .WithMessage("El tipo de cambio de venta debe ser mayor a 0.");
    }
}

public sealed class CreateExchangeRateCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateExchangeRateCommand> validator,
    IExchangeRateRepository repository,
    ICurrencyRepository currencyRepository
) : CommandHandler<CreateExchangeRateCommand, ExchangeRateResponse>(uow, validator)
{
    protected override async Task<ExchangeRateResponse> Execute(
        CreateExchangeRateCommand request,
        CancellationToken ct
    )
    {
        var baseCurrency =
            await currencyRepository.FindByIdAsync(request.BaseCurrencyId, ct)
            ?? throw new NotFoundException(
                $"La moneda base con ID '{request.BaseCurrencyId}' no existe."
            );

        var targetCurrency =
            await currencyRepository.FindByIdAsync(request.TargetCurrencyId, ct)
            ?? throw new NotFoundException(
                $"La moneda destino con ID '{request.TargetCurrencyId}' no existe."
            );

        if (
            await repository.ExistsAsync(
                request.RateDate,
                request.BaseCurrencyId,
                request.TargetCurrencyId,
                null,
                ct
            )
        )
        {
            throw new ConflictException(
                $"Ya existe un tipo de cambio registrado para {baseCurrency.Code}/{targetCurrency.Code} en la fecha {request.RateDate:yyyy-MM-dd}."
            );
        }

        // Un par, una dirección: el inverso se deriva solo (1/BuyRate), así que registrar
        // ambas direcciones crearía dos fuentes que se contradicen.
        if (
            await repository.ExistsAsync(
                request.RateDate,
                request.TargetCurrencyId,
                request.BaseCurrencyId,
                null,
                ct
            )
        )
        {
            throw new ConflictException(
                $"Ya existe el par inverso {targetCurrency.Code}/{baseCurrency.Code} en la fecha {request.RateDate:yyyy-MM-dd}: usa ese registro en vez de duplicar."
            );
        }

        var entity = new ExchangeRate(
            request.RateDate,
            request.BaseCurrencyId,
            request.TargetCurrencyId,
            request.BuyRate,
            request.SellRate
        );

        repository.Add(entity);
        return new ExchangeRateResponse(
            entity.Id,
            entity.RateDate,
            entity.BaseCurrencyId,
            baseCurrency.Code,
            baseCurrency.OfficialName,
            baseCurrency.Symbol,
            entity.TargetCurrencyId,
            targetCurrency.Code,
            targetCurrency.OfficialName,
            targetCurrency.Symbol,
            entity.BuyRate,
            entity.SellRate,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );
    }
}
