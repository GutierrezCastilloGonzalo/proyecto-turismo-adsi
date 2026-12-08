using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.Suppliers.Commands;

public sealed record ActivateSupplierCommand(Guid Id) : IRequest;

public sealed class ActivateSupplierCommandValidator : AbstractValidator<ActivateSupplierCommand>
{
    public ActivateSupplierCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateSupplierCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateSupplierCommand> validator,
    ISupplierRepository suppliers
) : CommandHandler<ActivateSupplierCommand>(uow, validator)
{
    protected override async Task Execute(ActivateSupplierCommand request, CancellationToken ct)
    {
        var entity = await suppliers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Proveedor con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
