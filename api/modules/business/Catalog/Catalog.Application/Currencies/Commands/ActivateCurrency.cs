using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Currencies.Commands;

public sealed record ActivateCurrencyCommand(Guid Id) : IRequest;

public sealed class ActivateCurrencyCommandValidator : AbstractValidator<ActivateCurrencyCommand>
{
    public ActivateCurrencyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateCurrencyCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateCurrencyCommand> validator,
    ICurrencyRepository currencies
) : CommandHandler<ActivateCurrencyCommand>(uow, validator)
{
    protected override async Task Execute(ActivateCurrencyCommand request, CancellationToken ct)
    {
        var entity = await currencies.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Moneda con Id '{request.Id}' no encontrada.");

        entity.Activate();
    }
}
