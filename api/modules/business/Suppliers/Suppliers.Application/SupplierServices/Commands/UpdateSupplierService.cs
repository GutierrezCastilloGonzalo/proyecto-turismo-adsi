using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierServices.Commands;

public sealed record UpdateSupplierServiceCommand(
    Guid SupplierId,
    Guid ServiceId,
    decimal NetCost,
    Guid CurrencyId
) : IRequest<SupplierServiceResponse>;

public sealed class UpdateSupplierServiceCommandValidator
    : AbstractValidator<UpdateSupplierServiceCommand>
{
    public UpdateSupplierServiceCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.NetCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CurrencyId).NotEmpty();
    }
}

public sealed class UpdateSupplierServiceCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateSupplierServiceCommand> validator,
    ISupplierServiceRepository supplierServices,
    ICurrencyRepository currencies,
    ISender sender
) : CommandHandler<UpdateSupplierServiceCommand, SupplierServiceResponse>(uow, validator)
{
    protected override async Task<SupplierServiceResponse> Execute(
        UpdateSupplierServiceCommand request,
        CancellationToken ct
    )
    {
        var entity = await supplierServices.FindAsync(request.SupplierId, request.ServiceId, ct);
        if (entity is null)
            throw new NotFoundException("No hay tarifa de compra para ese proveedor y servicio.");

        var currency = await currencies.FindByIdAsync(request.CurrencyId, ct);
        if (currency is null)
            throw new NotFoundException($"Moneda con Id '{request.CurrencyId}' no encontrada.");

        entity.Update(request.NetCost, currency.Id);

        var names = await SupplierServiceTranslationComposer.LoadServiceNamesAsync(
            sender,
            [entity.ServiceId],
            ct
        );
        names.TryGetValue(entity.ServiceId, out var serviceName);

        return entity.ToResponse().WithServiceName(serviceName);
    }
}
