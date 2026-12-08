using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourCategoryLinks.Commands;

public sealed record SetTourCategoriesCommand(Guid TourId, IReadOnlyList<Guid> TourCategoryIds)
    : IRequest;

public sealed class SetTourCategoriesCommandValidator : AbstractValidator<SetTourCategoriesCommand>
{
    public SetTourCategoriesCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.TourCategoryIds).NotNull();

        RuleForEach(x => x.TourCategoryIds).NotEmpty().WithMessage("La categoría es obligatoria.");

        RuleFor(x => x.TourCategoryIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .When(x => x.TourCategoryIds is not null)
            .WithMessage("Hay categorías repetidas en la lista.");
    }
}

/// <summary>
/// Reemplaza el conjunto completo, como SetAccountRolesCommand. El PUT devuelve MessageResponse y
/// no la lista enriquecida: resolver los nombres necesita ISender, y CommandHandler prohíbe
/// ISender.Send dentro de un handler de escritura.
/// </summary>
public sealed class SetTourCategoriesCommandHandler(
    IUnitOfWork uow,
    IValidator<SetTourCategoriesCommand> validator,
    ITourRepository tours,
    ITourCategoryRepository tourCategories,
    ITourCategoryLinkRepository links
) : CommandHandler<SetTourCategoriesCommand>(uow, validator)
{
    protected override async Task Execute(SetTourCategoriesCommand request, CancellationToken ct)
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        // Repository<T>.Query() no aplica filtro global, así que FindByIdAsync devuelve tours
        // archivados igual: la comprobación va explícita acá. Se bloquea porque el reemplazo puede
        // agregar vínculos nuevos, que es dato nuevo sobre algo dado de baja.
        if (!tour.IsActive)
            throw new ConflictException(
                "No se pueden cambiar las categorías de un tour archivado."
            );

        var active = await tourCategories.FindActiveIdsAsync(request.TourCategoryIds, ct);

        var missing = request.TourCategoryIds.Where(id => !active.Contains(id)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException(
                $"Categoría con Id '{missing[0]}' no encontrada o inactiva."
            );

        var rows = request
            .TourCategoryIds.Select(id => new TourCategoryLink(request.TourId, id))
            .ToList();

        await links.ReplaceForTourAsync(request.TourId, rows, ct);
    }
}
