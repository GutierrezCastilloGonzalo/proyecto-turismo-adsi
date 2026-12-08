using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierServices.Commands;

public sealed record CreateSupplierServiceCommand(
    Guid SupplierId,
    Guid ServiceId,
    decimal NetCost,
    Guid CurrencyId
) : IRequest<SupplierServiceResponse>;

public sealed class CreateSupplierServiceCommandValidator
    : AbstractValidator<CreateSupplierServiceCommand>
{
    public CreateSupplierServiceCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.NetCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CurrencyId).NotEmpty();
    }
}

public sealed class CreateSupplierServiceCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateSupplierServiceCommand> validator,
    ISupplierServiceRepository supplierServices,
    ISupplierRepository suppliers,
    IServiceRepository services,
    ICurrencyRepository currencies,
    ISender sender
) : CommandHandler<CreateSupplierServiceCommand, SupplierServiceResponse>(uow, validator)
{
    protected override async Task<SupplierServiceResponse> Execute(
        CreateSupplierServiceCommand request,
        CancellationToken ct
    )
    {
        var supplier = await suppliers.FindByIdAsync(request.SupplierId, ct);
        if (supplier is null)
            throw new NotFoundException($"Proveedor con Id '{request.SupplierId}' no encontrado.");

        var service = await services.FindByIdAsync(request.ServiceId, ct);
        if (service is null)
            throw new NotFoundException($"Servicio con Id '{request.ServiceId}' no encontrado.");

        var currency = await currencies.FindByIdAsync(request.CurrencyId, ct);
        if (currency is null)
            throw new NotFoundException($"Moneda con Id '{request.CurrencyId}' no encontrada.");

        var existing = await supplierServices.FindAsync(request.SupplierId, request.ServiceId, ct);
        if (existing is not null)
            throw new ConflictException("Este proveedor ya tiene una tarifa para ese servicio.");

        var entity = new SupplierService(
            request.SupplierId,
            request.ServiceId,
            request.NetCost,
            currency.Id
        );
        supplierServices.Add(entity);

        var names = await SupplierServiceTranslationComposer.LoadServiceNamesAsync(
            sender,
            [entity.ServiceId],
            ct
        );
        names.TryGetValue(entity.ServiceId, out var serviceName);

        return new SupplierServiceResponse(
            entity.SupplierId,
            entity.ServiceId,
            serviceName,
            supplier.Person?.DisplayName,
            supplier.Category?.Name,
            supplier.Category?.ColorHex,
            entity.NetCost,
            currency.Id,
            currency.Code,
            entity.CreatedAt,
            entity.UpdatedAt
        );
    }
}
