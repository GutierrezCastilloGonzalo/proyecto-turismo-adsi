using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Storage.Abstractions;

namespace Catalog.Application.TourImages.Commands;

public sealed record UploadTourImageCommand(
    Guid TourId,
    StorageFileDto File,
    string? AltText,
    Guid? ItineraryId = null
) : IRequest<TourImageResponse>;

public sealed class UploadTourImageCommandValidator : AbstractValidator<UploadTourImageCommand>
{
    public UploadTourImageCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.File).NotNull();
        RuleFor(x => x.File.Buffer)
            .NotEmpty()
            .WithMessage("El archivo está vacío.")
            .When(x => x.File is not null);
        // 2000 es el ancho real de i18n.entity_translations.value, que es donde termina el texto.
        RuleFor(x => x.AltText).MaximumLength(2000);
    }
}

/// <summary>
/// Sube la imagen a R2 y crea su fila. El tamaño y el MIME los valida
/// <c>UploadForEntityAsync</c> contra el <c>[FileConfig]</c> de <c>TourImage.File</c>; el tope de
/// cantidad por tour se valida acá, porque <c>[FileConfig].MaxCount</c> sólo lo aplica
/// <c>UploadManyForEntityAsync</c> y cada imagen es su propia fila.
/// </summary>
public sealed class UploadTourImageCommandHandler(
    IUnitOfWork uow,
    IValidator<UploadTourImageCommand> validator,
    ITourImageRepository images,
    ITourRepository tours,
    IStorageService storage,
    IEntityTranslationSync translationSync
) : CommandHandler<UploadTourImageCommand, TourImageResponse>(uow, validator)
{
    protected override async Task<TourImageResponse> Execute(
        UploadTourImageCommand request,
        CancellationToken ct
    )
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        // Repository<T>.Query() no aplica ningún filtro global, así que FindByIdAsync devuelve
        // tours archivados igual: la comprobación va explícita acá.
        if (!tour.IsActive)
            throw new ConflictException("No se pueden agregar imágenes a un tour archivado.");

        // Antes de subir: un 409 después del upload dejaría un huérfano evitable.
        if (await images.CountByTourAsync(request.TourId, ct) >= TourImage.MaxImagesPerTour)
            throw new ConflictException(
                $"El tour ya tiene el máximo de {TourImage.MaxImagesPerTour} imágenes."
            );

        if (request.ItineraryId.HasValue)
        {
            var existingImages = await images.FindByTourAsync(request.TourId, ct);
            var dayCount = existingImages.Count(img =>
                (
                    img.Itineraries != null
                    && img.Itineraries.Any(x => x.ItineraryId == request.ItineraryId.Value)
                )
                || img.ItineraryId == request.ItineraryId.Value
            );

            if (dayCount >= 3)
            {
                throw new ConflictException(
                    "El día de itinerario ya tiene el máximo permitido de 3 fotografías."
                );
            }
        }

        // Se sube ANTES de commitear, nunca después: el bucket y Postgres no son atómicos. Si falla
        // el commit después de esto, el objeto queda huérfano en el bucket y nada lo reclama
        // automáticamente — OrphanedFilesEvent sólo lo dispara el interceptor sobre entidades que
        // EF marca como Deleted, y acá no se borró nada. Aun así es el orden correcto: al revés
        // quedaría una fila apuntando a una URL inexistente, que es peor.
        //
        // El Guid que se pasa es el del TOUR, no el de la imagen: StorageBasePath es
        // "tours/{id}/images" y ResolveStoragePath sustituye el placeholder con lo que reciba, sin
        // verificar que sea el id propio de la entidad.
        var stored = await storage.UploadForEntityAsync<TourImage>(
            request.TourId,
            x => x.File,
            request.File,
            ct
        );

        var maxSortOrder = await images.GetMaxSortOrderAsync(request.TourId, ct);
        var entity = new TourImage(
            request.TourId,
            stored,
            maxSortOrder is null ? 0 : maxSortOrder.Value + 1,
            request.ItineraryId
        );

        // La primera imagen del tour queda portada sola. No hay swap acá, así que tampoco hace
        // falta el flush intermedio: no existe otra fila con IsCover que soltar.
        if (await images.GetCoverAsync(request.TourId, ct) is null)
            entity.MarkAsCover();

        images.Add(entity);

        // El Id ya existe (BaseEntity lo inicializa con Guid.NewGuid()), así que no hace falta
        // flush intermedio: la imagen y su fila 'es' commitean juntas en la tx de CommandHandler.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.TourImage,
            entity.Id,
            TranslationFieldValues.AltText(request.AltText),
            ct
        );

        return entity.ToResponse().WithAltText(request.AltText);
    }
}
