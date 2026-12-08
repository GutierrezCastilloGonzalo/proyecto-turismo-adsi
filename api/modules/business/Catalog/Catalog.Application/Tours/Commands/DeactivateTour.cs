using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tours.Commands;

public sealed record DeactivateTourCommand(Guid Id) : IRequest;

public sealed class DeactivateTourCommandValidator : AbstractValidator<DeactivateTourCommand>
{
    public DeactivateTourCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateTourCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateTourCommand> validator,
    ITourRepository tours
) : CommandHandler<DeactivateTourCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateTourCommand request, CancellationToken ct)
    {
        var entity = await tours.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tour con Id '{request.Id}' no encontrado.");

        // Archivar no toca las traducciones: el tour conserva su texto para cuando se reactive.
        entity.Deactivate();
    }
}
