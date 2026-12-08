using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Itineraries.Commands;

public sealed record DeleteItineraryCommand(Guid TourId, Guid Id) : IRequest;

public sealed class DeleteItineraryCommandValidator : AbstractValidator<DeleteItineraryCommand>
{
    public DeleteItineraryCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteItineraryCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteItineraryCommand> validator,
    IItineraryRepository itineraries,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteItineraryCommand>(uow, validator)
{
    protected override async Task Execute(DeleteItineraryCommand request, CancellationToken ct)
    {
        var entity = await itineraries.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null || entity.TourId != request.TourId)
            throw new NotFoundException(
                $"Itinerario con Id '{request.Id}' no encontrado en el tour '{request.TourId}'."
            );

        // i18n.entity_translations es polimórfica: no hay FK ni cascada. Sin esto quedan filas
        // huérfanas para siempre, en todos los locales.
        await translationSync.DeleteForEntityAsync(CatalogEntityTypes.Itinerary, entity.Id, ct);
        itineraries.Remove(entity);
    }
}
