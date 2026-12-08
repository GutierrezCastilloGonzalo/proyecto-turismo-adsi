using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourTags.Commands;

public sealed record SetTourTagsCommand(Guid TourId, IReadOnlyList<Guid> TagIds) : IRequest;

public sealed class SetTourTagsCommandValidator : AbstractValidator<SetTourTagsCommand>
{
    public SetTourTagsCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.TagIds).NotNull();

        RuleForEach(x => x.TagIds).NotEmpty().WithMessage("El tag es obligatorio.");

        RuleFor(x => x.TagIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .When(x => x.TagIds is not null)
            .WithMessage("Hay tags repetidos en la lista.");
    }
}

/// <summary>
/// Reemplaza el conjunto completo, como SetAccountRolesCommand. El PUT devuelve MessageResponse y
/// no la lista enriquecida: resolver los nombres necesita ISender, y CommandHandler prohíbe
/// ISender.Send dentro de un handler de escritura.
/// </summary>
public sealed class SetTourTagsCommandHandler(
    IUnitOfWork uow,
    IValidator<SetTourTagsCommand> validator,
    ITourRepository tours,
    ITagRepository tags,
    ITourTagLinkRepository links
) : CommandHandler<SetTourTagsCommand>(uow, validator)
{
    protected override async Task Execute(SetTourTagsCommand request, CancellationToken ct)
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        // Repository<T>.Query() no aplica filtro global, así que FindByIdAsync devuelve tours
        // archivados igual: la comprobación va explícita acá. Se bloquea porque el reemplazo puede
        // agregar vínculos nuevos, que es dato nuevo sobre algo dado de baja.
        if (!tour.IsActive)
            throw new ConflictException("No se pueden cambiar los tags de un tour archivado.");

        var active = await tags.FindActiveIdsAsync(request.TagIds, ct);

        var missing = request.TagIds.Where(id => !active.Contains(id)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException($"Tag con Id '{missing[0]}' no encontrado o inactivo.");

        var rows = request.TagIds.Select(id => new TourTagLink(request.TourId, id)).ToList();

        await links.ReplaceForTourAsync(request.TourId, rows, ct);
    }
}
