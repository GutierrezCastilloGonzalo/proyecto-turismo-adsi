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

public sealed record UpdateItineraryCostCommand(
    Guid Id,
    Guid ServiceId,
    Guid? SupplierId,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    Guid? CurrencyId
) : IRequest<ItineraryCostResponse>;

public sealed class UpdateItineraryCostCommandValidator
    : AbstractValidator<UpdateItineraryCostCommand>
{
    public UpdateItineraryCostCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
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

public sealed class UpdateItineraryCostCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateItineraryCostCommand> validator,
    IItineraryCostRepository itineraryCosts,
    IServiceRepository services,
    ISupplierRepository suppliers,
    ICurrencyRepository currencies,
    ISender sender
) : CommandHandler<UpdateItineraryCostCommand, ItineraryCostResponse>(uow, validator)
{
    protected override async Task<ItineraryCostResponse> Execute(
        UpdateItineraryCostCommand request,
        CancellationToken ct
    )
    {
        var entity = await itineraryCosts.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException(
                $"Costo de itinerario con Id '{request.Id}' no encontrado."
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

        entity.Update(
            request.ServiceId,
            request.SupplierId,
            request.BillingUnit,
            request.Quantity,
            request.UnitPrice,
            currency?.Id
        );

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
