using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Customers.Commands;

public sealed record ActivateCustomerCommand(Guid Id) : IRequest;

public sealed class ActivateCustomerCommandValidator : AbstractValidator<ActivateCustomerCommand>
{
    public ActivateCustomerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateCustomerCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateCustomerCommand> validator,
    ICustomerRepository customers
) : CommandHandler<ActivateCustomerCommand>(uow, validator)
{
    protected override async Task Execute(ActivateCustomerCommand request, CancellationToken ct)
    {
        var entity = await customers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Cliente con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
