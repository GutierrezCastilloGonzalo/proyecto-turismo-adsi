using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Destinations.Commands;

public sealed record DeactivateDestinationCommand(Guid Id) : IRequest;

public sealed class DeactivateDestinationCommandValidator
    : AbstractValidator<DeactivateDestinationCommand>
{
    public DeactivateDestinationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateDestinationCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateDestinationCommand> validator,
    IDestinationRepository destinations
) : CommandHandler<DeactivateDestinationCommand>(uow, validator)
{
    protected override async Task Execute(
        DeactivateDestinationCommand request,
        CancellationToken ct
    )
    {
        var entity = await destinations.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Destino con Id '{request.Id}' no encontrado.");

        // Archivar no toca las traducciones: conserva su texto para cuando se reactive.
        entity.Deactivate();
    }
}
