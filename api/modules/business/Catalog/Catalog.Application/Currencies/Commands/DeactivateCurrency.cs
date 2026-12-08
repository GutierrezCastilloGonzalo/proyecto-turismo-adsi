using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Currencies.Commands;

public sealed record DeactivateCurrencyCommand(Guid Id) : IRequest;

public sealed class DeactivateCurrencyCommandValidator
    : AbstractValidator<DeactivateCurrencyCommand>
{
    public DeactivateCurrencyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateCurrencyCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateCurrencyCommand> validator,
    ICurrencyRepository currencies
) : CommandHandler<DeactivateCurrencyCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateCurrencyCommand request, CancellationToken ct)
    {
        var entity = await currencies.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Moneda con Id '{request.Id}' no encontrada.");

        entity.Deactivate();
    }
}
