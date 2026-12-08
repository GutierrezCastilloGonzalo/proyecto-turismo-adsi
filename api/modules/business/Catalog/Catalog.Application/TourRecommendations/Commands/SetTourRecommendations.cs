using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourRecommendations.Commands;

public sealed record SetTourRecommendationsCommand(
    Guid TourId,
    IReadOnlyList<Guid> RecommendationIds
) : IRequest;

public sealed class SetTourRecommendationsCommandValidator
    : AbstractValidator<SetTourRecommendationsCommand>
{
    public SetTourRecommendationsCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.RecommendationIds).NotNull();

        RuleForEach(x => x.RecommendationIds)
            .NotEmpty()
            .WithMessage("La recomendación es obligatoria.");

        RuleFor(x => x.RecommendationIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .When(x => x.RecommendationIds is not null)
            .WithMessage("Hay recomendaciones repetidas en la lista.");
    }
}

/// <summary>
/// Reemplaza el conjunto completo, como SetAccountRolesCommand. El PUT devuelve MessageResponse y
/// no la lista enriquecida: resolver los nombres necesita ISender, y CommandHandler prohíbe
/// ISender.Send dentro de un handler de escritura.
/// </summary>
public sealed class SetTourRecommendationsCommandHandler(
    IUnitOfWork uow,
    IValidator<SetTourRecommendationsCommand> validator,
    ITourRepository tours,
    IRecommendationRepository recommendations,
    ITourRecommendationRepository links
) : CommandHandler<SetTourRecommendationsCommand>(uow, validator)
{
    protected override async Task Execute(
        SetTourRecommendationsCommand request,
        CancellationToken ct
    )
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        // Repository<T>.Query() no aplica filtro global, así que FindByIdAsync devuelve tours
        // archivados igual: la comprobación va explícita acá. Se bloquea porque el reemplazo puede
        // agregar vínculos nuevos, que es dato nuevo sobre algo dado de baja.
        if (!tour.IsActive)
            throw new ConflictException(
                "No se pueden cambiar las recomendaciones de un tour archivado."
            );

        var active = await recommendations.FindActiveIdsAsync(request.RecommendationIds, ct);

        var missing = request.RecommendationIds.Where(id => !active.Contains(id)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException(
                $"Recomendación con Id '{missing[0]}' no encontrada o inactiva."
            );

        var rows = request
            .RecommendationIds.Select(id => new TourRecommendation(request.TourId, id))
            .ToList();

        await links.ReplaceForTourAsync(request.TourId, rows, ct);
    }
}
