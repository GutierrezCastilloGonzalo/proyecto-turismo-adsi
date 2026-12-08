using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Destinations.Commands;

public sealed record ActivateDestinationCommand(Guid Id) : IRequest;

public sealed class ActivateDestinationCommandValidator
    : AbstractValidator<ActivateDestinationCommand>
{
    public ActivateDestinationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateDestinationCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateDestinationCommand> validator,
    IDestinationRepository destinations
) : CommandHandler<ActivateDestinationCommand>(uow, validator)
{
    protected override async Task Execute(ActivateDestinationCommand request, CancellationToken ct)
    {
        var entity = await destinations.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Destino con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
