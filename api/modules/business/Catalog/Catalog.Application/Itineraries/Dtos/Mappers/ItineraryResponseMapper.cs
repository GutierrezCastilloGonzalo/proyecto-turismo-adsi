using Catalog.Domain.Entities;

namespace Catalog.Application.Itineraries.Dtos;

public static class ItineraryResponseMapper
{
    /// <summary>Mapea lo estructural. El texto se compone aparte: la entidad no lo tiene.</summary>
    public static ItineraryResponse ToResponse(this Itinerary entity) =>
        new(
            entity.Id,
            entity.TourId,
            entity.DayNumber,
            null,
            null,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );

    /// <summary>
    /// Normaliza el texto de entrada: recorta espacios en los bordes y convierte un valor
    /// nulo o de puros espacios en null (nunca en ""), porque Title/Description en null
    /// significa "no existe fila i18n para este locale" y esa señal tiene que sobrevivir.
    /// A diferencia de TourResponseMapper.WithText (Tours/Dtos/Mappers), que no normaliza:
    /// esa diferencia es intencional, no un olvido.
    /// </summary>
    public static ItineraryResponse WithText(
        this ItineraryResponse response,
        string? title,
        string? description
    ) =>
        response with
        {
            Title = string.IsNullOrWhiteSpace(title) ? null : title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        };
}
