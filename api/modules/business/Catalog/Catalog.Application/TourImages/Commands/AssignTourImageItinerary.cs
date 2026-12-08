using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourImages.Commands;

public sealed record AssignTourImageItineraryCommand(
    Guid TourId,
    Guid ImageId,
    Guid? ItineraryId = null,
    List<Guid>? ItineraryIds = null
) : IRequest<TourImageResponse>;

public sealed class AssignTourImageItineraryCommandValidator
    : AbstractValidator<AssignTourImageItineraryCommand>
{
    public AssignTourImageItineraryCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.ImageId).NotEmpty();
    }
}

public sealed class AssignTourImageItineraryCommandHandler(
    IUnitOfWork uow,
    IValidator<AssignTourImageItineraryCommand> validator,
    ITourImageRepository images,
    IItineraryRepository itineraries,
    ISender sender
) : CommandHandler<AssignTourImageItineraryCommand, TourImageResponse>(uow, validator)
{
    protected override async Task<TourImageResponse> Execute(
        AssignTourImageItineraryCommand request,
        CancellationToken ct
    )
    {
        var target = await images.FindByIdUnfilteredAsync(request.ImageId, ct);

        if (target is null || target.TourId != request.TourId)
            throw new NotFoundException(
                $"Imagen con Id '{request.ImageId}' no encontrada en el tour '{request.TourId}'."
            );

        List<Guid> targetItineraryIds;
        if (request.ItineraryIds is not null)
        {
            targetItineraryIds = request.ItineraryIds.Distinct().ToList();
        }
        else if (request.ItineraryId.HasValue)
        {
            targetItineraryIds = [request.ItineraryId.Value];
        }
        else
        {
            targetItineraryIds = [];
        }

        List<TourImage>? tourImages = null;
        foreach (var itId in targetItineraryIds)
        {
            var itinerary = await itineraries.FindByIdAsync(itId, ct);
            if (itinerary is null || itinerary.TourId != request.TourId)
                throw new NotFoundException(
                    $"Día de itinerario con Id '{itId}' no encontrado en el tour '{request.TourId}'."
                );

            tourImages ??= await images.FindByTourAsync(request.TourId, ct);
            var assignedCount = tourImages
                .Where(img => img.Id != target.Id)
                .Count(img =>
                    (img.Itineraries != null && img.Itineraries.Any(x => x.ItineraryId == itId))
                    || img.ItineraryId == itId
                );

            if (assignedCount >= 3)
            {
                throw new ConflictException(
                    $"El día {itinerary.DayNumber} de itinerario ya tiene el máximo permitido de 3 fotografías."
                );
            }
        }

        target.AssignToItineraries(targetItineraryIds);

        var texts = await TourImageTranslationComposer.LoadAsync(sender, [target.Id], ct);
        return target.ToResponse().Compose(texts);
    }
}
