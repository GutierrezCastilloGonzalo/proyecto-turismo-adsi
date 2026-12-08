using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourImages.Queries;

public sealed record GetTourImageByIdQuery(Guid TourId, Guid ImageId) : IRequest<TourImageResponse>;

public sealed class GetTourImageByIdQueryHandler(ITourImageRepository images, ISender sender)
    : IRequestHandler<GetTourImageByIdQuery, TourImageResponse>
{
    public async Task<TourImageResponse> Handle(GetTourImageByIdQuery request, CancellationToken ct)
    {
        var entity = await images.FindByIdUnfilteredAsync(request.ImageId, ct);

        // La pertenencia importa porque la ruta es anidada: pedir la imagen de otro tour por la URL
        // de éste tiene que dar 404, no devolverla.
        if (entity is null || entity.TourId != request.TourId)
            throw new NotFoundException(
                $"Imagen con Id '{request.ImageId}' no encontrada en el tour '{request.TourId}'."
            );

        var texts = await TourImageTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(texts);
    }
}
