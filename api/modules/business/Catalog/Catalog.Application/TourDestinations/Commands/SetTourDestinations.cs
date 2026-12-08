using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourDestinations.Commands;

public sealed record SetTourDestinationsCommand(Guid TourId, IReadOnlyList<Guid> DestinationIds)
    : IRequest;

public sealed class SetTourDestinationsCommandValidator
    : AbstractValidator<SetTourDestinationsCommand>
{
    public SetTourDestinationsCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.DestinationIds).NotNull();

        RuleForEach(x => x.DestinationIds).NotEmpty().WithMessage("El destino es obligatorio.");

        RuleFor(x => x.DestinationIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .When(x => x.DestinationIds is not null)
            .WithMessage("Hay destinos repetidos en la lista.");
    }
}

/// <summary>
/// Reemplaza el conjunto completo, como SetAccountRolesCommand. El PUT devuelve MessageResponse y
/// no la lista enriquecida: resolver los nombres necesita ISender, y CommandHandler prohíbe
/// ISender.Send dentro de un handler de escritura.
/// </summary>
public sealed class SetTourDestinationsCommandHandler(
    IUnitOfWork uow,
    IValidator<SetTourDestinationsCommand> validator,
    ITourRepository tours,
    IDestinationRepository destinations,
    ITourDestinationLinkRepository links
) : CommandHandler<SetTourDestinationsCommand>(uow, validator)
{
    protected override async Task Execute(SetTourDestinationsCommand request, CancellationToken ct)
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        // Repository<T>.Query() no aplica filtro global, así que FindByIdAsync devuelve tours
        // archivados igual: la comprobación va explícita acá. Se bloquea porque el reemplazo puede
        // agregar vínculos nuevos, que es dato nuevo sobre algo dado de baja.
        if (!tour.IsActive)
            throw new ConflictException("No se pueden cambiar los destinos de un tour archivado.");

        var active = await destinations.FindActiveIdsAsync(request.DestinationIds, ct);

        var missing = request.DestinationIds.Where(id => !active.Contains(id)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException($"Destino con Id '{missing[0]}' no encontrado o inactivo.");

        var rows = request
            .DestinationIds.Select(id => new TourDestinationLink(request.TourId, id))
            .ToList();

        await links.ReplaceForTourAsync(request.TourId, rows, ct);
    }
}
