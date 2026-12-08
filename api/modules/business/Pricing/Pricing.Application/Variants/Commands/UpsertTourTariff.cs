using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

/// <summary>
/// Alta o edición del tarifario del tour. Es upsert porque la relación es 1:1 con el tour: no
/// tiene sentido pedirle al admin que sepa si ya existe la cabecera antes de fijar un precio.
/// </summary>
public sealed record UpsertTourTariffCommand(
    Guid TourId,
    decimal BasePrice,
    Guid CurrencyId,
    string BasePriceSource = "Manual",
    decimal? CalculatedBasePrice = null
) : IRequest<TourTariffResponse>;

public sealed class UpsertTourTariffCommandValidator : AbstractValidator<UpsertTourTariffCommand>
{
    public UpsertTourTariffCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.BasePrice)
            .GreaterThanOrEqualTo(0)
            .WithMessage("El precio base no puede ser negativo.");
        RuleFor(x => x.CurrencyId).NotEmpty().WithMessage("La moneda es obligatoria.");
        RuleFor(x => x.BasePriceSource)
            .Must(x =>
                x is TourTariff.BasePriceSources.Manual or TourTariff.BasePriceSources.Calculated
            )
            .WithMessage("El origen del precio base debe ser Manual o Calculated.");
    }
}

public sealed class UpsertTourTariffCommandHandler(
    IUnitOfWork uow,
    IValidator<UpsertTourTariffCommand> validator,
    ITourTariffRepository tariffs,
    ITourRepository tours,
    ICurrencyRepository currencies
) : CommandHandler<UpsertTourTariffCommand, TourTariffResponse>(uow, validator)
{
    protected override async Task<TourTariffResponse> Execute(
        UpsertTourTariffCommand request,
        CancellationToken ct
    )
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        var currency = await currencies.FindByIdAsync(request.CurrencyId, ct);
        if (currency is null)
            throw new NotFoundException($"Moneda con Id '{request.CurrencyId}' no encontrada.");

        var existing = await tariffs.GetByTourIdAsync(request.TourId, ct);
        if (existing is not null)
        {
            // Editar a mano no borra la referencia calculada: si el request no la manda, se
            // conserva la que ya tenía el tarifario.
            existing.Update(
                request.BasePrice,
                currency.Id,
                request.BasePriceSource,
                request.CalculatedBasePrice ?? existing.CalculatedBasePrice
            );
            return existing.ToResponse(currency.Code);
        }

        var entity = new TourTariff(
            request.TourId,
            request.BasePrice,
            currency.Id,
            request.BasePriceSource,
            request.CalculatedBasePrice
        );
        tariffs.Add(entity);
        return entity.ToResponse(currency.Code);
    }
}
