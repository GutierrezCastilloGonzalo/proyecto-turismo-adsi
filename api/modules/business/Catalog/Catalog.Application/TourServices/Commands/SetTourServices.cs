using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourServices.Commands;

public sealed record TourServiceLink(
    Guid ServiceId,
    bool IsIncluded,
    int SortOrder = 0,
    bool IsOptional = false
);

public sealed record SetTourServicesCommand(Guid TourId, IReadOnlyList<TourServiceLink> Services)
    : IRequest;

public sealed class SetTourServicesCommandValidator : AbstractValidator<SetTourServicesCommand>
{
    public SetTourServicesCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.Services).NotNull();

        RuleForEach(x => x.Services)
            .ChildRules(link =>
                link.RuleFor(x => x.ServiceId).NotEmpty().WithMessage("El servicio es obligatorio.")
            );

        RuleFor(x => x.Services)
            .Must(items => items.Select(i => i.ServiceId).Distinct().Count() == items.Count)
            .When(x => x.Services is not null)
            .WithMessage("Hay servicios repetidos en la lista.");
    }
}

/// <summary>
/// Reemplaza el conjunto completo, como SetAccountRolesCommand. El PUT devuelve MessageResponse y
/// no la lista enriquecida: resolver los nombres necesita ISender, y CommandHandler prohíbe
/// ISender.Send dentro de un handler de escritura.
/// </summary>
public sealed class SetTourServicesCommandHandler(
    IUnitOfWork uow,
    IValidator<SetTourServicesCommand> validator,
    ITourRepository tours,
    IServiceRepository services,
    ITourServiceRepository links
) : CommandHandler<SetTourServicesCommand>(uow, validator)
{
    protected override async Task Execute(SetTourServicesCommand request, CancellationToken ct)
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        // Repository<T>.Query() no aplica filtro global, así que FindByIdAsync devuelve tours
        // archivados igual: la comprobación va explícita acá. Se bloquea porque el reemplazo puede
        // agregar vínculos nuevos, que es dato nuevo sobre algo dado de baja.
        if (!tour.IsActive)
            throw new ConflictException("No se pueden cambiar los servicios de un tour archivado.");

        var ids = request.Services.Select(x => x.ServiceId).ToList();
        var active = await services.FindActiveIdsAsync(ids, ct);

        var missing = ids.Where(id => !active.Contains(id)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException(
                $"Servicio con Id '{missing[0]}' no encontrado o inactivo."
            );

        var rows = request
            .Services.Select(x => new TourService(
                request.TourId,
                x.ServiceId,
                x.IsIncluded,
                x.SortOrder,
                x.IsOptional
            ))
            .ToList();

        await links.ReplaceForTourAsync(request.TourId, rows, ct);
    }
}
