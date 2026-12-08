using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Customers.Commands;

public sealed record DeactivateCustomerCommand(Guid Id) : IRequest;

public sealed class DeactivateCustomerCommandValidator
    : AbstractValidator<DeactivateCustomerCommand>
{
    public DeactivateCustomerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateCustomerCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateCustomerCommand> validator,
    ICustomerRepository customers
) : CommandHandler<DeactivateCustomerCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateCustomerCommand request, CancellationToken ct)
    {
        var entity = await customers.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Cliente con Id '{request.Id}' no encontrado.");

        entity.Deactivate();
    }
}
