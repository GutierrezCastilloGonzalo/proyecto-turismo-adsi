using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Customers.Commands;

public sealed record DeleteCustomerCommand(Guid Id) : IRequest;

public sealed class DeleteCustomerCommandValidator : AbstractValidator<DeleteCustomerCommand>
{
    public DeleteCustomerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteCustomerCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteCustomerCommand> validator,
    ICustomerRepository customers
) : CommandHandler<DeleteCustomerCommand>(uow, validator)
{
    protected override async Task Execute(DeleteCustomerCommand request, CancellationToken ct)
    {
        var entity = await customers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Cliente con Id '{request.Id}' no encontrado.");

        customers.Remove(entity);
    }
}
