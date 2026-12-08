using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierServices.Commands;

public sealed record DeleteSupplierServiceCommand(Guid SupplierId, Guid ServiceId) : IRequest;

public sealed class DeleteSupplierServiceCommandValidator
    : AbstractValidator<DeleteSupplierServiceCommand>
{
    public DeleteSupplierServiceCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
    }
}

public sealed class DeleteSupplierServiceCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteSupplierServiceCommand> validator,
    ISupplierServiceRepository supplierServices
) : CommandHandler<DeleteSupplierServiceCommand>(uow, validator)
{
    protected override async Task Execute(
        DeleteSupplierServiceCommand request,
        CancellationToken ct
    )
    {
        var entity = await supplierServices.FindAsync(request.SupplierId, request.ServiceId, ct);
        if (entity is null)
            throw new NotFoundException("No hay tarifa de compra para ese proveedor y servicio.");

        supplierServices.Remove(entity);
    }
}
