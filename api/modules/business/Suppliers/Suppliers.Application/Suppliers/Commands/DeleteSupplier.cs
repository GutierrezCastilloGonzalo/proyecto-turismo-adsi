using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.Suppliers.Commands;

public sealed record DeleteSupplierCommand(Guid Id) : IRequest;

public sealed class DeleteSupplierCommandValidator : AbstractValidator<DeleteSupplierCommand>
{
    public DeleteSupplierCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteSupplierCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteSupplierCommand> validator,
    ISupplierRepository suppliers
) : CommandHandler<DeleteSupplierCommand>(uow, validator)
{
    protected override async Task Execute(DeleteSupplierCommand request, CancellationToken ct)
    {
        var entity = await suppliers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Proveedor con Id '{request.Id}' no encontrado.");

        suppliers.Remove(entity);
    }
}
