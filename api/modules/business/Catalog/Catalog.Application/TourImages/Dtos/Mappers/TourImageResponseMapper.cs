using Catalog.Domain.Entities;

namespace Catalog.Application.TourImages.Dtos;

public static class TourImageResponseMapper
{
    /// <summary>Mapea lo estructural. El alt se compone aparte: la entidad no lo tiene.</summary>
    public static TourImageResponse ToResponse(this TourImage entity)
    {
        var itinIds = entity.Itineraries?.Select(x => x.ItineraryId).ToList() ?? [];
        var primaryItinId = itinIds.FirstOrDefault();
        if (primaryItinId == Guid.Empty && entity.ItineraryId.HasValue)
        {
            primaryItinId = entity.ItineraryId.Value;
            if (!itinIds.Contains(primaryItinId))
                itinIds.Add(primaryItinId);
        }

        return new(
            entity.Id,
            entity.TourId,
            entity.File.Url,
            entity.File.FileName,
            entity.File.ContentType,
            entity.File.Size,
            entity.File.UploadedAt,
            null,
            entity.IsCover,
            entity.SortOrder,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt,
            primaryItinId == Guid.Empty ? null : primaryItinId,
            itinIds
        );
    }

    /// <summary>
    /// Normaliza el alt: recorta espacios en los bordes y convierte un valor nulo o de puros
    /// espacios en null (nunca en ""), porque AltText en null significa "no existe fila i18n para
    /// este locale" y esa señal tiene que sobrevivir. Mismo criterio que
    /// ItineraryResponseMapper.WithText.
    /// </summary>
    public static TourImageResponse WithAltText(this TourImageResponse response, string? altText) =>
        response with
        {
            AltText = string.IsNullOrWhiteSpace(altText) ? null : altText.Trim(),
        };
}
