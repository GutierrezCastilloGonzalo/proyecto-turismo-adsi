using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tours.Commands;

public sealed record DeleteTourCommand(Guid Id) : IRequest;

public sealed class DeleteTourCommandValidator : AbstractValidator<DeleteTourCommand>
{
    public DeleteTourCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteTourCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteTourCommand> validator,
    ITourRepository tours,
    IItineraryRepository itineraries,
    ITourImageRepository tourImages,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteTourCommand>(uow, validator)
{
    protected override async Task Execute(DeleteTourCommand request, CancellationToken ct)
    {
        var entity = await tours.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tour con Id '{request.Id}' no encontrado.");

        // Los días cascadean al borrar el tour, pero i18n.entity_translations es polimórfica: no
        // hay FK ni cascada que la alcance. Sin esto, el título y el relato de cada día quedan
        // colgados para siempre y sin forma de asociarlos a nada.
        var itineraryIds = await itineraries.FindIdsByTourAsync(entity.Id, ct);
        await translationSync.DeleteForEntitiesAsync(
            CatalogEntityTypes.Itinerary,
            itineraryIds,
            ct
        );

        // Las imágenes se cargan rastreadas y se remueven una por una, no se dejan cascadear: el
        // interceptor de huérfanos sólo ve entidades que EF marca como Deleted, y un hijo que
        // borra la cascada de Postgres no tiene entry en el ChangeTracker. Sin esto los objetos
        // quedan en el bucket para siempre, en URLs públicas.
        var images = await tourImages.FindTrackedByTourAsync(entity.Id, ct);
        await translationSync.DeleteForEntitiesAsync(
            CatalogEntityTypes.TourImage,
            images.Select(x => x.Id).ToList(),
            ct
        );

        foreach (var image in images)
            tourImages.Remove(image);

        await translationSync.DeleteForEntityAsync(CatalogEntityTypes.Tour, entity.Id, ct);
        tours.Remove(entity);
    }
}
