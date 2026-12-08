using Catalog.Domain;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Application.ItineraryCosts.Dtos;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.ItineraryCosts.Commands;

public sealed record CreateItineraryCostCommand(
    Guid ItineraryId,
    Guid ServiceId,
    Guid? SupplierId,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    Guid? CurrencyId
) : IRequest<ItineraryCostResponse>;

public sealed class CreateItineraryCostCommandValidator
    : AbstractValidator<CreateItineraryCostCommand>
{
    public CreateItineraryCostCommandValidator()
    {
        RuleFor(x => x.ItineraryId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.BillingUnit).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("La cantidad debe ser mayor a 0.")
            .When(x => x.BillingUnit != ItineraryCost.BillingUnits.Free);

        RuleFor(x => x.UnitPrice)
            .Null()
            .WithMessage("Un costo gratuito no debe tener precio.")
            .When(x => x.BillingUnit == ItineraryCost.BillingUnits.Free);
        RuleFor(x => x.CurrencyId)
            .Null()
            .WithMessage("Un costo gratuito no debe tener moneda.")
            .When(x => x.BillingUnit == ItineraryCost.BillingUnits.Free);

        RuleFor(x => x.UnitPrice)
            .NotNull()
            .GreaterThanOrEqualTo(0)
            .WithMessage("El precio unitario es obligatorio y no puede ser negativo.")
            .When(x => x.BillingUnit != ItineraryCost.BillingUnits.Free);
        RuleFor(x => x.CurrencyId)
            .NotNull()
            .NotEqual(Guid.Empty)
            .WithMessage("La moneda es obligatoria.")
            .When(x => x.BillingUnit != ItineraryCost.BillingUnits.Free);
    }
}

public sealed class CreateItineraryCostCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateItineraryCostCommand> validator,
    IItineraryCostRepository itineraryCosts,
    IItineraryRepository itineraries,
    IServiceRepository services,
    ISupplierRepository suppliers,
    ICurrencyRepository currencies,
    ISender sender
) : CommandHandler<CreateItineraryCostCommand, ItineraryCostResponse>(uow, validator)
{
    protected override async Task<ItineraryCostResponse> Execute(
        CreateItineraryCostCommand request,
        CancellationToken ct
    )
    {
        var itinerary = await itineraries.FindByIdAsync(request.ItineraryId, ct);
        if (itinerary is null)
            throw new NotFoundException(
                $"Itinerario con Id '{request.ItineraryId}' no encontrado."
            );

        var service = await services.FindByIdAsync(request.ServiceId, ct);
        if (service is null)
            throw new NotFoundException($"Servicio con Id '{request.ServiceId}' no encontrado.");
        if (!BillingRules.IsUnitAllowed(service.ServiceType, request.BillingUnit))
            throw new ConflictException(
                $"Un servicio {service.ServiceType} no se puede costear por {request.BillingUnit}."
            );

        Supplier? supplier = null;
        if (request.SupplierId is { } supplierId)
        {
            supplier = await suppliers.FindByIdAsync(supplierId, ct);
            if (supplier is null)
                throw new NotFoundException($"Proveedor con Id '{supplierId}' no encontrado.");
        }

        Currency? currency = null;
        if (request.CurrencyId is { } currencyId)
        {
            currency = await currencies.FindByIdAsync(currencyId, ct);
            if (currency is null)
                throw new NotFoundException($"Moneda con Id '{currencyId}' no encontrada.");
        }

        var entity = new ItineraryCost(
            request.ItineraryId,
            request.ServiceId,
            request.SupplierId,
            request.BillingUnit,
            request.Quantity,
            request.UnitPrice,
            currency?.Id
        );
        itineraryCosts.Add(entity);

        var names = await SupplierServiceTranslationComposer.LoadServiceNamesAsync(
            sender,
            [entity.ServiceId],
            ct
        );
        names.TryGetValue(entity.ServiceId, out var serviceName);

        return new ItineraryCostResponse(
            entity.Id,
            entity.ItineraryId,
            entity.ServiceId,
            serviceName,
            entity.SupplierId,
            supplier?.Person?.DisplayName,
            entity.BillingUnit,
            entity.Quantity,
            entity.UnitPrice,
            entity.LineTotal,
            null,
            null,
            currency?.Id,
            currency?.Code,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );
    }
}
