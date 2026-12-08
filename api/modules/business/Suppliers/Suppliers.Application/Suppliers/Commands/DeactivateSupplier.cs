using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.Suppliers.Commands;

public sealed record DeactivateSupplierCommand(Guid Id) : IRequest;

public sealed class DeactivateSupplierCommandValidator
    : AbstractValidator<DeactivateSupplierCommand>
{
    public DeactivateSupplierCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateSupplierCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateSupplierCommand> validator,
    ISupplierRepository suppliers
) : CommandHandler<DeactivateSupplierCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateSupplierCommand request, CancellationToken ct)
    {
        var entity = await suppliers.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Proveedor con Id '{request.Id}' no encontrado.");

        entity.Deactivate();
    }
}
